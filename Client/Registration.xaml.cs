namespace Client
{
	using System;
	using System.Net.Http;
	using System.Net.Http.Json;
	using System.Windows;
	using System.Windows.Input;

	using Schema;

	/// <summary>
	/// Логика взаимодействия для Registration.xaml
	/// </summary>
	public partial class Registration : Window
	{
		public Registration()
		{
			InitializeComponent();

			LoginTextBox.KeyDown += async (s, e) => { if (e.Key == Key.Enter) await TryRegister(); };
			PasswordTextBox.KeyDown += async (s, e) => { if (e.Key == Key.Enter) await TryRegister(); };
			ConfirmPasswordTextBox.KeyDown += async (s, e) => { if (e.Key == Key.Enter) await TryRegister(); };
			NicknameTextBox.KeyDown += async (s, e) => { if (e.Key == Key.Enter) await TryRegister(); };
		}

		private async void RegisterButton_Click(object sender, RoutedEventArgs e) =>
			await TryRegister();

		private async Task TryRegister()
		{
			if (!RegisterButton.IsEnabled)
				return;

			RegisterButton.IsEnabled = false;

			string password = PasswordTextBox.Password;
			string password2 = ConfirmPasswordTextBox.Password;

			RegisterRequestDto request = new(
				LoginTextBox.Text.Trim(),
				password,
				NicknameTextBox.Text.IsWhiteSpace() ? null
					: NicknameTextBox.Text
			);

			LoginTextBox.Clear();
			PasswordTextBox.Clear();
			ConfirmPasswordTextBox.Clear();
			NicknameTextBox.Clear();

			try
			{
				if (request.Login.IsWhiteSpace() || request.Password.IsWhiteSpace())
				{
					MessageBox.Show("Не все поля заполнены.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Hand);
					return;
				}

				if (password != password2)
				{
					MessageBox.Show("Пароли не совпадают.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Hand);
					return;
				}

				string? error = await API.PostAsync("auth/register", request);

				if (error is null)
				{
					new Authorization().Show();
					Close();
				}
				else
					MessageBox.Show(error, "Не удалось зарегистрироваться.", MessageBoxButton.OK, MessageBoxImage.Hand);
			}
			finally
			{
				RegisterButton.IsEnabled = true;
			}
		}

		private void Hyperlink_BackToLogin(object sender, RoutedEventArgs e)
		{
			new Authorization().Show();
			Close();
		}
	}
}
