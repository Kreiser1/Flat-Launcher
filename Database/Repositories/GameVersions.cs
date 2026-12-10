namespace Database.Repositories
{
	using System.Data;

	using Dapper;

	using global::Database.Models;

	using Npgsql;

	using NpgsqlTypes;

	public static class GameVersions
	{
		public static async Task<GameVersion.Preview> InsertAsync(
			Guid gameId, string name, Stream data)
		{
			try
			{
				return await Database.QueryAsync(async connection =>
				{
					await using NpgsqlCommand cmd = new(@"
						INSERT INTO game_versions (game_id, name, data)
						VALUES (@gameId, @name, @data)
						RETURNING *;", connection);

					cmd.Parameters.AddWithValue("gameId", gameId);
					cmd.Parameters.AddWithValue("name", name);
					cmd.Parameters.Add(new NpgsqlParameter("data", NpgsqlDbType.Bytea) { Value = data });

					await using NpgsqlDataReader reader = await cmd.ExecuteReaderAsync();

					if (await reader.ReadAsync())
					{
						return new GameVersion.Preview
						{
							Id = reader.GetGuid(reader.GetOrdinal("id")),
							GameId = reader.GetGuid(reader.GetOrdinal("game_id")),
							Name = reader.GetString(reader.GetOrdinal("name"))
						};
					}

					throw new DatabaseException("Не удалось получить запись игры.");
				});
			}
			catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.CheckViolation)
			{ throw new DatabaseRepositoryException("Не удалось добавить версию: некорректное имя.", e); }
			catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
			{ throw new DatabaseRepositoryException("Не удалось добавить версию: такая версия уже существует.", e); }
			catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.ForeignKeyViolation)
			{ throw new DatabaseRepositoryException("Не удалось добавить версию: такой игры не существует.", e); }
		}

		//public static async Task<GameVersion?> SelectAsync(Guid gameId, string name) =>
		//	await Database.QueryAsync(async connection =>
		//		await connection.QuerySingleOrDefaultAsync<GameVersion>(
		//			@"SELECT * FROM game_versions
		//                  WHERE game_id = @gameId AND name = @name;",
		//			new { gameId, name }));

		public static async Task<bool> DownloadAsync(Guid gameId, string name,
			Func<string, Stream, Task> callback)
		{
			return await Database.QueryAsync(async connection =>
			{
				await using NpgsqlCommand command = new(@"
					SELECT hash, data FROM game_versions
					WHERE game_id = @gameId AND name = @name;",
					connection);

				command.Parameters.AddWithValue("gameId", gameId);
				command.Parameters.AddWithValue("name", name);

				await using NpgsqlDataReader reader =
					await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess | CommandBehavior.SingleRow);

				if (!await reader.ReadAsync())
					return false;

				string hash = reader.GetString(0);
				await using Stream data = reader.GetStream(1);

				await callback(hash, data);
				return true;
			});
		}

		public static async Task UpdateAsync(Guid gameId, string name, bool approved)
		{
			int rowsAffected = await Database.QueryAsync(async connection =>
				await connection.ExecuteAsync(
				"UPDATE game_versions SET approved = @approved WHERE game_id = @gameId AND name = @name;",
				new { gameId, name, approved }));

			if (rowsAffected <= 0)
				throw new DatabaseRepositoryException("Не удалось обновить данные версии игры: такая версия игры не существует.");
		}

		public static async Task<bool> DeleteAsync(Guid gameId, string name) =>
			await Database.QueryAsync(async connection =>
				await connection.ExecuteAsync("DELETE FROM game_versions WHERE game_id = @gameId AND name = @name;",
				new { gameId, name })) > 0;

		public static class Previews
		{
			public static async Task<IEnumerable<GameVersion.Preview>> SelectAsync(Guid gameId, bool? approved = null)
			{
				return await Database.QueryAsync(async connection =>
					await connection.QueryAsync<GameVersion.Preview>(@"
                    SELECT id, game_id, name, approved, date
                    FROM game_versions
                    WHERE game_id = @gameId
                    AND (@approved IS NULL OR approved = @approved);",
					new { gameId, approved }));
			}
		}
	}
}
