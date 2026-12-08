namespace Core
{
	using Database;
	using Database.Models;
	using Database.Repositories;

	using Categories_ = Database.Repositories.Categories;

	public sealed class GameProfile
	{
		public Guid GameId { get; set; } = Guid.NewGuid();
		public required UserProfile Author { get; set; }
		public required string Name { get; set; }
		public byte[]? Icon { get; set; }
		public DateTime Date { get; set; } = DateTime.UtcNow;
		public string? Description { get; set; }
		public bool Approved { get; set; } = false;
		public List<string> Categories = [];
		public required (int Likes, int Dislikes, int Total) Rating;

		internal GameProfile() { }

		private static async Task<GameProfile?> ToViewModel(Game? game)
		{
			if (game is null)
				return null;

			List<string> categories = (await Task.WhenAll((await Games.Categories.SelectByGameAsync(game.Id))
						  .Select(category => Categories_.SelectAsync(category.CategoryId))))
						  .Select(category => category?.Name)
						  .Where(category => category is not null)
						  .ToList()!;

			Game.Rating[] ratings = (await Games.Ratings.SelectByGameAsync(game.Id)).ToArray();
			UserProfile? author = await UserProfile.LoadAsync(game.AuthorId);

			return new()
			{
				GameId = game.Id,
				Author = author ?? new()
				{
					Nickname = "<Error>",
					Role = Roles.User
				},
				Name = game.Name,
				Icon = game.Icon,
				Date = game.Date,
				Description = game.Description,
				Approved = game.Approved,
				Categories = categories,
				Rating = (
					ratings.Count(rating => rating.Value > 0),
					ratings.Count(rating => rating.Value < 0),
					ratings.Sum(rating => rating.Value)
				)
			};
		}

		private static async Task SetCategoriesAsync(Guid gameId, IEnumerable<Guid> categories)
		{
			Game.Category[] current = (await Games.Categories.SelectByGameAsync(gameId)).ToArray();

			HashSet<Guid> target = categories.Distinct().ToHashSet();
			HashSet<Guid> existing = current.Select(category => category.CategoryId).ToHashSet();

			foreach (Game.Category category in current)
				if (!target.Contains(category.CategoryId))
					await Games.Categories.DeleteAsync(category.Id);

			foreach (Guid categoryId in target)
				if (!existing.Contains(categoryId))
					await Games.Categories.InsertAsync(gameId, categoryId);
		}

		public static async Task<GameProfile?> CreateAsync(
	Guid authorId, string name, byte[]? icon = null, string? description = null,
	IEnumerable<Guid>? categories = null)
		{
			try
			{
				GameProfile? profile = await ToViewModel(await Games.InsertAsync(authorId, name, icon, description));

				if (profile is null)
					return null;

				if (categories is not null)
					await SetCategoriesAsync(profile.GameId, categories);

				return await LoadAsync(profile.GameId);
			}
			catch (DatabaseRepositoryException) { return null; }
		}

		public static async Task<GameProfile?> LoadAsync(Guid gameId) =>
			await ToViewModel(await Games.SelectAsync(gameId));

		public static async Task<IEnumerable<GameProfile>> LoadAsync(int offset, int count,
			Guid? authorId = null, string? name = null, bool? approved = null, Guid? categoryId = null)
		{
			count = Math.Min(count, Limits.GamesQueryLimit);

			if (count <= 0)
				return [];

			return await Task.WhenAll((await Games.SelectAsync(offset, count, authorId, name, approved, categoryId))
				.Select(ToViewModel)
				.ToArray());
		}

		public static async Task<GameProfile?> EditAsync(Guid gameId, string? name = null, byte[]? icon = null,
			string? description = null, bool? approved = null, IEnumerable<Guid>? categories = null)
		{
			try
			{
				GameProfile? profile = await ToViewModel(await Games.UpdateAsync(gameId, name, icon, description, approved));

				if (profile is null)
					return null;

				if (categories is not null)
					await SetCategoriesAsync(gameId, categories);

				return await LoadAsync(gameId);
			}
			catch (DatabaseRepositoryException) { return null; }
		}

		public static async Task<bool> DeleteAsync(Guid gameId)
			=> await Games.DeleteAsync(gameId);

		public class Comment
		{
			public Guid CommentId { get; set; } = Guid.NewGuid();
			public required UserProfile Author { get; set; }
			public DateTime Date { get; set; } = DateTime.UtcNow;
			public required string Text { get; set; }

			internal Comment() { }

			internal static async Task<Comment?> ToViewModel(Game.Comment? comment)
			{
				if (comment is null)
					return null;

				UserProfile? author = await UserProfile.LoadAsync(comment.UserId);

				return new Comment
				{
					CommentId = comment.Id,
					Author = author ?? new UserProfile
					{
						Nickname = "<Error>",
						Role = Roles.User
					},
					Text = comment.Text,
					Date = comment.Date
				};
			}
		}

		public static async Task<Comment?> AddCommentAsync(Guid gameId, Guid userId, string text)
		{
			try
			{
				return await Comment.ToViewModel(await Games.Comments.InsertAsync(gameId, userId, text));
			}
			catch (DatabaseRepositoryException) { return null; }
		}

		public static async Task<Comment?> LoadCommentAsync(Guid commentId) =>
			await Comment.ToViewModel(await Games.Comments.SelectAsync(commentId));
		
		public static async Task<IEnumerable<Comment>> LoadCommentsAsync(Guid gameId, int offset, int count)
		{
			count = Math.Min(count, Limits.CommentQueryLimit);

			if (count <= 0)
				return [];

			Game.Comment[] comments = (await Games.Comments.SelectAsync(gameId, offset, count)).ToArray();

			if (comments.Length <= 0)
				return [];

			Dictionary<Guid, UserProfile> profiles = [];

			List<Comment> comments_ = [];

			foreach (Game.Comment comment in comments)
			{
				UserProfile? profile = profiles.GetValueOrDefault(comment.UserId);

				if (profile is null)
				{
					profile = await UserProfile.LoadAsync(comment.UserId);

					if (profile is not null)
						profiles[profile.UserId] = profile;
				}

				comments_.Add(new Comment()
				{
					CommentId = comment.Id,
					Author = profile ?? new()
					{
						Nickname = "<Error>",
						Role = Roles.User
					},
					Text = comment.Text,
					Date = comment.Date
				});
			}

			return comments_;
		}

		public static async Task<Comment?> EditCommentAsync(Guid commentId, string text)
		{
			try
			{
				return await Comment.ToViewModel(await Games.Comments.UpdateAsync(commentId, text));
			}
			catch (DatabaseRepositoryException) { return null; }
		}

		public static async Task<bool> DeleteCommentAsync(Guid commentId) =>
			await Games.Comments.DeleteAsync(commentId);

		public static async Task<Guid?> AddImageAsync(Guid gameId, byte[] data)
		{
			try
			{
				return (await Games.Images.InsertAsync(gameId, data)).Id;
			}
			catch (DatabaseRepositoryException) { return null; }
		}

		public static async Task<IEnumerable<(Guid ImageId, byte[] Data)>> LoadImagesAsync(Guid gameId) =>
			(await Games.Images.SelectAsync(gameId)).Select(image => (image.Id, image.Data))
			.ToArray();

		public static async Task DeleteImageAsync(Guid imageId) =>
			await Games.Images.DeleteAsync(imageId);

		public static async Task<bool> RateAsync(Guid gameId, Guid userId, int? value)
		{
			if (value is null)
				return await Games.Ratings.DeleteAsync(gameId, userId);

			try
			{
				await Games.Ratings.InsertAsync(gameId, userId, (int)value);
			}
			catch (DatabaseRepositoryException)
			{
				try
				{
					await Games.Ratings.UpdateAsync(gameId, userId, (int)value);
				}
				catch (DatabaseRepositoryException) { return false; }
			}

			return true;
		}
	}
}
