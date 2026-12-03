namespace Database.Repositories
{
	using Dapper;

	using global::Database.Models;

	using Npgsql;

	public static partial class Games
	{
		public static class Images
		{
			public static async Task<Game.Image> InsertAsync(Guid gameId, byte[] data)
			{
				try
				{
					return await Database.QueryAsync(async connection =>
						await connection.QuerySingleAsync<Game.Image>(@"
                        INSERT INTO game_images (game_id, data)
                        VALUES (@gameId, @data)
                        RETURNING *;",
						new { gameId, data }));
				}
				catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.ForeignKeyViolation)
				{ throw new DatabaseRepositoryException("Не удалось добавить изображение: такая игра не существует.", e); }
			}

			public static async Task<IEnumerable<Game.Image>> SelectAsync(Guid gameId) =>
				await Database.QueryAsync(async connection =>
					await connection.QueryAsync<Game.Image>("SELECT * FROM game_images WHERE game_id = @gameId;",
					new { gameId }));

			public static async Task<bool> DeleteAsync(Guid id) =>
				await Database.QueryAsync(async connection =>
					await connection.ExecuteAsync("DELETE FROM game_images WHERE id = @id;",
					new { id })) > 0;
		}
	}
}