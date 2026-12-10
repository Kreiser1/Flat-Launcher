namespace Client;

using System.Diagnostics;
using System.IO;
using System.IO.Compression;

using Schema;

internal static class GameInstaller
{
	private const long MaxArchiveBytes = 100L * 1024 * 1024;
	private const long MaxExpandedBytes = 512L * 1024 * 1024;
	private const long MaxEntryBytes = 128L * 1024 * 1024;
	private const int MaxEntries = 10_000;
	private const double MaxCompressionRatio = 200;

	public static string GamesDirectory => Path.Combine(AppContext.BaseDirectory, "Games");

	public static string GetVersionDirectory(string gameName, string versionName) =>
		Path.Combine(GamesDirectory, SafeFolderName(gameName), SafeFolderName(versionName));

	public static async Task InstallAsync(Guid gameId, string gameName, string versionName)
	{
		string destination = GetVersionDirectory(gameName, versionName);
		string installedMarker = Path.Combine(destination, ".flat-installed");

		if (File.Exists(installedMarker))
			return;

		Directory.CreateDirectory(destination);

		string archivePath = Path.Combine(Path.GetTempPath(), $"flat-launcher-{Guid.NewGuid():N}.zip");

		try
		{
			string? error = await API.DownloadAsync(
				$"games/{gameId}/versions/{Uri.EscapeDataString(versionName)}/download",
				archivePath, MaxArchiveBytes);

			if (error is not null)
				throw new InvalidOperationException("Не удалось скачать версию: " + error);

			await Task.Run(() => Extract(archivePath, destination));
			await File.WriteAllTextAsync(installedMarker, versionName);
		}
		finally
		{
			try
			{ if (File.Exists(archivePath)) File.Delete(archivePath); }
			catch (IOException) { }
		}
	}

	public static void Launch(string gameName, string versionName)
	{
		string directory = GetVersionDirectory(gameName, versionName);

		if (!Directory.Exists(directory))
			throw new DirectoryNotFoundException("Версия игры ещё не скачана.");

		string engine = Path.Combine(AppContext.BaseDirectory, Engine.EnginePath, "Flat.exe");

		if (!File.Exists(engine))
			throw new FileNotFoundException("Исполняемый файл Flat-Engine/Flat.exe не найден.", engine);

		Process.Start(new ProcessStartInfo
		{
			FileName = engine,
			WorkingDirectory = directory,
			UseShellExecute = true
		});
	}

	public static void Extract(string archivePath, string destination)
	{
		string root = Path.GetFullPath(destination);
		Directory.CreateDirectory(root);

		if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
			throw new InvalidDataException("Папка версии не может быть ссылкой на другой каталог.");

		string rootPrefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
			+ Path.DirectorySeparatorChar;

		using ZipArchive archive = ZipFile.OpenRead(archivePath);

		if (archive.Entries.Count > MaxEntries)
			throw new InvalidDataException("В архиве слишком много файлов.");

		long totalExpanded = 0;
		List<(ZipArchiveEntry Entry, string Path)> validated = new();
		HashSet<string> seenPaths = new(StringComparer.OrdinalIgnoreCase);

		foreach (ZipArchiveEntry entry in archive.Entries)
		{
			string name = entry.FullName;

			if (string.IsNullOrWhiteSpace(name) || name.Contains('\\') ||
				name.StartsWith('/') || Path.IsPathRooted(name) ||
				(name.Length >= 2 && char.IsLetter(name[0]) && name[1] == ':'))
				throw new InvalidDataException($"Недопустимый путь в архиве: {name}");

			bool isDirectory = name.EndsWith('/');
			string relative = isDirectory ? name.TrimEnd('/') : name;
			string[] segments = relative.Split('/');

			if (segments.Length == 0 || segments.Any(part =>
				part.Length == 0 || part is "." or ".." || part.Contains(':') ||
				part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
				part.EndsWith(' ') || part.EndsWith('.')))
				throw new InvalidDataException($"Недопустимый относительный путь в архиве: {name}");

			string target = Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));

			if (!target.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
				throw new InvalidDataException($"Путь выходит за пределы папки версии: {name}");

			if (!seenPaths.Add(target))
				throw new InvalidDataException($"Повторяющийся путь в архиве: {name}");

			EnsureNoReparsePoints(root, target, isDirectory);

			if (isDirectory)
			{
				if (entry.Length != 0)
					throw new InvalidDataException($"Запись каталога содержит данные: {name}");

				validated.Add((entry, target));
				continue;
			}

			string extension = Path.GetExtension(relative);

			if (!GameVersionAllowedExtensions.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
				throw new InvalidDataException($"Недопустимое расширение файла в архиве: {name}");

			
			int unixType = (entry.ExternalAttributes >> 16) & 0xF000;
			
			if (unixType != 0 && unixType != 0x8000 && unixType != 0x4000)
				throw new InvalidDataException($"Символические ссыли в архиве запрещены: {name}");

			if (entry.Length < 0 || entry.Length > MaxEntryBytes)
				throw new InvalidDataException($"Слишком большой файл в архиве: {name}");

			totalExpanded = checked(totalExpanded + entry.Length);

			if (totalExpanded > MaxExpandedBytes)
				throw new InvalidDataException("Распакованный архив превышает допустимый размер.");

			if (entry.Length > 0 &&
				(entry.CompressedLength == 0 || (double)entry.Length / entry.CompressedLength > MaxCompressionRatio))
				throw new InvalidDataException($"Архив имеет подозрительный коэффициент сжатия: {name}");

			validated.Add((entry, target));
		}

		foreach ((ZipArchiveEntry entry, string target) in validated)
		{
			if (entry.FullName.EndsWith('/'))
			{
				Directory.CreateDirectory(target);
				continue;
			}

			string? parent = Path.GetDirectoryName(target);

			if (parent is not null)
				Directory.CreateDirectory(parent);

			using Stream input = entry.Open();
			using FileStream output = new(target, FileMode.Create, FileAccess.Write, FileShare.None);

			input.CopyTo(output);

			if (output.Length != entry.Length)
				throw new InvalidDataException($"Размер распакованного файла не совпадает с размером в архиве: {entry.FullName}");
		}
	}

	private static void EnsureNoReparsePoints(string root, string target, bool isDirectory)
	{
		string? current = isDirectory ? target : Path.GetDirectoryName(target);

		while (current is not null &&
			current.StartsWith(root, StringComparison.OrdinalIgnoreCase))
		{
			if (Directory.Exists(current) &&
				(File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
				throw new InvalidDataException($"Обнаружена ссылка на каталог в пути распаковки: {current}");

			if (string.Equals(current, root, StringComparison.OrdinalIgnoreCase))
				break;

			current = Path.GetDirectoryName(current);
		}
	}

	public static string SafeFolderName(string name)
	{
		foreach (char ch in Path.GetInvalidFileNameChars())
			name = name.Replace(ch, '_');

		name = name.Trim().TrimEnd('.');
		string stem = name.Split('.')[0];

		if (new[] { "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9" }
			.Contains(stem, StringComparer.OrdinalIgnoreCase))
			name = "_" + name;

		return string.IsNullOrWhiteSpace(name) ? "Game" : name;
	}
}
