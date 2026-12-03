namespace WebAPI.Controllers
{
	using Core;

	using Microsoft.AspNetCore.Authorization;
	using Microsoft.AspNetCore.Mvc;

	using Schema;

	[ApiController]
	[Route("api/games")]
	public sealed class GamesController : ControllerBase
	{
		[HttpGet]
		[AllowAnonymous]
		public async Task<ActionResult<IEnumerable<GameResponseDto>>> Get(
			[FromQuery] int offset = 0,
			[FromQuery] int count = 20,
			[FromQuery] Guid? authorId = null,
			[FromQuery] string? name = null,
			[FromQuery] bool? approved = null,
			[FromQuery] Guid? categoryId = null)
		{
			if (offset < 0 || count < 1)
				return BadRequest();

			(_, string role) = User.Authorize();

			if (role != Roles.Administrator && role != Roles.Moderator)
				approved = true;

			return Ok((await GameProfile.LoadAsync(offset, count, authorId, name, approved, categoryId))
				.Select(game => new GameResponseDto(game.GameId, new UserResponseDto(
					game.Author.UserId, game.Author.Nickname, game.Author.Avatar,
					game.Author.Role, game.Author.Date, game.Author.Banned),
					game.Name, game.Icon, game.Date, game.Description, game.Approved,
					game.Categories, new GameRatingResponseDto(game.Rating.Likes,
					game.Rating.Dislikes, game.Rating.Total))));
		}

		[HttpGet("{gameId:guid}")]
		[AllowAnonymous]
		public async Task<ActionResult<GameResponseDto>> Get(Guid gameId)
		{
			GameProfile? game = await GameProfile.LoadAsync(gameId);

			(_, string role) = User.Authorize();

			if (game is null || (!game.Approved && role != Roles.Administrator && role != Roles.Moderator))
				return NotFound();

			return Ok(new GameResponseDto(game.GameId, new UserResponseDto(
					game.Author.UserId, game.Author.Nickname, game.Author.Avatar,
					game.Author.Role, game.Author.Date, game.Author.Banned),
					game.Name, game.Icon, game.Date, game.Description, game.Approved,
					game.Categories, new GameRatingResponseDto(game.Rating.Likes,
					game.Rating.Dislikes, game.Rating.Total)));
		}

		[HttpPost]
		[Authorize]
		[RequestSizeLimit(Limits.MaxAvatarSize + 1048576)]
		public async Task<ActionResult<GameResponseDto>> Create([FromBody] CreateGameRequestDto dto)
		{
			if (string.IsNullOrWhiteSpace(dto.Name))
				return BadRequest();

			(Guid? userId, _) = User.Authorize();

			if (userId is null)
				return Unauthorized();

			GameProfile? game = await GameProfile.CreateAsync((Guid)userId, dto.Name, dto.Icon, dto.Description);

			return game is null
				? BadRequest()
				: CreatedAtAction(nameof(Get), new { gameId = game.GameId }, new GameResponseDto(game.GameId, new UserResponseDto(
					game.Author.UserId, game.Author.Nickname, game.Author.Avatar,
					game.Author.Role, game.Author.Date, game.Author.Banned),
					game.Name, game.Icon, game.Date, game.Description, game.Approved,
					game.Categories, new GameRatingResponseDto(game.Rating.Likes,
					game.Rating.Dislikes, game.Rating.Total)));
		}

		[HttpPut("{gameId:guid}")]
		[Authorize]
		[RequestSizeLimit(Limits.MaxAvatarSize + 1048576)]
		public async Task<ActionResult<GameResponseDto>> Update(Guid gameId, [FromBody] EditGameRequestDto dto)
		{
			GameProfile? game = await GameProfile.LoadAsync(gameId);

			if (game is null)
				return NotFound();

			(Guid? userId, string role) = User.Authorize();

			if (userId is null)
				return Unauthorized();

			if (game.Author.UserId != userId && role != Roles.Administrator)
				return Forbid();

			if (dto.Name is not null && string.IsNullOrWhiteSpace(dto.Name))
				return BadRequest();

			game = await GameProfile.EditAsync(gameId, dto.Name, dto.Icon, dto.Description);

			return game is null ? BadRequest() : Ok(new GameResponseDto(game.GameId, new UserResponseDto(
				game.Author.UserId, game.Author.Nickname, game.Author.Avatar,
				game.Author.Role, game.Author.Date, game.Author.Banned),
				game.Name, game.Icon, game.Date, game.Description, game.Approved,
				game.Categories, new GameRatingResponseDto(game.Rating.Likes,
				game.Rating.Dislikes, game.Rating.Total)));
		}

		[HttpPut("{gameId:guid}/approval")]
		[Authorize(Roles = Roles.Moderator + "," + Roles.Administrator)]
		public async Task<ActionResult<GameResponseDto>> SetApproval(Guid gameId, [FromBody] SetGameApprovalRequestDto dto)
		{
			GameProfile? game = await GameProfile.EditAsync(gameId, approved: dto.Approved);

			return game is null ? NotFound() : Ok(new GameResponseDto(game.GameId, new UserResponseDto(
				game.Author.UserId, game.Author.Nickname, game.Author.Avatar,
				game.Author.Role, game.Author.Date, game.Author.Banned),
				game.Name, game.Icon, game.Date, game.Description, game.Approved,
				game.Categories, new GameRatingResponseDto(game.Rating.Likes,
				game.Rating.Dislikes, game.Rating.Total)));
		}

		[HttpDelete("{gameId:guid}")]
		[Authorize]
		public async Task<IActionResult> Delete(Guid gameId)
		{
			GameProfile? game = await GameProfile.LoadAsync(gameId);

			if (game is null)
				return NotFound();

			(Guid? userId, string role) = User.Authorize();

			if (userId is null)
				return Unauthorized();

			if (game.Author.UserId != userId && role != Roles.Administrator)
				return Forbid();

			return await GameProfile.DeleteAsync(gameId) ? NoContent() : NotFound();
		}

		[HttpPut("{gameId:guid}/rate")]
		[Authorize]
		public async Task<IActionResult> Rate(Guid gameId, [FromQuery] int value)
		{
			(Guid? userId, string role) = User.Authorize();

			if (userId is null)
				return Unauthorized();

			return await GameProfile.RateAsync(gameId, (Guid)userId, value == 0 ? null : value) ?
				NoContent() : NotFound();
		}

		[HttpGet("{gameId:guid}/images")]
		[AllowAnonymous]
		public async Task<ActionResult<IEnumerable<GameImageResponseDto>>> GetImages(Guid gameId) =>
			Ok((await GameProfile.LoadImagesAsync(gameId)).Select(image => new GameImageResponseDto(image.ImageId, image.Data)));

		[HttpPost("{gameId:guid}/images")]
		[Authorize]
		[RequestSizeLimit(Limits.MaxImageSize + 16384)]
		public async Task<IActionResult> AddImage(Guid gameId, [FromBody] AddGameImageRequestDto dto)
		{
			GameProfile? game = await GameProfile.LoadAsync(gameId);

			if (game is null)
				return NotFound();

			(Guid? userId, string role) = User.Authorize();

			if (userId is null)
				return Unauthorized();

			if (game.Author.UserId != userId && role != Roles.Administrator)
				return Forbid();

			if (dto.Data is null || dto.Data.Length <= 0)
				return BadRequest();

			var image = await GameProfile.AddImageAsync(gameId, dto.Data);

			return image is null
				? BadRequest()
				: CreatedAtAction(nameof(GetImages),
				new { gameId });
		}

		[HttpDelete("images/{imageId:guid}")]
		[Authorize(Roles = Roles.Administrator)]
		public async Task<IActionResult> DeleteImage(Guid imageId)
		{
			await GameProfile.DeleteImageAsync(imageId);
			return NoContent();
		}
	}
}
