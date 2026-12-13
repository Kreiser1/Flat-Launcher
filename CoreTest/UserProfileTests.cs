namespace CoreTest
{
	using System.Security.Claims;

	using Core;

	using Xunit;

	[Collection(EnvironmentCollection.Name)]
	public class UserProfileTests
	{
		private static async Task<(Guid UserId, string Login)> CreateUserAsync(string role = Roles.User)
		{
			string login = TestData.Login;
			string nickname = TestData.Nickname;

			Assert.True(await Auth.RegisterAsync(login, TestData.Password, role, nickname: nickname));

			AuthTokens tokens = (await Auth.LoginAsync(login, TestData.Password, "device"))!;
			ClaimsPrincipal principal = (await Auth.AuthorizeAsync(tokens.AccessToken))!;
			(Guid? userId, string _) = principal.Authorize();

			return (userId!.Value, login);
		}

		[Fact]
		public async Task Load_ByUserId_ReturnsProfile()
		{
			(Guid userId, string _) = await CreateUserAsync();

			UserProfile? profile = await UserProfile.LoadAsync(userId);

			Assert.NotNull(profile);
			Assert.Equal(userId, profile!.UserId);
		}

		[Fact]
		public async Task Load_ByUnknownUserId_ReturnsNull()
		{
			UserProfile? profile = await UserProfile.LoadAsync(Guid.NewGuid());
			Assert.Null(profile);
		}

		[Fact]
		public async Task Load_Paged_RespectsLimit()
		{
			await CreateUserAsync();

			IEnumerable<UserProfile> page = (await UserProfile.LoadAsync(0, 5)).ToArray();
			Assert.True(page.Count() <= 5);
		}

		[Fact]
		public async Task Edit_UpdatesNickname()
		{
			(Guid userId, string _) = await CreateUserAsync();
			string newNickname = "upd" + Guid.NewGuid().ToString("N")[..6];

			UserProfile? edited = await UserProfile.EditAsync(userId, newNickname, null);

			Assert.NotNull(edited);
			Assert.Equal(newNickname, edited!.Nickname);
		}

		[Fact]
		public async Task Edit_InvalidNickname_ReturnsNull()
		{
			(Guid userId, string _) = await CreateUserAsync();

			UserProfile? edited = await UserProfile.EditAsync(userId, "!!", avatar: null);
			Assert.Null(edited);
		}

		[Fact]
		public async Task SetRole_ChangesRole()
		{
			(Guid userId, string _) = await CreateUserAsync(Roles.User);

			UserProfile? updated = await UserProfile.SetRoleAsync(userId, Roles.Moderator);

			Assert.NotNull(updated);
			Assert.Equal(Roles.Moderator, updated!.Role);
		}

		[Fact]
		public async Task SetRole_InvalidRole_ReturnsNull()
		{
			(Guid userId, string _) = await CreateUserAsync(Roles.User);

			UserProfile? updated = await UserProfile.SetRoleAsync(userId, "admeen");
			Assert.Null(updated);
		}

		[Fact]
		public async Task Ban_And_Unban_Work()
		{
			(Guid userId, string _) = await CreateUserAsync();

			UserProfile? banned = await UserProfile.BanAsync(userId);

			Assert.NotNull(banned);
			Assert.True(banned!.Banned);

			UserProfile? unbanned = await UserProfile.UnbanAsync(userId);

			Assert.NotNull(unbanned);
			Assert.False(unbanned!.Banned);
		}

		[Fact]
		public async Task Delete_RemovesUser()
		{
			(Guid userId, string _) = await CreateUserAsync();

			Assert.True(await UserProfile.DeleteAsync(userId));
			Assert.Null(await UserProfile.LoadAsync(userId));
		}

		[Fact]
		public async Task UserProfile_LoadPaged_WithZeroCount_ReturnsEmpty()
		{
			IEnumerable<UserProfile> page = (await UserProfile.LoadAsync(0, 0)).ToArray();
			Assert.Empty(page);
		}
	}
}