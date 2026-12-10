namespace Schema
{
	// Auth
	public sealed record RegisterRequestDto(string Login, string Password, string? Nickname = null, byte[]? Avatar = null);
	public sealed record LoginRequestDto(string Login, string Password);
	public sealed record UpdateCredentialsRequestDto(string Password, string NewPassword);
	public sealed record AuthTokensResponseDto(string AccessToken, Guid RefreshToken);

	public static class Roles
	{
		public const string Administrator = "administrator";
		public const string Moderator = "moderator";
		public const string User = "user";
		public const string Guest = "guest";
	}

	public static class GameVersionAllowedExtensions
	{
		public static readonly IReadOnlyList<string> AllowedExtensions =
			[".lua", ".wav", ".png", ".jpg", ".jpeg"];
	}

	// Sessions
	public sealed record SessionResponseDto(Guid RefreshToken, DateTime Date, string? DeviceInfo);

	// Users
	public sealed record UserResponseDto(
		Guid UserId, string Nickname, byte[]? Avatar, string Role, DateTime Date, bool Banned);
	public sealed record EditUserRequestDto(string? Nickname = null, byte[]? Avatar = null);
	public sealed record SetUserRoleRequestDto(string Role);

	// Categories
	public sealed record CategoryResponseDto(Guid CategoryId, string Name);
	public sealed record CreateCategoryRequestDto(string Name);
	public sealed record EditCategoryRequestDto(string Name);

	// Games
	public sealed record GameRatingResponseDto(int Likes, int Dislikes, int Total);
	public sealed record GameResponseDto(
		Guid GameId,
		UserResponseDto Author,
		string Name,
		byte[]? Icon,
		DateTime Date,
		string? Description,
		bool Approved,
		IEnumerable<string> Categories,
		GameRatingResponseDto Rating);
	public sealed record CreateGameRequestDto(string Name, byte[]? Icon = null, string? Description = null, IEnumerable<Guid>? Categories = null);
	public sealed record EditGameRequestDto(string? Name = null, byte[]? Icon = null, string? Description = null, IEnumerable<Guid>? Categories = null);
	public sealed record SetGameApprovalRequestDto(bool Approved);

	// Comments
	public sealed record AddCommentRequestDto(string Text);
	public sealed record EditCommentRequestDto(string Text);
	public sealed record CommentResponseDto(Guid CommentId, UserResponseDto Author, DateTime Date, string Text);

	// Game images
	public sealed record AddGameImageRequestDto(byte[] Data);
	public sealed record GameImageResponseDto(Guid ImageId, byte[] Data);

	// Game versions
	public sealed record UploadGameVersionRequestDto(string Name);
	public sealed record UpdateGameVersionRequestDto(bool Approved);
	public sealed record GameVersionResponseDto(Guid GameId, string Name, bool Approved, DateTime Date);
}
