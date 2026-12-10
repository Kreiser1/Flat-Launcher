namespace Database.Repositories
{
	using Dapper;

	using global::Database.Models;

	using Npgsql;

	public static class Categories
	{
		public static async Task<Category> InsertAsync(string name)
		{
			try
			{
				return await Database.QueryAsync(async connection =>
					await connection.QuerySingleAsync<Category>(@"
                        INSERT INTO categories (name)
                        VALUES (@name)
                        RETURNING *;",
						new { name }));
			}
			catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.CheckViolation)
			{ throw new DatabaseRepositoryException("Не удалось добавить категорию: некорректное имя.", e); }
			catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
			{ throw new DatabaseRepositoryException("Не удалось добавить категорию: категория с таким именем уже существует.", e); }
		}

		public static async Task<Category?> SelectAsync(Guid id) =>
			await Database.QueryAsync(async connection =>
				await connection.QuerySingleOrDefaultAsync<Category>(@"
					SELECT * FROM categories
					WHERE id = @id;",
					new { id }));

		public static async Task<IEnumerable<Category>> SelectAsync(string? name = null) =>
			await Database.QueryAsync(async connection =>
				await connection.QueryAsync<Category>("SELECT * FROM categories;",
					new { name, pattern = $"%{name}%" }));

		public static async Task<Category> UpdateAsync(Guid id, string name)
		{
			try
			{
				Category? result = await Database.QueryAsync(async connection =>
					await connection.QuerySingleOrDefaultAsync<Category>(@"
                        UPDATE categories SET name = @name
                        WHERE id = @id RETURNING *;", new { id, name }));

				return result ?? throw new DatabaseRepositoryException("Не удалось обновить категорию: такой категории не существует.");
			}
			catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.CheckViolation)
			{ throw new DatabaseRepositoryException("Не удалось обновить категорию: некорректное имя.", e); }
			catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
			{ throw new DatabaseRepositoryException("Не удалось обновить категорию: такая категория уже существует.", e); }
		}

		public static async Task<bool> DeleteAsync(Guid id) =>
			await Database.QueryAsync(async connection =>
				await connection.ExecuteAsync("DELETE FROM categories WHERE id = @id;",
				new { id })) > 0;
	}
}
