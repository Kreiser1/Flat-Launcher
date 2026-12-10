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
				return BadRequest("Неверное количество или смещение.");

			(Guid? userId, string role) = User.Authorize();

			if ((userId is not null && userId != authorId) && role != Core.Roles.Administrator && role != Core.Roles.Moderator)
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

			(Guid? userId, string role) = User.Authorize();

			if (game is null || (!game.Approved && (userId is not null && userId != game.Author.UserId) && role != Core.Roles.Administrator && role != Core.Roles.Moderator))
				return NotFound("Такой игры не существует.");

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
				return BadRequest("Не все поля заполнены.");

			(Guid? userId, _) = User.Authorize();

			if (userId is null)
				return Unauthorized("Не удалось войти в аккаунт.");

			GameProfile? game = await GameProfile.CreateAsync((Guid)userId, dto.Name, dto.Icon, dto.Description, dto.Categories);

			return game is null
				? BadRequest("Не удалось создать игру.")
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
				return NotFound("Такой игры не существует.");

			(Guid? userId, string role) = User.Authorize();

			if (userId is null)
				return Unauthorized("Не удалось войти в аккаунт.");

			if (game.Author.UserId != userId && role != Core.Roles.Administrator)
				return Forbid("Отказано в доступе.");

			if (dto.Name is not null && string.IsNullOrWhiteSpace(dto.Name))
				return BadRequest("Не все поля заполнены.");

			game = await GameProfile.EditAsync(gameId, dto.Name, dto.Icon, dto.Description, categories: dto.Categories);

			return game is null ? BadRequest("Не удалось изменить данные игры.") : Ok(new GameResponseDto(game.GameId, new UserResponseDto(
				game.Author.UserId, game.Author.Nickname, game.Author.Avatar,
				game.Author.Role, game.Author.Date, game.Author.Banned),
				game.Name, game.Icon, game.Date, game.Description, game.Approved,
				game.Categories, new GameRatingResponseDto(game.Rating.Likes,
				game.Rating.Dislikes, game.Rating.Total)));
		}

		[HttpPut("{gameId:guid}/approval")]
		[Authorize(Roles = Core.Roles.Moderator + "," + Core.Roles.Administrator)]
		public async Task<ActionResult<GameResponseDto>> SetApproval(Guid gameId, [FromBody] SetGameApprovalRequestDto dto)
		{
			GameProfile? game = await GameProfile.EditAsync(gameId, approved: dto.Approved);

			return game is null ? NotFound("Не удалось изменить данные игры.") : Ok(new GameResponseDto(game.GameId, new UserResponseDto(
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
				return NotFound("Такая игра не существует.");

			(Guid? userId, string role) = User.Authorize();

			if (userId is null)
				return Unauthorized("Не удалось войти в аккаунт.");

			if (game.Author.UserId != userId && role != Core.Roles.Administrator)
				return Forbid("Отказано в доступе.");

			return await GameProfile.DeleteAsync(gameId) ? NoContent() : NotFound();
		}

		[HttpPut("{gameId:guid}/rate")]
		[Authorize]
		public async Task<IActionResult> Rate(Guid gameId, [FromQuery] int value)
		{
			(Guid? userId, string role) = User.Authorize();

			if (userId is null)
				return Unauthorized("Не удалось войти в аккаунт.");

			switch (role)
			{
				case Core.Roles.Administrator:
					value = Math.Sign(value) * 100;
					break;
				case Core.Roles.Moderator:
					value = Math.Sign(value) * 25;
					break;
				case Core.Roles.User:
					value = Math.Sign(value) * 5;
					break;
				default:
					value = 0;
					break;
			}

			return await GameProfile.RateAsync(gameId, (Guid)userId, value == 0 ? null : value) ?
				NoContent() : NotFound("Такая игра не существует.");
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
				return NotFound("Такая игра не существует.");

			(Guid? userId, string role) = User.Authorize();

			if (userId is null)
				return Unauthorized("Не удалось войти в аккаунт.");

			if (game.Author.UserId != userId && role != Core.Roles.Administrator)
				return Forbid("Отказано в доступе.");

			Guid? imageId = await GameProfile.AddImageAsync(gameId, dto.Data);

			return imageId is null
				? BadRequest()
				: CreatedAtAction(nameof(GetImages),
				new { gameId });
		}

		[HttpDelete("images/{imageId:guid}")]
		[Authorize(Roles = Core.Roles.Administrator)]
		public async Task<IActionResult> DeleteImage(Guid imageId)
		{
			await GameProfile.DeleteImageAsync(imageId);
			return NoContent();
		}
	}
}
