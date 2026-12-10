namespace Client
{
	using System.Net.Http;
	using System.Net.Http.Json;
	using System.Windows;

	using Schema;

	/// <summary>
	/// Логика взаимодействия для ProfileViewer.xaml
	/// </summary>
	public partial class ProfileViewer : Window
	{
		private readonly Guid? _userId;

		public ProfileViewer(Guid? userId = null)
		{
			InitializeComponent();

			_userId = userId;

			Loaded += async (s, e) => await LoadProfile(userId);
		}

		private async Task LoadProfile(Guid? userId = null)
		{
			UserResponseDto? profile;
            string? error;

            if (userId is null) { profile = App.CurrentUser; error = null; }
            else (profile, error) = await API.GetAsync<UserResponseDto>($"users/{userId}");

			if (profile is null)
				profile = new UserResponseDto(Guid.Empty, "<Error>", null, "<Error>", DateTime.UtcNow, false);

			if (error is not null)
				MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);

			NicknameTextBlock.Text = profile.Nickname;
			RoleTextBlock.Text = profile.Role;
			DateTextBlock.Text = profile.Date.ToLocalTime().ToString("g");
			BannedTextBlock.Visibility = profile.Banned ? Visibility.Visible : Visibility.Collapsed;
			AvatarImage.Source = Image.LoadImage(profile.Avatar);

			EditButton.Visibility = (userId is null || App.CurrentUser?.Role == Roles.Administrator) ? Visibility.Visible : Visibility.Collapsed;
		}

		private void EditButton_Click(object sender, RoutedEventArgs e)
		{
			new ProfileEditor(_userId).Show();
			Close();
		}

		private void ExitButton_Click(object sender, RoutedEventArgs e)
		{
			new Authorization().Show();
			Close();
        }
    }
}
