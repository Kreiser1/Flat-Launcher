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
		public async Task<ActionResult<IEnumerable<GameVersionResponseDto>>> Get(Guid gameId, [FromQuery] bool? approved = true)
		{
			(_, string role) = User.Authorize();

			if (role != Roles.Administrator && role != Roles.Moderator)
				approved = true;

			return Ok((await GameVersion.LoadAsync(gameId, approved)).Select(version => new GameVersionResponseDto(
					version.GameId, version.Name, version.Approved, version.Date)));
		}

		[HttpPost]
		[Authorize]
		[RequestSizeLimit(Limits.MaxGameVersionSize + 1048576)]
		public async Task<ActionResult<GameVersionResponseDto>> Upload(Guid gameId, [FromBody] UploadGameVersionRequestDto dto)
		{
			GameProfile? game = await GameProfile.LoadAsync(gameId);

			if (game is null)
				return NotFound();

			(Guid? userId, string role) = User.Authorize();

			if (userId is null)
				return Unauthorized();

			if (game.Author.UserId != userId && role != Roles.Administrator)
				return Forbid();

			if (string.IsNullOrWhiteSpace(dto.Name) || dto.Data is null || dto.Data.Length <= 0)
				return BadRequest();

			await using var stream = new MemoryStream(dto.Data, writable: false);
			GameVersion? version = await GameVersion.UploadAsync(gameId, dto.Name, stream);

			return version is null ? BadRequest() : Ok(new GameVersionResponseDto(
					version.GameId, version.Name, version.Approved, version.Date));
		}

		[HttpPut("{name}/approval")]
		[Authorize(Roles = Roles.Moderator + "," + Roles.Administrator)]
		public async Task<IActionResult> SetApproval(Guid gameId, string name, [FromBody] UpdateGameVersionRequestDto dto)
		{
			return await GameVersion.UpdateAsync(gameId, name, dto.Approved) ? NoContent() : NotFound();
		}

		[HttpDelete("{name}")]
		[Authorize(Roles = Roles.Administrator)]
		public async Task<IActionResult> Delete(Guid gameId, string name) =>
			await GameVersion.DeleteAsync(gameId, name) ? NoContent() : NotFound();

		[HttpGet("{name}/download")]
		[Authorize]
		public async Task<IActionResult> Download(Guid gameId, string name)
		{
			GameProfile? game = await GameProfile.LoadAsync(gameId);

			if (game is null)
				return NotFound();

			(Guid? userId, string role) = User.Authorize();

			if (userId is null)
				return Unauthorized();

			if (!game.Approved && game.Author.UserId != userId && role != Roles.Moderator && role != Roles.Administrator)
				return Forbid();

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

			return StatusCode(Response.StatusCode);
		}
	}
}
