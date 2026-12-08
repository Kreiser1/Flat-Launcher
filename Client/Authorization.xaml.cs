namespace Client;

using System.Windows;
using System.Windows.Input;

using Schema;

public partial class Authorization : Window
{
	public Authorization()
	{
		InitializeComponent();
		LoginTextBox.KeyDown += async (_, e) => { if (e.Key == Key.Enter) await TryAuthorize(); };
		PasswordTextBox.KeyDown += async (_, e) => { if (e.Key == Key.Enter) await TryAuthorize(); };
		Loaded += async (_, _) => await RestoreSessionAsync();
	}

	private async Task RestoreSessionAsync()
	{
		API.LoadCookies();

		if (!API.Cookies.Any(cookie => cookie.Name is "refresh_token" or "access_token"))
			return;

		(App.CurrentUser, string? error) = await API.GetAsync<UserResponseDto>("users/me");

		if (error is null)
			GotoMain();
	}

	private async Task TryAuthorize()
	{
		if (!LoginButton.IsEnabled)
			return;

		LoginButton.IsEnabled = false;

		try
		{
			LoginRequestDto request = new(LoginTextBox.Text, PasswordTextBox.Password);

			if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrWhiteSpace(request.Password))
			{
				MessageBox.Show("Не все поля заполнены.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
				return;
			}

			string? error = await API.PostAsync("auth/login", request);

			if (error is not null)
			{
				MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
				return;
			}

			(App.CurrentUser, error) = await API.GetAsync<UserResponseDto>("users/me");
			
			if (error is not null)
			{
				MessageBox.Show(error, "Не удалось загрузить профиль", MessageBoxButton.OK, MessageBoxImage.Error);
				return;
			}
			
			GotoMain();
		}
		finally { LoginButton.IsEnabled = true; }
	}

	private void GotoMain()
	{
		new MainWindow().Show();
		Close();
	}

	private async void LoginButton_Click(object sender, RoutedEventArgs e) => await TryAuthorize();
	private void Hyperlink_LoginAsGuest(object sender, RoutedEventArgs e) { App.CurrentUser = null; GotoMain(); }
	private void Hyperlink_Register(object sender, RoutedEventArgs e) { new Registration().Show(); Close(); }
}
