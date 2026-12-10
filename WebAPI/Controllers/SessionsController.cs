namespace WebAPI.Controllers
{
    using Core;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Schema;

    [ApiController]
    [Route("api/sessions")]
    [Authorize]
    public sealed class SessionsController : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IEnumerable<SessionResponseDto>>> GetMine()
        {
            (Guid? userId, _) = User.Authorize();

            if (userId is null)
                return Unauthorized("Не удалось войти в аккаунт.");

            return Ok((await Auth.GetSessionsAsync((Guid)userId)).Select(session =>
					new SessionResponseDto(session.RefreshToken, session.Date, session.DeviceInfo)));
        }

        [HttpDelete]
        public async Task<IActionResult> DeleteMine()
        {
            (Guid? userId, _) = User.Authorize();

            if (userId is null)
                return Unauthorized("Не удалось войти в аккаунт.");

            await Auth.LogoutAsync((Guid)userId);
            
            return NoContent();
        }
    }
}
