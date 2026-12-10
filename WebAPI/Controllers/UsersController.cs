namespace WebAPI.Controllers
{
    using Core;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Schema;

    [ApiController]
    [Route("api/users")]
    public sealed class UsersController : ControllerBase
    {
        [HttpGet("{userId:guid}")]
        [AllowAnonymous]
        public async Task<ActionResult<UserResponseDto>> Get(Guid userId)
        {
            UserProfile? user = await UserProfile.LoadAsync(userId);
            
            return user is null ? NotFound("Такой пользователь не существует.") : Ok(new UserResponseDto(
                user.UserId, user.Nickname, user.Avatar, user.Role, user.Date, user.Banned
            ));
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<ActionResult<UserResponseDto>> GetMe()
        {
            (Guid? userId, _) = User.Authorize();

            if (userId is null)
                return Unauthorized("Не удалось войти в аккаунт.");

            UserProfile? user = await UserProfile.LoadAsync((Guid)userId);

			return user is null ? NotFound() : Ok(new UserResponseDto(
				user.UserId, user.Nickname, user.Avatar, user.Role, user.Date, user.Banned));
		}

        [HttpGet]
        [Authorize(Roles = Core.Roles.Administrator)]
        public async Task<ActionResult<IEnumerable<UserResponseDto>>> Get(
            [FromQuery] int offset = 0,
            [FromQuery] int count = 20,
            [FromQuery] string? login = null,
            [FromQuery] string? role = null,
            [FromQuery] string? nickname = null)
        {
            if (offset < 0 || count < 1)
                return BadRequest("Неверное количество или смещение.");

            return Ok((await UserProfile.LoadAsync(offset, count, login, role, nickname)).Select(user => new UserResponseDto(
				user.UserId, user.Nickname, user.Avatar, user.Role, user.Date, user.Banned)));
        }

        [HttpPut("me")]
        [Authorize]
		[RequestSizeLimit(Limits.MaxAvatarSize + 16384)]
        public async Task<ActionResult<UserResponseDto>> UpdateMe([FromBody] EditUserRequestDto dto)
        {
            (Guid? userId, _) = User.Authorize();

            if (userId is null)
                return Unauthorized("Не удалось войти в аккаунт.");

            UserProfile? user = await UserProfile.EditAsync((Guid)userId, dto.Nickname, dto.Avatar);

            return user is null ? NotFound("Такой пользователь не существует.") : Ok(new UserResponseDto(
				user.UserId, user.Nickname, user.Avatar, user.Role, user.Date, user.Banned));
        }

        [HttpPut("{userId:guid}")]
		[Authorize(Roles = Core.Roles.Administrator)]
		public async Task<ActionResult<UserResponseDto>> Update(Guid userId, [FromBody] EditUserRequestDto dto)
		{
			UserProfile? user = await UserProfile.EditAsync(userId, dto.Nickname, dto.Avatar);

			return user is null ? NotFound("Такой пользователь не существует.") : Ok(new UserResponseDto(
				user.UserId, user.Nickname, user.Avatar, user.Role, user.Date, user.Banned));
		}

		[HttpPut("{userId:guid}/role")]
        [Authorize(Roles = Core.Roles.Administrator)]
        public async Task<ActionResult<UserResponseDto>> SetRole(Guid userId, [FromBody] SetUserRoleRequestDto dto)
        {
            if (dto.Role != Core.Roles.User && dto.Role != Core.Roles.Moderator && dto.Role != Core.Roles.Administrator)
                return BadRequest("Неверная роль.");

            UserProfile? user = await UserProfile.SetRoleAsync(userId, dto.Role);
           
            return user is null ? NotFound("Такой пользователь не существует.") : Ok(new UserResponseDto(
				user.UserId, user.Nickname, user.Avatar, user.Role, user.Date, user.Banned));
        }

        [HttpPut("{userId:guid}/ban")]
        [Authorize(Roles = Core.Roles.Moderator + "," + Core.Roles.Administrator)]
        public async Task<ActionResult<UserResponseDto>> Ban(Guid userId)
        {
            UserProfile? user = await UserProfile.BanAsync(userId);

            return user is null ? NotFound("Такой пользователь не существует.") : Ok(new UserResponseDto(
				user.UserId, user.Nickname, user.Avatar, user.Role, user.Date, user.Banned));
        }

        [HttpDelete("{userId:guid}/ban")]
        [Authorize(Roles = Core.Roles.Administrator)]
        public async Task<ActionResult<UserResponseDto>> Unban(Guid userId)
        {
            UserProfile? user = await UserProfile.UnbanAsync(userId);

            return user is null ? NotFound("Такой пользователь не существует.") : Ok(new UserResponseDto(
				user.UserId, user.Nickname, user.Avatar, user.Role, user.Date, user.Banned));
        }

        [HttpDelete("{userId:guid}")]
        [Authorize(Roles = Core.Roles.Administrator)]
        public async Task<IActionResult> Delete(Guid userId)
        {
            return await UserProfile.DeleteAsync(userId) ? NoContent() : NotFound("Такой пользователь не существует.");
        }
    }
}
