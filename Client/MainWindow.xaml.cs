namespace Client;

using System.Net.Http;
using System.Windows;
using System.Windows.Controls;

using Schema;

public partial class MainWindow : Window
{
	private GameResponseDto? _selectedGame;
	private CategoryResponseDto[] _categories = [];
	private bool _loadingFilters;
	private bool _loadingGames;
	private bool _reloadRequested;
	private int _offset;
	private const int PageSize = 30;
	private readonly List<GameResponseDto> _loadedGames = [];
	private Guid? _authorFilter;
	private bool _moderator => App.CurrentUser?.Role is Roles.Administrator or Roles.Moderator;
	private bool _admin => App.CurrentUser?.Role == Roles.Administrator;

	public MainWindow()
	{
		InitializeComponent();
		Loaded += async (_, _) =>
		{
			await InitializeAsync();
			Engine.Pull();
			Protocol.Register();
		};
	}

	private async Task InitializeAsync()
	{
		UserResponseDto? profile = App.CurrentUser;

		if (profile is not null)
		{
			UserNicknameButton.Content = profile.Nickname;
			UserAvatarImage.Source = Image.LoadImage(profile.Avatar);
			ExitButton.Visibility = Visibility.Visible;
			AdminButton.Visibility = _admin ? Visibility.Visible : Visibility.Collapsed;
			CategoriesButton.Visibility = _admin ? Visibility.Visible : Visibility.Collapsed;
		}

		ApprovedCheckBox.Visibility = _moderator ? Visibility.Visible : Visibility.Collapsed;
		CreateGameButton.IsEnabled = MyGamesButton.IsEnabled = profile is not null;
		LikeButton.IsEnabled = DislikeButton.IsEnabled = profile is not null;

		await LoadCategoriesAsync();
		await LoadGamesAsync();
	}

	private async Task LoadCategoriesAsync()
	{
		(CategoryResponseDto[]? categories, string? error) = await API.GetAsync<CategoryResponseDto[]>("categories");

		if (error is not null)
		{
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
			return;
		}

		_categories = categories ?? [];
		_loadingFilters = true;
		CategoryComboBox.ItemsSource = new[] { new CategoryResponseDto(Guid.Empty, "Все категории") }.Concat(_categories).ToArray();
		CategoryComboBox.SelectedIndex = 0;
		_loadingFilters = false;
	}

	private async Task LoadGamesAsync(bool reset = true)
	{
		if (_loadingGames)
		{
			if (reset)
				_reloadRequested = true;
			return;
		}

		if (reset)
		{
			_offset = 0;
			_loadedGames.Clear();
			GamesListBox.ItemsSource = Array.Empty<GameResponseDto>();
			LoadMoreButton.Visibility = Visibility.Visible;
			LoadMoreButton.IsEnabled = true;
			PaginationStatusText.Text = string.Empty;
		}

		_loadingGames = true;
		LoadMoreButton.IsEnabled = false;
		try
		{
			string query = $"games?offset={_offset}&count={PageSize}";

			if (_authorFilter is Guid authorId)
				query += "&authorId=" + authorId;

			if (!string.IsNullOrWhiteSpace(SearchTextBox.Text))
				query += "&name=" + Uri.EscapeDataString(SearchTextBox.Text.Trim());

			if (CategoryComboBox.SelectedItem is CategoryResponseDto category && category.CategoryId != Guid.Empty)
				query += "&categoryId=" + category.CategoryId;

			if (_moderator && ApprovedCheckBox.IsChecked.HasValue)
				query += "&approved=" + ApprovedCheckBox.IsChecked.Value.ToString().ToLowerInvariant();

			(GameResponseDto[]? games, string? error) = await API.GetAsync<GameResponseDto[]>(query);
			if (error is not null)
			{
				MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
				return;
			}

			if (games is null || games.Length == 0)
			{
				LoadMoreButton.Visibility = Visibility.Collapsed;
				PaginationStatusText.Text = _loadedGames.Count == 0 ? "Игры не найдены" : "Все игры загружены";
				if (_loadedGames.Count == 0)
					ClearSelection();
				return;
			}

			_loadedGames.AddRange(games);
			_offset += games.Length;
			GamesListBox.ItemsSource = _loadedGames.ToArray();
			LoadMoreButton.Visibility = Visibility.Visible;
			LoadMoreButton.IsEnabled = games.Length == PageSize;
			PaginationStatusText.Text = $"Загружено: {_loadedGames.Count}";

			if (_selectedGame is not null)
			{
				GameResponseDto? refreshed = _loadedGames.FirstOrDefault(game => game.GameId == _selectedGame.GameId);
				if (refreshed is null)
					ClearSelection();
				else
					SelectGame(refreshed);
			}
		}
		finally
		{
			_loadingGames = false;
			if (_reloadRequested)
			{
				_reloadRequested = false;
				_ = LoadGamesAsync();
			}
			else if (LoadMoreButton.Visibility == Visibility.Visible && _loadedGames.Count > 0)
				LoadMoreButton.IsEnabled = true;
		}
	}

	private async void LoadMore_Click(object sender, RoutedEventArgs e) => await LoadGamesAsync(reset: false);

	private void ClearSelection()
	{
		_selectedGame = null;
		GameDetailsPanel.Visibility = Visibility.Collapsed;
		GameApprovalButton.Visibility = Visibility.Collapsed;
		EditGameButton.Visibility = Visibility.Collapsed;
	}

