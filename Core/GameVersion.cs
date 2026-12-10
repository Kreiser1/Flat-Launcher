namespace Core
{
	using System.IO.Compression;
	using System.Security.Cryptography;

	using Database;
	using Database.Models;
	using Database.Repositories;

	using GameVersion_ = Database.Models.GameVersion;

	public sealed class GameVersion
	{
		public static readonly IReadOnlyList<string> AllowedExtensions =
			[".lua", ".wav", ".png", ".jpg", ".jpeg"];

		public required Guid GameId { get; set; }
		public required string Name { get; set; }
		public bool Approved { get; set; } = false;
		public DateTime Date { get; set; } = DateTime.UtcNow;

		internal GameVersion() { }

		private static GameVersion? ToViewModel(GameVersion_? version) => version is null ? null : new()
		{
			GameId = version.GameId,
			Name = version.Name,
			Approved = version.Approved,
			Date = version.Date
		};

		private static GameVersion? ToViewModel(GameVersion_.Preview? version) => version is null ? null : new()
		{
			GameId = version.GameId,
			Name = version.Name,
			Approved = version.Approved,
			Date = version.Date
		};

		public static async Task<GameVersion?> UploadAsync(Guid gameId, string name, Stream data)
		{
			//if (data.Length > Limits.MaxGameVersionSize)
			//	return null;

			try
			{
				//using ZipArchive zip = new(data, ZipArchiveMode.Read, leaveOpen: true);

				//foreach (ZipArchiveEntry entry in zip.Entries)
				//{
				//	if (string.IsNullOrEmpty(entry.Name))
				//		continue;

				//	if (!AllowedExtensions.Contains(Path.GetExtension(entry.Name.ToLower())))
				//		return null;
				//}

				//data.Seek(0, SeekOrigin.Begin);

				//string hash = Convert.ToHexString(SHA256.HashData(data));
			
				//data.Seek(0, SeekOrigin.Begin);

				return ToViewModel(await GameVersions.InsertAsync(gameId, name, data));
			}
			catch (DatabaseRepositoryException) { return null; }
			catch (InvalidDataException) { return null; }
		}

		public static async Task<IEnumerable<GameVersion>> LoadAsync(Guid gameId, bool? approved = null) =>
			(await GameVersions.Previews.SelectAsync(gameId, approved))
			.Select(preview => ToViewModel(preview))
			.ToArray();

		public static async Task<bool> UpdateAsync(Guid gameId, string name, bool approved)
		{
			try
			{
				await GameVersions.UpdateAsync(gameId, name, approved);
			}
			catch (DatabaseRepositoryException) { return false; }

			return true;
		}

		public static async Task<bool> DeleteAsync(Guid gameId, string name) =>
			await GameVersions.DeleteAsync(gameId, name);

		public static async Task<bool> DownloadAsync(Guid gameId, string name,
			Func<string, Stream, Task> callback) =>
			await GameVersions.DownloadAsync(gameId, name, callback);
	}
}
