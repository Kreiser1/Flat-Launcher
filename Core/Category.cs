namespace Core
{
	using Database;
	using Database.Models;
	using Database.Repositories;

	using _Category = global::Database.Models.Category;

	public sealed class Category
	{
		public Guid CategoryId { get; set; } = Guid.NewGuid();
		public required string Name { get; set; }

		internal Category() { }

		private static Category? ToViewModel(_Category? category) =>
			category is null ? null : new()
			{
				CategoryId = category.Id,
				Name = category.Name
			};

		public static async Task<Category?> CreateAsync(string name)
		{
			try
			{
				return ToViewModel(await Categories.InsertAsync(name));
			}
			catch (DatabaseRepositoryException) { return null; }
		}

		public static async Task<IEnumerable<Category>> LoadAsync(string? name = null) =>
			(await Categories.SelectAsync(name))
				.Select(category => ToViewModel(category))
				.Where(category => category is not null)
				.ToArray()!;

		public static async Task<Category?> EditAsync(Guid categoryId, string name)
		{
			try
			{
				return ToViewModel(await Categories.UpdateAsync(categoryId, name));
			}
			catch (DatabaseRepositoryException) { return null; }
		}

		public static async Task<bool> DeleteAsync(Guid categoryId) =>
			await Categories.DeleteAsync(categoryId);
	}
}