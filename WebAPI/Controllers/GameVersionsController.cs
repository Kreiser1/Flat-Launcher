namespace WebAPI.Controllers
{
	using System.Net.Http.Headers;

	using Core;

	using Microsoft.AspNetCore.Authorization;
	using Microsoft.AspNetCore.Mvc;

	using Schema;

	[ApiController]
	[Route("api/games/{gameId:guid}/versions")]
	public sealed class GameVersionsController : ControllerBase
	{
		[HttpGet]
		[AllowAnonymous]
		public async Task<ActionResult<IEnumerable<GameVersionResponseDto>>> Get(Guid gameId, [FromQuery] bool? approved = null)
		{
			GameProfile? game = await GameProfile.LoadAsync(gameId);

			if (game is null)
				return NotFound("Такая игра не существует.");

			(Guid? userId, string role) = User.Authorize();

			if ((userId is not null && userId != game.Author.UserId) && role != Core.Roles.Administrator && role != Core.Roles.Moderator)
				approved = true;

			return Ok((await GameVersion.LoadAsync(gameId, approved)).Select(version => new GameVersionResponseDto(
					version.GameId, version.Name, version.Approved, version.Date)));
		}

		[HttpPost]
		[Authorize]
		[RequestSizeLimit(Limits.MaxGameVersionSize + 1048576)]
		public async Task<ActionResult<GameVersionResponseDto>> Upload(Guid gameId, [FromQuery] string name)
		{
			if (string.IsNullOrWhiteSpace(name))
				return BadRequest("Не все поля заполнены.");

			GameProfile? game = await GameProfile.LoadAsync(gameId);

			if (game is null)
				return NotFound("Такая игра не существует.");

			(Guid? userId, string role) = User.Authorize();

			if (userId is null)
				return Unauthorized("Не удалось войти в аккаунт.");

			if (game.Author.UserId != userId && role != Core.Roles.Administrator)
				return Forbid("Отказано в доступе.");

			GameVersion? version = await GameVersion.UploadAsync(gameId, name, Request.Body);

			return version is null
				? BadRequest("Не удалось создать версию игры.")
				: Ok(new GameVersionResponseDto(
					version.GameId, version.Name, version.Approved, version.Date));
		}

		[HttpPut("{name}/approval")]
		[Authorize(Roles = Core.Roles.Moderator + "," + Core.Roles.Administrator)]
		public async Task<IActionResult> SetApproval(Guid gameId, string name, [FromBody] UpdateGameVersionRequestDto dto) =>
			await GameVersion.UpdateAsync(gameId, name, dto.Approved) ? NoContent() : NotFound("Не удалось изменить одобрение игры.");

		[HttpDelete("{name}")]
		[Authorize(Roles = Core.Roles.Administrator)]
		public async Task<IActionResult> Delete(Guid gameId, string name) =>
			await GameVersion.DeleteAsync(gameId, name) ? NoContent() : NotFound("Такая игра не существует.");

		[HttpGet("{name}/download")]
		[Authorize]
		public async Task<IActionResult> Download(Guid gameId, string name)
		{
			GameProfile? game = await GameProfile.LoadAsync(gameId);

			if (game is null)
				return NotFound("Такая игра не существует.");

			(Guid? userId, string role) = User.Authorize();

			if (userId is null)
				return Unauthorized("Не удалось войти в аккаунт.");

			if (!game.Approved && game.Author.UserId != userId && role != Core.Roles.Moderator && role != Core.Roles.Administrator)
				return Forbid("Отказано в доступе.");

			bool found = await GameVersion.DownloadAsync(gameId, name, async (_, source) =>
			{
				Response.StatusCode = StatusCodes.Status200OK;
				Response.ContentType = "application/zip";

				ContentDispositionHeaderValue contentDisposition = new("attachment")
				{
					FileNameStar = name + ".zip"
				};

				Response.Headers.ContentDisposition = contentDisposition.ToString();
				Response.ContentLength = source.Length;

				await source.CopyToAsync(Response.Body);
			});

			if (!found && !Response.HasStarted)
				Response.StatusCode = StatusCodes.Status404NotFound;

			return new EmptyResult();
		}
	}
}
