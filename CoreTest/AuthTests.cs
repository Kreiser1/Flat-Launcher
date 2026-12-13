namespace CoreTest
{
	using System.Security.Claims;

	using Core;

	using Xunit;

	[Collection(EnvironmentCollection.Name)]
	public class AuthTests
	{
		[Fact]
		public async Task Register_ThenLogin_Succeeds()
		{
			string login = TestData.Login;

			bool registered = await Auth.RegisterAsync(login, TestData.Password, Roles.User, nickname: TestData.Nickname);
			Assert.True(registered);

			AuthTokens? tokens = await Auth.LoginAsync(login, TestData.Password, "device-1");

			Assert.NotNull(tokens);
			Assert.False(string.IsNullOrWhiteSpace(tokens!.AccessToken));
			Assert.NotEqual(Guid.Empty, tokens.RefreshToken);
		}

		[Fact]
		public async Task Register_DuplicateLogin_ReturnsFalse()
		{
			string login = TestData.Login;

			Assert.True(await Auth.RegisterAsync(login, TestData.Password, Roles.User));
			Assert.False(await Auth.RegisterAsync(login, TestData.Password, Roles.User));
		}

		[Fact]
		public async Task Register_InvalidLogin_ReturnsFalse()
		{
			bool registered = await Auth.RegisterAsync("a-b", TestData.Password, Roles.User);
			Assert.False(registered);
		}

		[Fact]
		public async Task Register_InvalidRole_ReturnsFalse()
		{
			bool registered = await Auth.RegisterAsync(TestData.Login, TestData.Password, "admeen");
			Assert.False(registered);
		}

		[Fact]
		public async Task Login_WrongPassword_ReturnsNull()
		{
			string login = TestData.Login;
			Assert.True(await Auth.RegisterAsync(login, TestData.Password, Roles.User));

			AuthTokens? tokens = await Auth.LoginAsync(login, "Incorrect123!", "device");
			Assert.Null(tokens);
		}

		[Fact]
		public async Task Login_UnknownUser_ReturnsNull()
		{
			AuthTokens? tokens = await Auth.LoginAsync(TestData.Login, TestData.Password, "device");
			Assert.Null(tokens);
		}

		[Fact]
		public async Task Authorize_WithRefreshToken_RotatesAndReturnsNewAccessToken()
		{
			string login = TestData.Login;
			Assert.True(await Auth.RegisterAsync(login, TestData.Password, Roles.User));

			AuthTokens? tokens = await Auth.LoginAsync(login, TestData.Password, "device-x");
			AuthTokens? rotated = await Auth.AuthorizeAsync(tokens.RefreshToken, "device-x");

			Assert.NotNull(rotated);
			Assert.False(string.IsNullOrWhiteSpace(rotated!.AccessToken));
			Assert.NotEqual(tokens.RefreshToken, rotated.RefreshToken);
		}

		[Fact]
		public async Task Authorize_WithRefreshToken_WrongDevice_ReturnsNull()
		{
			string login = TestData.Login;
			Assert.True(await Auth.RegisterAsync(login, TestData.Password, Roles.User));

			AuthTokens? tokens = await Auth.LoginAsync(login, TestData.Password, "device-a");
			AuthTokens? rotated = await Auth.AuthorizeAsync(tokens.RefreshToken, "device-b");

			Assert.Null(rotated);
		}

		[Fact]
		public async Task Authorize_WithUnknownRefreshToken_ReturnsNull()
		{
			AuthTokens? rotated = await Auth.AuthorizeAsync(Guid.NewGuid(), "device");
			Assert.Null(rotated);
		}

		[Fact]
		public async Task Authorize_WithAccessToken_ResolvesClaims()
		{
			string login = TestData.Login;
			Assert.True(await Auth.RegisterAsync(login, TestData.Password, Roles.Moderator));

			AuthTokens tokens = (await Auth.LoginAsync(login, TestData.Password, "device"))!;
			ClaimsPrincipal? principal = await Auth.AuthorizeAsync(tokens.AccessToken);

			Assert.NotNull(principal);

			(Guid? userId, string role) = principal!.Authorize();

			Assert.NotNull(userId);
			Assert.Equal(Roles.Moderator, role);
		}

		[Fact]
		public async Task Authorize_WithInvalidAccessToken_ReturnsNull()
		{
			ClaimsPrincipal? principal = await Auth.AuthorizeAsync("not.a.jwt");
			Assert.Null(principal);
		}

		[Fact]
		public void Authorize_Extension_NullPrincipal_ReturnsGuest()
		{
			ClaimsPrincipal? principal = null;
			(Guid? userId, string role) = principal.Authorize();

			Assert.Null(userId);
			Assert.Equal(Roles.Guest, role);
		}

		[Fact]
		public async Task UpdateCredentials_ChangesPassword_OldPasswordFails()
		{
			string login = TestData.Login;
			const string oldPassword = "OldPass123!";
			const string newPassword = "NewPass123!";

			Assert.True(await Auth.RegisterAsync(login, oldPassword, Roles.User));

			AuthTokens tokens = (await Auth.LoginAsync(login, oldPassword, "device"))!;
			ClaimsPrincipal principal = (await Auth.AuthorizeAsync(tokens.AccessToken))!;
			(Guid? userId, string _) = principal.Authorize();

			bool changed = await Auth.UpdateCredentialsAsync(userId!.Value, oldPassword, newPassword);
			Assert.True(changed);

			Assert.Null(await Auth.LoginAsync(login, oldPassword, "device"));
			Assert.NotNull(await Auth.LoginAsync(login, newPassword, "device"));
		}

		[Fact]
		public async Task Logout_InvalidatesSessions()
		{
			string login = TestData.Login;

			Assert.True(await Auth.RegisterAsync(login, TestData.Password, Roles.User));

			AuthTokens tokens = (await Auth.LoginAsync(login, TestData.Password, "device"))!;
			ClaimsPrincipal principal = (await Auth.AuthorizeAsync(tokens.AccessToken))!;
			(Guid? userId, string _) = principal.Authorize();

			Assert.True(await Auth.LogoutAsync(userId!.Value));
			Assert.Null(await Auth.AuthorizeAsync(tokens.RefreshToken, "device"));
		}

		[Fact]
		public async Task GetSessions_ReturnsActiveSessions()
		{
			string login = TestData.Login;
			Assert.True(await Auth.RegisterAsync(login, TestData.Password, Roles.User));

			AuthTokens tokens = (await Auth.LoginAsync(login, TestData.Password, "device-1"))!;
			ClaimsPrincipal principal = (await Auth.AuthorizeAsync(tokens.AccessToken))!;
			(Guid? userId, string _) = principal.Authorize();

			IEnumerable<(Guid RefreshToken, string? DeviceInfo, DateTime Date)> sessions =
				await Auth.GetSessionsAsync(userId!.Value);

			Assert.Contains(sessions, session => session.DeviceInfo == "device-1");
		}

		[Fact]
		public async Task BannedUser_CannotLogin()
		{
			string login = TestData.Login;
			Assert.True(await Auth.RegisterAsync(login, TestData.Password, Roles.User));

			AuthTokens tokens = (await Auth.LoginAsync(login, TestData.Password, "device"))!;
			ClaimsPrincipal principal = (await Auth.AuthorizeAsync(tokens.AccessToken))!;
			(Guid? userId, string _) = principal.Authorize();

			UserProfile? banned = await UserProfile.BanAsync(userId!.Value);

			Assert.NotNull(banned);
			Assert.True(banned!.Banned);

			Assert.Null(await Auth.LoginAsync(login, TestData.Password, "device"));
		}
	}
}