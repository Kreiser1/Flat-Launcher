namespace CoreTest
{
	using Core;

	using Xunit;

	[Collection(EnvironmentCollection.Name)]
	public class CategoryTests
	{
		[Fact]
		public async Task Create_Load_Edit_Delete()
		{
			string name = TestData.CategoryName;

			Category? created = await Category.CreateAsync(name);

			Assert.NotNull(created);
			Assert.Equal(name, created!.Name);

			IEnumerable<Category> loaded = (await Category.LoadAsync(name)).ToArray();
			
			Assert.Contains(loaded, category => category.CategoryId == created.CategoryId);

			string newName = name + "new";
			Category? edited = await Category.EditAsync(created.CategoryId, newName);
			
			Assert.NotNull(edited);
			Assert.Equal(newName, edited!.Name);

			Assert.True(await Category.DeleteAsync(created.CategoryId));
			
			IEnumerable<Category> after = (await Category.LoadAsync(newName)).ToArray();
			Assert.DoesNotContain(after, category => category.CategoryId == created.CategoryId);
		}

		[Fact]
		public async Task Create_DuplicateName_ReturnsNull()
		{
			string name = TestData.CategoryName;
			Assert.NotNull(await Category.CreateAsync(name));

			Category? duplicate = await Category.CreateAsync(name);
			
			Assert.Null(duplicate);
		}

		[Fact]
		public async Task Create_InvalidName_ReturnsNull()
		{
			Category? created = await Category.CreateAsync("ab");
			Assert.Null(created);
		}

		[Fact]
		public async Task Load_WithoutFilter_ReturnsNonEmpty()
		{
			Assert.NotNull(await Category.CreateAsync(TestData.CategoryName));

			IEnumerable<Category> all = await Category.LoadAsync();
			Assert.NotEmpty(all);
		}

		[Fact]
		public async Task Category_LoadWithUnknownName_ReturnsEmpty()
		{
			IEnumerable<Category> loaded = (await Category.LoadAsync("does not exist " + Guid.NewGuid().ToString("N")[..6])).ToArray();
			Assert.Empty(loaded);
		}
	}
}