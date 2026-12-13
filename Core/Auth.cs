namespace Core
{
	using System.IdentityModel.Tokens.Jwt;
	using System.Reflection.Metadata;
	using System.Security.Claims;
	using System.Text;

	using BCrypt.Net;

	using Database;
	using Database.Models;
	using Database.Repositories;

	using Microsoft.IdentityModel.Tokens;

	public class AuthTokens
	{
		public required Guid RefreshToken { get; set; }
		public required string AccessToken { get; set; }
	}

	public static class Auth
	{
		private static readonly string _jwtIssuer, _jwtAudience, _pepper;
		private static readonly SymmetricSecurityKey _jwtKey;
		private static readonly int _jwtMinutes, _refreshMinutes;

		public static TokenValidationParameters JwtValidationParameters => new()
		{
			ValidateIssuerSigningKey = true,
			ValidateIssuer = true,
			ValidateAudience = true,
			ValidateLifetime = true,
			IssuerSigningKey = _jwtKey,
			ValidIssuer = _jwtIssuer,
			ValidAudience = _jwtAudience
		};

		static Auth()
		{
			_jwtIssuer = Environment.GetEnvironmentVariable("JWT_ISSUER")!;
			_jwtAudience = Environment.GetEnvironmentVariable("JWT_AUDIENCE")!;
			string _jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET")!;
			_pepper = Environment.GetEnvironmentVariable("PEPPER") ?? string.Empty;

			if (_jwtIssuer is null || _jwtAudience is null || _jwtSecret is null)
				throw new ArgumentException("Отсутствуют данные для аутентификации.");

			if (int.TryParse(Environment.GetEnvironmentVariable("JWT_MINUTES"), out _jwtMinutes))
				_jwtMinutes = Math.Max(5, _jwtMinutes);
			else
				_jwtMinutes = 5;

			if (int.TryParse(Environment.GetEnvironmentVariable("REFRESH_MINUTES"), out _jwtMinutes))
				_refreshMinutes = Math.Max(30, _refreshMinutes);
			else
				_refreshMinutes = 43200;

			_jwtKey = new(Encoding.UTF8.GetBytes(_jwtSecret));
		}

		public static async Task<bool> RegisterAsync(string login, string password, string role, string? nickname = null, byte[]? avatar = null)
		{
			try
			{
				await Users.InsertAsync(login, BCrypt.HashPassword($"{_pepper}{password}"), role, nickname, avatar);
			}
			catch (DatabaseRepositoryException) { return false; }

			return true;
		}

		public static async Task<AuthTokens?> LoginAsync(string login, string password, string? deviceInfo = null)
		{
			User? user = await Users.SelectAsync(login);

			if (user is null || user.Banned)
				return null;

			if (!BCrypt.Verify($"{_pepper}{password}", user.PasswordHash))
				return null;

			Session session;

			try
			{
				session = await Sessions.InsertAsync(user.Id, deviceInfo);
			}
			catch (DatabaseRepositoryException) { return null; }

			Claim[] claims =
			[
				new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
				new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
				new Claim(ClaimTypes.Role, user.Role)
			];

			SigningCredentials credentials = new(_jwtKey, SecurityAlgorithms.HmacSha256);

			JwtSecurityToken token = new(
				issuer: _jwtIssuer,
				audience: _jwtAudience,
				claims: claims,
				expires: DateTime.UtcNow.AddMinutes(_jwtMinutes),
				signingCredentials: credentials);

			string accessToken = new JwtSecurityTokenHandler().WriteToken(token);

			return new AuthTokens() { AccessToken = accessToken, RefreshToken = session.RefreshToken };
		}

		public static async Task<AuthTokens?> AuthorizeAsync(Guid refreshToken, string? deviceInfo = null)
		{
			Session? session = await Sessions.SelectAsync(refreshToken);

			if (session is null)
				return null;

			if (session.Date + TimeSpan.FromMinutes(_refreshMinutes) < DateTime.UtcNow)
				return null;

			if (session.DeviceInfo != deviceInfo)
				return null;

			User? user = await Users.SelectAsync(session.UserId);

			if (user is null || user.Banned)
				return null;

			session = await Sessions.UpdateAsync(session.RefreshToken);

			Claim[] claims =
			[
				new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
				new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
				new Claim(ClaimTypes.Role, user.Role)
			];

			SigningCredentials credentials = new(_jwtKey, SecurityAlgorithms.HmacSha256);

			JwtSecurityToken token = new(
				issuer: _jwtIssuer,
				audience: _jwtAudience,
				claims: claims,
				expires: DateTime.UtcNow.AddMinutes(_jwtMinutes),
				signingCredentials: credentials);

			string accessToken = new JwtSecurityTokenHandler().WriteToken(token);

			return new AuthTokens() { AccessToken = accessToken, RefreshToken = session.RefreshToken };
		}

		public static async Task<ClaimsPrincipal?> AuthorizeAsync(string accessToken)
		{
			JwtSecurityTokenHandler handler = new();

			try
			{
				return handler.ValidateToken(accessToken, JwtValidationParameters, out SecurityToken _);
			}
			catch (ArgumentException) { return null; }
			catch (SecurityTokenException) { return null; }
		}

		public static (Guid? UserId, string Role) Authorize(this ClaimsPrincipal? principal)
		{
			if (principal is null)
				return (null, Roles.Guest);

			if (!Guid.TryParse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out Guid userId))
				return (null, Roles.Guest);

			string? role = principal.FindFirst(ClaimTypes.Role)?.Value ?? Roles.User;

			return (userId, role ?? Roles.User);
		}

		public static async Task<bool> UpdateCredentialsAsync(Guid userId, string password, string newPassword)
		{
			User? user = await Users.SelectAsync(userId);

			if (user is null)
				return false;

			if (!BCrypt.Verify($"{_pepper}{password}", user.PasswordHash))
				return false;

			await LogoutAsync(user.Id);

			try
			{
				await Users.UpdateAsync(user.Id,
					passwordHash: BCrypt.HashPassword($"{_pepper}{newPassword}"));
			}
			catch (DatabaseRepositoryException) { return false; }

			return true;
		}

		public static async Task<bool> LogoutAsync(Guid userId) =>
			await Sessions.DeleteByUser(userId) > 0;

		public static async Task<IEnumerable<(Guid RefreshToken, string? DeviceInfo, DateTime Date)>> GetSessionsAsync(Guid userId)
			=> (await Sessions.SelectByUserAsync(userId)).ToArray().Select(session => (session.RefreshToken, session.DeviceInfo, session.Date));

		public static async Task<int> CleanExpiredSessionsAsync() =>
			await Sessions.CleanAsync(TimeSpan.FromMinutes(_refreshMinutes));
	}
}