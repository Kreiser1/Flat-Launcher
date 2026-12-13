namespace CoreTest
{
	using System.Security.Claims;
	using System.Text;

	using Core;

	using Xunit;

	[Collection(EnvironmentCollection.Name)]
	public class GameVersionTests
	{
		private static async Task<Guid> CreateUserAsync()
		{
			string login = TestData.Login;

			Assert.True(await Auth.RegisterAsync(login, TestData.Password, Roles.User, nickname: TestData.Nickname));

			AuthTokens tokens = (await Auth.LoginAsync(login, TestData.Password, "device"))!;
			ClaimsPrincipal principal = (await Auth.AuthorizeAsync(tokens.AccessToken))!;
			(Guid? userId, string _) = principal.Authorize();
			
			return userId!.Value;
		}

		private static Stream MakeStream(string content = "game-bytes")
			=> new MemoryStream(Encoding.UTF8.GetBytes(content));

		[Fact]
		public async Task Upload_Load_Update_Download_Delete()
		{
			Guid authorId = await CreateUserAsync();
			GameProfile game = (await GameProfile.CreateAsync(authorId, TestData.GameName))!;
			string versionName = TestData.VersionName;
			GameVersion? uploaded = await GameVersion.UploadAsync(game.GameId, versionName, MakeStream("payload"));
			
			Assert.NotNull(uploaded);
			Assert.Equal(versionName, uploaded!.Name);

			IEnumerable<GameVersion> loaded = (await GameVersion.LoadAsync(game.GameId)).ToArray();
			
			Assert.Contains(loaded, v => v.Name == versionName);

			Assert.True(await GameVersion.UpdateAsync(game.GameId, versionName, approved: true));

			byte[]? downloaded = null;

			bool ok = await GameVersion.DownloadAsync(game.GameId, versionName, (name, stream) =>
			{
				using (MemoryStream ms = new MemoryStream())
				{
					stream.CopyTo(ms);
					downloaded = ms.ToArray();
				}

				return Task.CompletedTask;
			});

			Assert.True(ok);
			Assert.NotNull(downloaded);
			Assert.Equal("payload", Encoding.UTF8.GetString(downloaded!));

			Assert.True(await GameVersion.DeleteAsync(game.GameId, versionName));
			
			GameVersion[] after = (await GameVersion.LoadAsync(game.GameId)).ToArray();
			
			Assert.DoesNotContain(after, v => v.Name == versionName);
		}

		[Fact]
		public async Task Upload_InvalidName_ReturnsNull()
		{
			Guid authorId = await CreateUserAsync();
			GameProfile game = (await GameProfile.CreateAsync(authorId, TestData.GameName))!;
			GameVersion? uploaded = await GameVersion.UploadAsync(game.GameId, "v1", MakeStream());

			Assert.Null(uploaded);
		}

		[Fact]
		public async Task Upload_DuplicateName_ReturnsNull()
		{
			Guid authorId = await CreateUserAsync();
			GameProfile game = (await GameProfile.CreateAsync(authorId, TestData.GameName))!;
			string versionName = TestData.VersionName;

			Assert.NotNull(await GameVersion.UploadAsync(game.GameId, versionName, MakeStream("a")));

			GameVersion? duplicate = await GameVersion.UploadAsync(game.GameId, versionName, MakeStream("b"));

			Assert.Null(duplicate);
		}

		[Fact]
		public async Task Upload_DuplicateContent_ReturnsNull()
		{
			Guid authorId = await CreateUserAsync();
			GameProfile game = (await GameProfile.CreateAsync(authorId, TestData.GameName))!;

			string first = TestData.VersionName;
			string second = TestData.VersionName;

			Assert.NotNull(await GameVersion.UploadAsync(game.GameId, first, MakeStream("same-bytes")));

			GameVersion? duplicate = await GameVersion.UploadAsync(game.GameId, second, MakeStream("same-bytes"));

			Assert.Null(duplicate);
		}

		[Fact]
		public void AllowedExtensions_ContainsExpected()
		{
			Assert.Contains(".lua", GameVersion.AllowedExtensions);
			Assert.Contains(".png", GameVersion.AllowedExtensions);
			Assert.DoesNotContain(".exe", GameVersion.AllowedExtensions);
		}
	}
}