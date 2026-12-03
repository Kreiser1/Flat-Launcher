namespace WebAPI.Controllers
{
    using Core;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
	using Microsoft.AspNetCore.SignalR;

	using Schema;

    [ApiController]
    [Route("api/auth")]
    public sealed class AuthController : ControllerBase
    {
        public CookieOptions CookieOptions => new()
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Strict,
            Path = "/"
        };

        [HttpPost("register")]
        [AllowAnonymous]
		[RequestSizeLimit(Limits.MaxAvatarSize + 16384)]
		public async Task<IActionResult> Register([FromBody] RegisterRequestDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Login) || string.IsNullOrWhiteSpace(dto.Password))
                return BadRequest();

            return await Auth.RegisterAsync(dto.Login, dto.Password, Roles.User, dto.Nickname, dto.Avatar)
                ? StatusCode(StatusCodes.Status201Created)
                : BadRequest();
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Login) || string.IsNullOrWhiteSpace(dto.Password))
                return BadRequest();

            AuthTokens? tokens = await Auth.LoginAsync(dto.Login, dto.Password,
                Request.Headers.UserAgent.ToString());

            if (tokens is null)
                return Unauthorized();

			Response.Cookies.Append("access_token", tokens.AccessToken, CookieOptions);
			Response.Cookies.Append("refresh_token", tokens.RefreshToken.ToString(), CookieOptions);

			return NoContent();
        }

        [HttpPut("register")]
        [Authorize]
        public async Task<IActionResult> UpdateCredentials([FromBody] UpdateCredentialsRequestDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Password) ||
                string.IsNullOrWhiteSpace(dto.NewPassword))
                return BadRequest();

            (Guid? userId, _) = User.Authorize();

            if (userId is null)
                return Unauthorized();

            return await Auth.UpdateCredentialsAsync((Guid)userId, dto.Password, dto.NewPassword)
                ? NoContent()
                : BadRequest();
        }
    }
}
