namespace Core
{
	using System;
	using System.Collections.Generic;
	using System.Text;

	using Database;
	using Database.Models;
	using Database.Repositories;

	public sealed class UserProfile
	{
		public Guid UserId { get; set; } = Guid.NewGuid();
		public required string Nickname { get; set; }
		public byte[]? Avatar { get; set; }
		public required string Role { get; set; }
		public DateTime Date { get; set; } = DateTime.UtcNow;
		public bool Banned { get; set; } = false;

		internal UserProfile() { }

		private static UserProfile? ToViewModel(User? user) => user is null ? null : new()
		{
			UserId = user.Id,
			Nickname = user.Nickname ?? user.Login,
			Avatar = user.Avatar,
			Role = user.Role,
			Date = user.Date,
			Banned = user.Banned
		};

		public static async Task<UserProfile?> LoadAsync(Guid userId) =>
			ToViewModel(await Users.SelectAsync(userId));

		public static async Task<IEnumerable<UserProfile>> LoadAsync(int offset, int count, string? login = null, string? role = null,
			string? nickname = null)
		{
			count = Math.Min(count, Limits.UsersQueryLimit);

			if (count <= 0)
				return [];

			return (await Users.SelectAsync(offset, count, login, role, nickname))
				.Select(user => ToViewModel(user))
				.ToArray();
		}

		public static async Task<UserProfile?> EditAsync(Guid userId, string? nickname, byte[]? avatar)
		{
			try
			{
				return ToViewModel(await Users.UpdateAsync(userId,
					nickname: nickname,
					avatar: avatar));
			}
			catch (DatabaseRepositoryException) { return null; }
		}

		public static async Task<UserProfile?> SetRoleAsync(Guid userId, string role)
		{
			try
			{
				return ToViewModel(await Users.UpdateAsync(userId,
					role: role));
			}
			catch (DatabaseRepositoryException) { return null; }
		}

		public static async Task<UserProfile?> BanAsync(Guid userId)
		{
			try
			{
				await Auth.LogoutAsync(userId);

				return ToViewModel(await Users.UpdateAsync(userId,
					banned: true));
			}
			catch (DatabaseRepositoryException) { return null; }
		}

		public static async Task<UserProfile?> UnbanAsync(Guid userId)
		{
			try
			{
				return ToViewModel(await Users.UpdateAsync(userId,
					banned: false));
			}
			catch (DatabaseRepositoryException) { return null; }
		}

		public static async Task<bool> DeleteAsync(Guid userId)
		{
			await Auth.LogoutAsync(userId);
			return await Users.DeleteAsync(userId);
		}
	}
}
