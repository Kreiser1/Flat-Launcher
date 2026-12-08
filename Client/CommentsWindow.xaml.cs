namespace Client;

using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;

using Schema;

public partial class CommentsWindow : Window
{
	private readonly GameResponseDto _game;
	private readonly bool _staff = App.CurrentUser?.Role is Roles.Administrator or Roles.Moderator;

	public CommentsWindow(GameResponseDto game)
	{
		InitializeComponent();

		_game = game;
		TitleText.Text = "Комментарии — " + game.Name;
		DeleteButton.Visibility = _staff ? Visibility.Visible : Visibility.Collapsed;
		CommentTextBox.IsEnabled = App.CurrentUser is not null;

		Loaded += async (_, _) => await LoadAsync();
	}

	private async Task LoadAsync()
	{
		(CommentResponseDto[]? comments, string? error) = await API.GetAsync<CommentResponseDto[]>($"games/{_game.GameId}/comments?offset=0&count=99999");
		CommentsList.ItemsSource = comments ?? [];

		if (error is not null)
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
	}

	private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync();

	private async void Send_Click(object sender, RoutedEventArgs e)
	{
		if (App.CurrentUser is null)
		{ MessageBox.Show("Чтобы оставлять комментарии, войдите в аккаунт."); return; }

		string text = CommentTextBox.Text.Trim();

		string? error = await API.PostAsync($"games/{_game.GameId}/comments", new AddCommentRequestDto(text));

		if (error is not null)
		{
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
			return;
		}

		CommentTextBox.Clear();
		await LoadAsync();
	}

	private async void Delete_Click(object sender, RoutedEventArgs e)
	{
		if (!_staff || CommentsList.SelectedItem is not CommentResponseDto comment)
		{ MessageBox.Show("Сначала выберите комментарий."); return; }

		if (MessageBox.Show("Удалить выбранный комментарий?", string.Empty, MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
			return;

		string? error = await API.DeleteAsync($"comments/{comment.CommentId}");

		if (error is not null)
		{
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
			return;
		}

		await LoadAsync();
	}
}
