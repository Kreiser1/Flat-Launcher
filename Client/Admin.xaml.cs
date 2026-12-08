namespace Client;

using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

using Schema;

public partial class Admin : Window
{
	private UserResponseDto? _selected;

	public Admin()
	{
		InitializeComponent();

		if (App.CurrentUser?.Role != Roles.Administrator)
		{ Close(); return; }

		Loaded += async (_, _) => await SearchAsync();
	}

	private async void Search_Click(object sender, RoutedEventArgs e) => await SearchAsync();
	private async void SearchBox_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) await SearchAsync(); }

	private async Task SearchAsync()
	{
		if (App.CurrentUser?.Role != Roles.Administrator)
		{ Close(); return; }
		string query = Uri.EscapeDataString(SearchBox.Text.Trim());

		UserResponseDto[]? users;
		string? error;

		if (query.Length == 0)
			(users, error) = await API.GetAsync<UserResponseDto[]>("users?offset=0&count=30");
		else
			(users, error) = await API.GetAsync<UserResponseDto[]>($"users?offset=0&count=30&nickname={query}");

		if (error is not null)
		{
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
			return;
		}

		UsersList.ItemsSource = users;

		if (UsersList.Items.Count == 0)
			ClearDetails();
	}

	private void UsersList_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (UsersList.SelectedItem is not UserResponseDto user)
		{ ClearDetails(); return; }

		_selected = user;
		AvatarImage.Source = Image.LoadImage(user.Avatar);
		NicknameText.Text = user.Nickname;
		IdText.Text = user.UserId.ToString();
		AccountStatusText.Text = user.Banned ? "Аккаунт заблокирован" : "Аккаунт активен";
		RoleBox.SelectedItem = RoleBox.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (string)i.Content == user.Role);
		bool self = user.UserId == App.CurrentUser?.UserId;
		SetRoleButton.IsEnabled = !self;
		DeleteButton.IsEnabled = !self;
		BanButton.IsEnabled = !self;
		BanButton.Content = user.Banned ? "Снять блокировку" : "Заблокировать";
	}

	private void ClearDetails() { _selected = null; NicknameText.Text = IdText.Text = AccountStatusText.Text = string.Empty; AvatarImage.Source = null; }

	private async void SetRole_Click(object sender, RoutedEventArgs e)
	{
		if (_selected is null || _selected.UserId == App.CurrentUser?.UserId || RoleBox.SelectedItem is not ComboBoxItem item)
			return;

		string role = item.Content.ToString()!;

		if (role == _selected.Role)
			return;

		if (MessageBox.Show($"Назначить пользователю роль \"{role}\"?", string.Empty, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
			return;

		string? error = await API.PutAsync($"users/{_selected.UserId}/role", new SetUserRoleRequestDto(role));

		if (error is not null)
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
	}

	private async void Ban_Click(object sender, RoutedEventArgs e)
	{
		if (_selected is null || _selected.UserId == App.CurrentUser?.UserId)
			return;

		bool unban = _selected.Banned;

		if (MessageBox.Show(unban ? "Снять блокировку пользователя?" : "Заблокировать пользователя?", string.Empty, MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
			return;

		string? error = await (unban ? API.DeleteAsync($"users/{_selected.UserId}/ban") : API.PutAsync<object>($"users/{_selected.UserId}/ban", null!));

		if (error is not null)
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
	}

	private async void Delete_Click(object sender, RoutedEventArgs e)
	{
		if (_selected is null || _selected.UserId == App.CurrentUser?.UserId)
			return;

		if (MessageBox.Show($"Удалить пользователя \"{_selected.Nickname}\"?", string.Empty, MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
			return;

		string? error = await API.DeleteAsync($"users/{_selected.UserId}");

		if (error is not null)
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
	}
}
