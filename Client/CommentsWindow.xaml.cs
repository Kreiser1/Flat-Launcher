namespace Client;

using System.Collections.ObjectModel;
using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;

using Schema;

public partial class CommentsWindow : Window
{
	private const int PageSize = 30;
	private readonly GameResponseDto _game;
	private readonly bool _staff = App.CurrentUser?.Role is Roles.Administrator or Roles.Moderator;
	private readonly ObservableCollection<CommentResponseDto> _comments = [];
	private int _offset;
	private bool _loading;
	private bool _hasMore = true;

	public CommentsWindow(GameResponseDto game)
	{
		InitializeComponent();

		_game = game;
		TitleText.Text = "Комментарии — " + game.Name;
		CommentsList.ItemsSource = _comments;
		DeleteButton.Visibility = _staff ? Visibility.Visible : Visibility.Collapsed;
		CommentTextBox.IsEnabled = App.CurrentUser is not null;

		Loaded += async (_, _) => await LoadAsync(reset: true);
	}

	private async Task LoadAsync(bool reset = false)
	{
		if (_loading)
			return;

		if (reset)
		{
			_offset = 0;
			_hasMore = true;
			_comments.Clear();
		}

		if (!_hasMore)
			return;

		_loading = true;
		LoadMoreButton.IsEnabled = false;
		LoadMoreButton.Content = "Загрузка…";

		try
		{
			(CommentResponseDto[]? page, string? error) = await API.GetAsync<CommentResponseDto[]>($"games/{_game.GameId}/comments?offset={_offset}&count={PageSize}");
			
			if (error is not null)
			{
				MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
				return;
			}

			page ??= [];

			foreach (CommentResponseDto comment in page)
				_comments.Add(comment);

			_offset += page.Length;
			_hasMore = page.Length > 0;
		}
		finally
		{
			_loading = false;
			LoadMoreButton.Content = _hasMore ? "Загрузить ещё" : "Больше комментариев нет";
			LoadMoreButton.IsEnabled = _hasMore;
		}
	}

	private async void LoadMore_Click(object sender, RoutedEventArgs e) => await LoadAsync();
	private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadAsync(reset: true);

	private async void Send_Click(object sender, RoutedEventArgs e)
	{
		if (App.CurrentUser is null)
		{ MessageBox.Show("Чтобы оставлять комментарии, войдите в аккаунт."); return; }

		string text = CommentTextBox.Text.Trim();

		if (string.IsNullOrWhiteSpace(text))
			return;

		string? error = await API.PostAsync($"games/{_game.GameId}/comments", new AddCommentRequestDto(text));

		if (error is not null)
		{
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
			return;
		}

		CommentTextBox.Clear();
		await LoadAsync(reset: true);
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

		await LoadAsync(reset: true);
	}
}
