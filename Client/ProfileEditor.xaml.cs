namespace Client
{
	using System.IO;
	using System.Net.Http;
	using System.Net.Http.Json;
	using System.Windows;
	using System.Windows.Media.Imaging;

	using Microsoft.Win32;

	using Schema;

	/// <summary>
	/// Логика взаимодействия для ProfileEditor.xaml
	/// </summary>
	public partial class ProfileEditor : Window
	{
		private readonly Guid? _userId;
		private byte[]? _avatar;

		public ProfileEditor(Guid? userId = null)
		{
			InitializeComponent();

			_userId = userId;

			Loaded += async (s, e) => await LoadProfile(userId);
		}

		private async Task LoadProfile(Guid? userId)
		{
			UserResponseDto? profile;
			string? error;

			if (userId is null)
			{ profile = App.CurrentUser; error = null; }
			else
				(profile, error) = await API.GetAsync<UserResponseDto>($"users/{userId}");

			if (profile is null)
				profile = new UserResponseDto(Guid.Empty, "<Error>", null, "<Error>", DateTime.UtcNow, false);

			if (error is not null)
				MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);

			NicknameTextBox.Text = profile.Nickname;
			_avatar = profile.Avatar;
			AvatarImage.Source = Image.LoadImage(_avatar);
		}

		private void ChooseAvatarButton_Click(object sender, RoutedEventArgs e)
		{
			OpenFileDialog dialog = new()
			{
				Title = "Выберите аватар",
				Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp|Все файлы|*.*"
			};

			if (dialog.ShowDialog(this) != true)
				return;

			try
			{
				byte[] data = Image.Compress(File.ReadAllBytes(dialog.FileName), 64, 64) ??
					throw new NotSupportedException("Не удалось сжать файл.");

				_avatar = data;
				AvatarImage.Source = Image.LoadImage(_avatar);
			}
			catch (Exception ex) when (ex is IOException or NotSupportedException)
			{
				MessageBox.Show($"Не удалось прочитать файл: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
			}
		}

		private async void SaveButton_Click(object sender, RoutedEventArgs e)
		{
			if (!SaveButton.IsEnabled)
				return;

			SaveButton.IsEnabled = false;

			try
			{
				EditUserRequestDto request = new(
					NicknameTextBox.Text.IsWhiteSpace() ? null : NicknameTextBox.Text,
					_avatar);

				(UserResponseDto? updated, string? error) = await API.PutAsync<EditUserRequestDto, UserResponseDto>(_userId is null ? "users/me" : $"users/{_userId}", request);

				if (error is not null)
				{
					MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
					return;
				}

				if (_userId is null && updated is not null)
					App.CurrentUser = updated;

				new ProfileViewer(_userId).Show();
				Close();
			}
			finally
			{
				SaveButton.IsEnabled = true;
			}
		}

		private void Hyperlink_BackToViewer(object sender, RoutedEventArgs e)
		{
			new ProfileViewer(_userId).Show();
			Close();
		}
	}
}
