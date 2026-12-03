namespace Database.Repositories
{
	using Dapper;

	using global::Database.Models;

	using Npgsql;

	public static partial class Games
	{
		public static class Ratings
		{
			public static async Task<Game.Rating> InsertAsync(Guid gameId, Guid userId, int value)
			{
				try
				{
					return await Database.QueryAsync(async connection =>
						await connection.QuerySingleAsync<Game.Rating>(@"
                        INSERT INTO game_ratings (game_id, user_id, value)
                        VALUES (@gameId, @userId, @value)
                        RETURNING *;",
						new { gameId, userId, value }));
				}
				catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
				{ throw new DatabaseRepositoryException("Не удалось добавить оценку игры: пользователь уже оценил эту игру.", e); }
				catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.ForeignKeyViolation)
				{ throw new DatabaseRepositoryException("Не удалось добавить оценку игры: такая игра или пользователь не существует.", e); }
			}

			public static async Task<Game.Rating?> SelectAsync(Guid gameId, Guid userId) =>
				await Database.QueryAsync(async connection =>
					await connection.QuerySingleOrDefaultAsync<Game.Rating>(@"
                    SELECT * FROM game_ratings
                    WHERE game_id = @gameId AND user_id = @userId;",
					new { gameId, userId }));

			public static async Task<IEnumerable<Game.Rating>> SelectByGameAsync(Guid gameId) =>
				await Database.QueryAsync(async connection =>
					await connection.QueryAsync<Game.Rating>("SELECT * FROM game_ratings WHERE game_id = @gameId;",
					new { gameId }));

			public static async Task<IEnumerable<Game.Rating>> SelectByUserAsync(Guid userId) =>
				await Database.QueryAsync(async connection =>
					await connection.QueryAsync<Game.Rating>("SELECT * FROM game_ratings WHERE user_id = @userId;",
					new { userId }));

			public static async Task<Game.Rating> UpdateAsync(Guid gameId, Guid userId, int value)
			{
				Game.Rating? rating = await Database.QueryAsync(async connection =>
					await connection.QuerySingleOrDefaultAsync<Game.Rating>(@"
                    UPDATE game_ratings SET value = @value
                    WHERE game_id = @gameId AND user_id = @userId
                    RETURNING *;",
					new { gameId, userId, value }));

				return rating ?? throw new DatabaseRepositoryException("Не удалось обновить оценку: такая оценка не существует.");
			}

			public static async Task<bool> DeleteAsync(Guid gameId, Guid userId) =>
				await Database.QueryAsync(async connection =>
					await connection.ExecuteAsync("DELETE FROM game_ratings WHERE game_id = @gameId AND user_id = @userId;",
					new { gameId, userId })) > 0;
		}
	}
}
