namespace Client
{
	using System.Net.Http;
	using System.Net.Http.Json;
	using System.Windows;
	using System.Windows.Input;

	using Schema;

	/// <summary>
	/// Логика взаимодействия для CredentialsEditor.xaml
	/// </summary>
	public partial class CredentialsEditor : Window
	{
		public CredentialsEditor()
		{
			InitializeComponent();

			PasswordTextBox.KeyDown += async (s, e) => { if (e.Key == Key.Enter) await TryChangeCredentials(); };
			NewPasswordTextBox.KeyDown += async (s, e) => { if (e.Key == Key.Enter) await TryChangeCredentials(); };
		}

		private async void SaveButton_Click(object sender, RoutedEventArgs e)
		{
			await TryChangeCredentials();
		}

		private async Task TryChangeCredentials()
		{
			if (!SaveButton.IsEnabled)
				return;

			SaveButton.IsEnabled = false;

			try
			{
				string password = PasswordTextBox.Password;
				string newPassword = NewPasswordTextBox.Password;

				PasswordTextBox.Clear();
				NewPasswordTextBox.Clear();

				if (password.IsWhiteSpace() || newPassword.IsWhiteSpace())
				{
					MessageBox.Show("Не все поля заполнены.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Hand);
					return;
				}

				UpdateCredentialsRequestDto request = new(password, newPassword);

				string? error = await API.PutAsync("auth/register", request);

				if (error is null)
				{
					MessageBox.Show("Пароль изменён. Авторизируйтесь заново.", string.Empty, MessageBoxButton.OK, MessageBoxImage.Information);

					new Authorization().Show();
					Close();
				}
				else
					MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Hand);
			}
			finally
			{
				SaveButton.IsEnabled = true;
			}
		}

		private void Hyperlink_BackToViewer(object sender, RoutedEventArgs e)
		{
			new ProfileViewer().Show();
			Close();
		}
	}
}
