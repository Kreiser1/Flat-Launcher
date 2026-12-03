namespace WebAPI.Controllers
{
    using Core;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Schema;

    [ApiController]
    [Route("api/games/{gameId:guid}/comments")]
    public sealed class CommentsController : ControllerBase
    {
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<CommentResponseDto>>> Get(
            Guid gameId, [FromQuery] int offset = 0, [FromQuery] int count = 20)
        {
            if (offset < 0 || count < 1)
                return BadRequest();
          
            return Ok((await GameProfile.LoadCommentsAsync(gameId, offset, count))
				.Select(comment => new CommentResponseDto(comment.CommentId,
                    new UserResponseDto(comment.Author.UserId, comment.Author.Nickname,
                        comment.Author.Avatar, comment.Author.Role, comment.Author.Date,
                        comment.Author.Banned), comment.Date, comment.Text)));
        }

        [HttpPost]
        [Authorize]
        public async Task<ActionResult<CommentResponseDto>> Create(Guid gameId, [FromBody] AddCommentRequestDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Text))
                return BadRequest();

            (Guid? userId, _) = User.Authorize();

            if (userId is null)
                return Unauthorized();

            GameProfile.Comment? comment = await GameProfile.AddCommentAsync(gameId, (Guid)userId, dto.Text);
           
            return comment is null ? Problem() : Created((string)null, new CommentResponseDto(comment.CommentId,
					new UserResponseDto(comment.Author.UserId, comment.Author.Nickname,
						comment.Author.Avatar, comment.Author.Role, comment.Author.Date,
						comment.Author.Banned), comment.Date, comment.Text));
        }

        [HttpPut("/api/comments/{commentId:guid}")]
        [Authorize]
        public async Task<ActionResult<CommentResponseDto>> Update(Guid commentId, [FromBody] EditCommentRequestDto dto)
        {
			if (string.IsNullOrWhiteSpace(dto.Text))
				return BadRequest();

			GameProfile.Comment? comment = await GameProfile.LoadCommentAsync(commentId);

            if (comment is null)
                return NotFound();

			(Guid? userId, string role) = User.Authorize();

            if (comment.Author.UserId != userId && role != Roles.Administrator)
                return Forbid();

            comment = await GameProfile.EditCommentAsync(commentId, dto.Text);

            return comment is null ? BadRequest() : Ok(new CommentResponseDto(comment.CommentId,
					new UserResponseDto(comment.Author.UserId, comment.Author.Nickname,
						comment.Author.Avatar, comment.Author.Role, comment.Author.Date,
						comment.Author.Banned), comment.Date, comment.Text));
        }

        [HttpDelete("/api/comments/{commentId:guid}")]
        [Authorize(Roles = Roles.Moderator + "," + Roles.Administrator)]
        public async Task<IActionResult> Delete(Guid commentId) =>
            await GameProfile.DeleteCommentAsync(commentId) ? NoContent() : NotFound();
    }
}
