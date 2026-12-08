namespace Database.Repositories
{
	using Dapper;

	using global::Database.Models;

	using Npgsql;

	public static class Sessions
	{
		/*
		CREATE TABLE IF NOT EXISTS sessions (
			refresh_token UUID PRIMARY KEY DEFAULT gen_random_uuid(),
			user_id UUID NOT NULL,
			device_info VARCHAR(128),
			date TIMESTAMPTZ NOT NULL DEFAULT now(),
			CONSTRAINT FK_user_id FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE ON UPDATE CASCADE
		); 
		*/

		public static async Task<Session> InsertAsync(Guid userId, string? deviceInfo = null)
		{
			try
			{
				return await Database.QueryAsync(async connection =>
					await connection.QuerySingleAsync<Session>(@"
                        INSERT INTO sessions (user_id, device_info)
                        VALUES (@userId, @deviceInfo)
                        RETURNING *;",
						new { userId, deviceInfo }));
			}
			catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.ForeignKeyViolation)
			{ throw new DatabaseRepositoryException("Не удалось создать сессию: такого пользователя не существует.", e); }
		}

		public static async Task<Session?> SelectAsync(Guid refreshToken) =>
			await Database.QueryAsync(async connection =>
				await connection.QuerySingleOrDefaultAsync<Session>(@"
                    SELECT * FROM sessions WHERE refresh_token = @refreshToken;",
					new { refreshToken }));

		public static async Task<IEnumerable<Session>> SelectByUserAsync(Guid userId) =>
			await Database.QueryAsync(async connection =>
				await connection.QueryAsync<Session>(@"
                    SELECT * FROM sessions
                    WHERE user_id = @userId;",
					new { userId }));

		public static async Task<Session> UpdateAsync(Guid refreshToken)
		{
			Session? session = await Database.QueryAsync(async connection =>
				await connection.QuerySingleOrDefaultAsync<Session>(@"
				UPDATE sessions
				SET refresh_token = gen_random_uuid()
				WHERE refresh_token = @refreshToken
				RETURNING *;",
				new { refreshToken }));

			return session ?? throw new DatabaseRepositoryException("Не удалось обновить данные сессии: такой сессии не существует.");
		}

		public static async Task<bool> DeleteAsync(Guid refreshToken) =>
			await Database.QueryAsync(async connection =>
				await connection.ExecuteAsync("DELETE FROM sessions WHERE refresh_token = @refreshToken;",
				new { refreshToken })) > 0;

		public static async Task<int> DeleteByUser(Guid userId) =>
			await Database.QueryAsync(async connection =>
				await connection.ExecuteAsync("DELETE FROM sessions WHERE user_id = @userId;",
				new { userId }));

		public static async Task<int> CleanAsync(TimeSpan expiration) =>
			await Database.QueryAsync(async connection =>
				await connection.ExecuteAsync(
					"DELETE FROM sessions WHERE date <= @expiration;",
					new { expiration = DateTime.UtcNow - expiration }));
	}
}
