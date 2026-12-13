namespace CoreTest
{
	using System.Security.Claims;

	using Core;

	using Xunit;

	[Collection(EnvironmentCollection.Name)]
	public class GameProfileTests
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

		[Fact]
		public async Task Create_Load_Edit_Delete()
		{
			Guid authorId = await CreateUserAsync();
			string name = TestData.GameName;
			string description = TestData.Text;

			GameProfile? created = await GameProfile.CreateAsync(authorId, name, description: description);
			
			Assert.NotNull(created);
			Assert.Equal(name, created!.Name);
			Assert.Equal(authorId, created.Author.UserId);

			GameProfile? loaded = await GameProfile.LoadAsync(created.GameId);
			
			Assert.NotNull(loaded);

			string newDescription = TestData.Text;
			GameProfile? edited = await GameProfile.EditAsync(created.GameId, description: newDescription);
			
			Assert.NotNull(edited);
			Assert.Equal(newDescription, edited!.Description);

			Assert.True(await GameProfile.DeleteAsync(created.GameId));
			Assert.Null(await GameProfile.LoadAsync(created.GameId));
		}

		[Fact]
		public async Task Create_InvalidName_ReturnsNull()
		{
			Guid authorId = await CreateUserAsync();

			GameProfile? created = await GameProfile.CreateAsync(authorId, "!!");
			Assert.Null(created);
		}

		[Fact]
		public async Task Create_DuplicateNameForSameAuthor_ReturnsNull()
		{
			Guid authorId = await CreateUserAsync();
			string name = TestData.GameName;

			Assert.NotNull(await GameProfile.CreateAsync(authorId, name));

			GameProfile? duplicate = await GameProfile.CreateAsync(authorId, name);

			Assert.Null(duplicate);
		}

		[Fact]
		public async Task Create_WithCategories_StoresThem()
		{
			Guid authorId = await CreateUserAsync();
			Category? category = await Category.CreateAsync(TestData.CategoryName);
			Assert.NotNull(category);

			Guid[] categories = { category!.CategoryId };
			GameProfile? created = await GameProfile.CreateAsync(
				authorId, TestData.GameName, categories: categories);

			Assert.NotNull(created);
			Assert.Contains(category.Name, created!.Categories);
		}

		[Fact]
		public async Task LoadPaged_RespectsLimitAndFiltersByAuthor()
		{
			Guid authorId = await CreateUserAsync();
			Assert.NotNull(await GameProfile.CreateAsync(authorId, TestData.GameName));

			IEnumerable<GameProfile> page = (await GameProfile.LoadAsync(0, 100, authorId: authorId)).ToArray();
		
			Assert.NotEmpty(page);
			Assert.All(page, game => Assert.Equal(authorId, game.Author.UserId));
		}

		[Fact]
		public async Task Comments_Add_Load_Edit_Delete()
		{
			Guid authorId = await CreateUserAsync();
			GameProfile game = (await GameProfile.CreateAsync(authorId, TestData.GameName))!;

			string text = TestData.Text;
			GameProfile.Comment? comment = await GameProfile.AddCommentAsync(game.GameId, authorId, text);
			
			Assert.NotNull(comment);
			Assert.Equal(text, comment!.Text);

			IEnumerable<GameProfile.Comment> comments = (await GameProfile.LoadCommentsAsync(game.GameId, 0, 10)).ToArray();

			Assert.Contains(comments, comment => comment.CommentId == comment.CommentId);

			string editedText = TestData.Text;
			GameProfile.Comment? edited = await GameProfile.EditCommentAsync(comment.CommentId, editedText);
			
			Assert.NotNull(edited);
			Assert.Equal(editedText, edited!.Text);

			Assert.True(await GameProfile.DeleteCommentAsync(comment.CommentId));

			IEnumerable<GameProfile.Comment> after = (await GameProfile.LoadCommentsAsync(game.GameId, 0, 10)).ToArray();

			Assert.DoesNotContain(after, comment => comment.CommentId == comment.CommentId);
		}

		[Fact]
		public async Task Comments_InvalidText_ReturnsNull()
		{
			Guid authorId = await CreateUserAsync();
			GameProfile game = (await GameProfile.CreateAsync(authorId, TestData.GameName))!;

			GameProfile.Comment? comment = await GameProfile.AddCommentAsync(game.GameId, authorId, "!!");
			Assert.Null(comment);
		}

		[Fact]
		public async Task Images_Add_Load_Delete()
		{
			Guid authorId = await CreateUserAsync();
			GameProfile game = (await GameProfile.CreateAsync(authorId, TestData.GameName))!;

			byte[] data = { 1, 2, 3, 4 };
			Guid? imageId = await GameProfile.AddImageAsync(game.GameId, data);

			Assert.NotNull(imageId);

			IEnumerable<(Guid ImageId, byte[] Data)> images = (await GameProfile.LoadImagesAsync(game.GameId)).ToArray();
			Assert.Contains(images, image => image.ImageId == imageId!.Value);

			await GameProfile.DeleteImageAsync(imageId!.Value);
			(Guid ImageId, byte[] Data)[] after = (await GameProfile.LoadImagesAsync(game.GameId)).ToArray();
			
			Assert.DoesNotContain(after, image => image.ImageId == imageId!.Value);
		}

		[Fact]
		public async Task Rate_Upsert_And_Clear()
		{
			Guid authorId = await CreateUserAsync();
			Guid raterId = await CreateUserAsync();
			GameProfile game = (await GameProfile.CreateAsync(authorId, TestData.GameName))!;

			Assert.True(await GameProfile.RateAsync(game.GameId, raterId, 1));

			GameProfile reloaded = (await GameProfile.LoadAsync(game.GameId))!;

			Assert.True(reloaded.Rating.Likes >= 1);

			Assert.True(await GameProfile.RateAsync(game.GameId, raterId, -1));

			reloaded = (await GameProfile.LoadAsync(game.GameId))!;

			Assert.True(reloaded.Rating.Dislikes >= 1);

			Assert.True(await GameProfile.RateAsync(game.GameId, raterId, null));

			reloaded = (await GameProfile.LoadAsync(game.GameId))!;

			Assert.Equal(0, reloaded.Rating.Total);
		}

		[Fact]
		public async Task GameProfile_LoadNonexistent_ReturnsNull()
		{
			GameProfile? loaded = await GameProfile.LoadAsync(Guid.NewGuid());
			Assert.Null(loaded);
		}

		[Fact]
		public async Task GameProfile_EditNonexistent_ReturnsNull()
		{
			GameProfile? edited = await GameProfile.EditAsync(Guid.NewGuid(), name: TestData.GameName);
			Assert.Null(edited);
		}

		[Fact]
		public async Task GameProfile_LoadPaged_WithZeroCount_ReturnsEmpty()
		{
			IEnumerable<GameProfile> page = (await GameProfile.LoadAsync(0, 0)).ToArray();
			Assert.Empty(page);
		}

		[Fact]
		public async Task GameComments_LoadPaged_WithZeroCount_ReturnsEmpty()
		{
			IEnumerable<GameProfile.Comment> comments = (await GameProfile.LoadCommentsAsync(Guid.NewGuid(), 0, 0)).ToArray();
			Assert.Empty(comments);
		}
	}
}