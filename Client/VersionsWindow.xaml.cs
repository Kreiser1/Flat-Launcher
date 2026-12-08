namespace Client;

using System.IO;
using System.IO.Compression;
using System.Windows;

using Microsoft.Win32;

using Schema;

public partial class VersionsWindow : Window
{
	private readonly GameResponseDto _game;
	private readonly bool _moderator = App.CurrentUser?.Role is Roles.Administrator or Roles.Moderator;
	private readonly bool _admin = App.CurrentUser?.Role == Roles.Administrator;
	private bool _canUpload => App.CurrentUser is not null &&
		(App.CurrentUser.UserId == _game.Author.UserId || _admin);

	public VersionsWindow(GameResponseDto game)
	{
		InitializeComponent();

		_game = game;
		Tag = App.CurrentUser is null ? "guest" : _admin ? "admin" : _moderator ? "staff" : "user";
		TitleText.Text = game.Name;
		UploadButton.Visibility = _canUpload ? Visibility.Visible : Visibility.Collapsed;

		Loaded += async (_, _) => await LoadAsync();
	}

	private async Task LoadAsync()
	{
		(GameVersionResponseDto[]? versions, string? error) = await API.GetAsync<GameVersionResponseDto[]>($"games/{_game.GameId}/versions" +
			(_moderator || App.CurrentUser?.UserId == _game.Author.UserId ? "?approved=" : "?approved=false"));

		if (error is not null)
		{
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
			return;
		}

		VersionsList.ItemsSource = versions ?? [];
	}

	private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

	private async void Approval_Click(object sender, RoutedEventArgs e)
	{
		if (!_moderator || (sender as FrameworkElement)?.Tag is not GameVersionResponseDto version)
			return;

		bool approved = !version.Approved;

		if (MessageBox.Show(approved ? "Одобрить эту версию?" : "Снять одобрение версии?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
			return;

		string? error = await API.PutAsync(
			$"games/{_game.GameId}/versions/{Uri.EscapeDataString(version.Name)}/approval",
			new UpdateGameVersionRequestDto(approved));

		if (error is not null)
		{
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
			return;
		}

		await LoadAsync();
	}

	private async void Delete_Click(object sender, RoutedEventArgs e)
	{
		if (!_admin || (sender as FrameworkElement)?.Tag is not GameVersionResponseDto version)
			return;

		if (MessageBox.Show($"Удалить версию \"{version.Name}\"?", string.Empty, MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
			return;

		string? error = await API.DeleteAsync($"games/{_game.GameId}/versions/{Uri.EscapeDataString(version.Name)}");

		if (error is not null)
		{
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
			return;
		}

		await LoadAsync();
	}

	private async void Upload_Click(object sender, RoutedEventArgs e)
	{
		if (!_canUpload)
			return;
		OpenFolderDialog folderDialog = new() { Title = "Выберите папку с файлами игры", Multiselect = false };

		if (folderDialog.ShowDialog(this) != true)
			return;

		string sourceFolder = folderDialog.FolderName;

		TextInputWindow nameDialog = new("Название версии", "1.0") { Owner = this };

		if (nameDialog.ShowDialog() != true)
			return;

		string versionName = nameDialog.Value;

		string tempZip = Path.Combine(Path.GetTempPath(), $"flat-launcher-{Guid.NewGuid():N}.zip");

		UploadButton.IsEnabled = false;

		try
		{
			string[] files = Directory.EnumerateFiles(sourceFolder, "*", SearchOption.AllDirectories)
				.Where(file => GameVersionAllowedExtensions.AllowedExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)).ToArray();

			if (files.Length == 0)
			{ MessageBox.Show("В выбранной папке нет файлов с разрешёнными расширениями: " + string.Join(", ", GameVersionAllowedExtensions.AllowedExtensions)); return; }
			
			using (ZipArchive archive = ZipFile.Open(tempZip, ZipArchiveMode.Create))
				foreach (string file in files)
					archive.CreateEntryFromFile(file, Path.GetRelativePath(sourceFolder, file), CompressionLevel.SmallestSize);

			FileInfo info = new (tempZip);

			await using FileStream stream = File.OpenRead(tempZip);
			string? error = await API.UploadAsync($"games/{_game.GameId}/versions?name={Uri.EscapeDataString(versionName)}", stream);

			if (error is not null)
			{
				MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
				return;
			}

			MessageBox.Show("Версия успешно загружена. До одобрения модератором она не будет видна обычным пользователям.", string.Empty, MessageBoxButton.OK, MessageBoxImage.Information);
			await LoadAsync();
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
		{
			MessageBox.Show("Не удалось сжать версию: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
		}
		finally
		{
			UploadButton.IsEnabled = true;

			try
			{ if (File.Exists(tempZip)) File.Delete(tempZip); }
			catch (IOException) { }
		}
	}

	private async void Download_Click(object sender, RoutedEventArgs e)
	{
		if (App.CurrentUser is null)
		{ MessageBox.Show("Для скачивания необходимо войти в аккаунт."); return; }

		if ((sender as FrameworkElement)?.Tag is not GameVersionResponseDto version)
			return;

		string gameFolder = Path.Combine(AppContext.BaseDirectory, SafeFolderName(_game.Name));
		string destination = Path.Combine(gameFolder, SafeFolderName(version.Name));

		if (Directory.Exists(destination) &&
			MessageBox.Show($"Папка игры уже существует. Распаковать поверх?", string.Empty,
				MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
			return;

		string tempZip = Path.Combine(Path.GetTempPath(), $"flat-launcher-{Guid.NewGuid():N}.zip");

		try
		{
			string? error = await API.DownloadAsync(
				$"games/{_game.GameId}/versions/{Uri.EscapeDataString(version.Name)}/download",
				tempZip);

			if (error is not null)
			{
				MessageBox.Show("Не удалось скачать версию: " + error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
				return;
			}

			Directory.CreateDirectory(destination);
			await Task.Run(() => ZipFile.ExtractToDirectory(tempZip, destination, overwriteFiles: true));

			MessageBox.Show($"Версия распакована:\n{destination}", string.Empty, MessageBoxButton.OK, MessageBoxImage.Information);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
		{
			MessageBox.Show("Не удалось распаковать версию: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
		}
		finally
		{
			try
			{ if (File.Exists(tempZip)) File.Delete(tempZip); }
			catch (IOException) { }
		}
	}

	private static string SafeFolderName(string name)
	{
		foreach (char ch in Path.GetInvalidFileNameChars())
			name = name.Replace(ch, '_');

		return string.IsNullOrWhiteSpace(name) ? "Game" : name.Trim();
	}
}