	private void SelectGame(GameResponseDto game)
	{
		_selectedGame = game;
		GameDetailsPanel.DataContext = game;
		GameDetailsPanel.Visibility = Visibility.Visible;
		GameDescriptionTextBlock.Text = string.IsNullOrWhiteSpace(game.Description) ? "Описание отсутствует." : game.Description;
		RatingTextBlock.Text = $"Рейтинг: {game.Rating.Total}";
		RatingRatioTextBlock.Text = $"👍 {game.Rating.Likes} / 👎 {game.Rating.Dislikes}";
		GameApprovalTextBlock.Text = game.Approved ? "Игра одобрена" : "Игра ожидает одобрения";
		GameApprovalTextBlock.Visibility = _moderator ? Visibility.Visible : Visibility.Collapsed;
		GameApprovalButton.Visibility = _moderator ? Visibility.Visible : Visibility.Collapsed;
		GameApprovalButton.Content = game.Approved ? "Снять одобрение" : "Одобрить игру";
		EditGameButton.Visibility = App.CurrentUser is not null &&
			(App.CurrentUser.UserId == game.Author.UserId || _admin) ? Visibility.Visible : Visibility.Collapsed;
	}

	private void GamesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (GamesListBox.SelectedItem is GameResponseDto game)
			SelectGame(game);
	}

	private async void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (IsLoaded)
			await LoadGamesAsync();
	}
	private async void CategoryComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (!_loadingFilters && IsLoaded)
			await LoadGamesAsync();
	}
	private async void ApprovedCheckBox_Click(object sender, RoutedEventArgs e) => await LoadGamesAsync();

	private void UserProfile_Click(object sender, RoutedEventArgs e)
	{
		if (App.CurrentUser is null)
			return;

		new ProfileViewer().ShowDialog();
		_ = RefreshCurrentUserAsync();
	}
	private async Task RefreshCurrentUserAsync()
	{
		(UserResponseDto? profile, _) = await API.GetAsync<UserResponseDto>("users/me");

		if (profile is null)
			return;

		App.CurrentUser = profile;

		UserNicknameButton.Content = profile.Nickname;
		UserAvatarImage.Source = Image.LoadImage(profile.Avatar);
	}

	private void ExitButton_Click(object sender, RoutedEventArgs e)
	{
		if (App.CurrentUser is null)
			return;

		if (MessageBox.Show("Выйти из аккаунта?", string.Empty, MessageBoxButton.YesNo, MessageBoxImage.Question)
			!= MessageBoxResult.Yes)
			return;

		API.Logout();
		API.SaveCookies();
		App.CurrentUser = null;
		new Authorization().Show();
		Close();
	}

	private void AdminButton_Click(object sender, RoutedEventArgs e)
	{
		if (_admin)
			new Admin().ShowDialog();
	}

	private async void CreateGameButton_Click(object sender, RoutedEventArgs e)
	{
		if (App.CurrentUser is null)
			return;

		GameCreateWindow dialog = new() { Owner = this };

		if (dialog.ShowDialog() == true)
			await LoadGamesAsync();
	}

	private async void EditGameButton_Click(object sender, RoutedEventArgs e)
	{
		if (_selectedGame is null || App.CurrentUser is null)
			return;

		GameCreateWindow dialog = new(_selectedGame) { Owner = this };

		if (dialog.ShowDialog() == true)
			await LoadGamesAsync();
	}

	private async void MyGames_Click(object sender, RoutedEventArgs e)
	{
		if (App.CurrentUser is null)
			return;

		_authorFilter = _authorFilter is null ? App.CurrentUser.UserId : null;
		MyGamesButton.Content = _authorFilter is null ? "Мои игры" : "Весь каталог";

		await LoadGamesAsync();
	}

	private void Categories_Click(object sender, RoutedEventArgs e)
	{
		if (_admin)
			new CategoriesWindow { Owner = this }.ShowDialog();

		_ = LoadCategoriesAsync();
	}

	private void VersionsButton_Click(object sender, RoutedEventArgs e)
	{
		if (_selectedGame is not null)
			new VersionsWindow(_selectedGame).ShowDialog();
	}

	private void CommentsButton_Click(object sender, RoutedEventArgs e)
	{
		if (_selectedGame is not null)
			new CommentsWindow(_selectedGame).ShowDialog();
	}

	private async void GameApprovalButton_Click(object sender, RoutedEventArgs e)
	{
		if (_selectedGame is null || !_moderator)
			return;

		bool next = !_selectedGame.Approved;

		if (MessageBox.Show(next ? "Одобрить игру?" : "Снять одобрение игры?", "Подтверждение",
			MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
			return;

		string? error = await API.PutAsync($"games/{_selectedGame.GameId}/approval", new SetGameApprovalRequestDto(next));

		if (error is not null)
		{
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
			return;
		}

		await LoadGamesAsync();
	}

	private async void LikeButton_Click(object sender, RoutedEventArgs e) => await RateAsync(1);
	private async void DislikeButton_Click(object sender, RoutedEventArgs e) => await RateAsync(-1);

	private async Task RateAsync(int value)
	{
		if (_selectedGame is null || App.CurrentUser is null)
			return;

		string? error = await API.PutAsync<object>($"games/{_selectedGame.GameId}/rate?value={value}", null!);

		if (error is not null)
		{
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
			return;
		}

		(GameResponseDto? game, _) = await API.GetAsync<GameResponseDto>($"games/{_selectedGame.GameId}");

		if (game is not null)
			SelectGame(game);
	}
}