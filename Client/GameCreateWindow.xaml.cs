namespace Client;

using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;

using Microsoft.Win32;

using Schema;

public partial class GameCreateWindow : Window
{
	private readonly GameResponseDto? _game;
	private CategoryResponseDto[] _categories = [];
	private byte[]? _icon;
	private bool _iconChanged;

	public GameCreateWindow(GameResponseDto? game = null)
	{
		InitializeComponent();
		_game = game;

		if (game is not null)
		{
			Title = "Редактирование игры";
			HeaderText.Text = "Редактирование игры";
			SaveButton.Content = "Сохранить";
			NameBox.Text = game.Name;
			DescriptionBox.Text = game.Description ?? string.Empty;
			_icon = game.Icon;
			IconLabel.Text = game.Icon is null ? "Иконка не выбрана" : "Текущая иконка";
		}

		Loaded += async (_, _) => await LoadCategoriesAsync();
	}

	private async Task LoadCategoriesAsync()
	{
		(CategoryResponseDto[]? _categories, string? error) = await API.GetAsync<CategoryResponseDto[]>("categories");

		if (_categories is not null)
		{
			CategoriesList.ItemsSource = _categories;

			if (_game is not null)
				foreach (CategoryResponseDto category in _categories.Where(category => _game.Categories.Contains(category.Name)))
					CategoriesList.SelectedItems.Add(category);
		}
		else if (error is not null)
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
	}

	private void ChooseIcon_Click(object sender, RoutedEventArgs e)
	{
		OpenFileDialog dialog = new() { Title = "Выберите иконку игры", Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp" };

		if (dialog.ShowDialog(this) != true)
			return;

		_icon = Image.Compress(File.ReadAllBytes(dialog.FileName), 256, 256, 85);

		if (_icon is null)
		{
			MessageBox.Show("Не удалось обработать изображение.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
			return;
		}

		_iconChanged = true;
		IconLabel.Text = Path.GetFileName(dialog.FileName);
	}

	private async void Save_Click(object sender, RoutedEventArgs e)
	{
		string name = NameBox.Text.Trim();

		if (name.Length == 0)
		{ MessageBox.Show("Введите название игры."); return; }

		SaveButton.IsEnabled = false;

		try
		{
			Guid[] categories = CategoriesList.SelectedItems.Cast<CategoryResponseDto>().Select(category => category.CategoryId)
				.ToArray();

			string? error;

			if (_game is null)
				error = await API.PostAsync("games",
					new CreateGameRequestDto(name, _icon, string.IsNullOrWhiteSpace(DescriptionBox.Text) ? null : DescriptionBox.Text.Trim(), categories));
			else
				error = await API.PutAsync($"games/{_game.GameId}",
					new EditGameRequestDto(name, _iconChanged ? _icon : null,
						string.IsNullOrWhiteSpace(DescriptionBox.Text) ? null : DescriptionBox.Text.Trim(), categories));

			if (error is not null)
			{
				MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
				return;
			}

			DialogResult = true;
			Close();
		}
		finally { SaveButton.IsEnabled = true; }
	}

	private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}
