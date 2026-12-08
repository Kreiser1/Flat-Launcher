namespace Client;

using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;

using Schema;

public partial class CategoriesWindow : Window
{
	private CategoryResponseDto? _selected => CategoriesList.SelectedItem as CategoryResponseDto;

	public CategoriesWindow()
	{
		InitializeComponent();

		if (App.CurrentUser?.Role != Roles.Administrator)
		{ Close(); return; }

		Loaded += async (_, _) => await LoadAsync();
	}

	private async Task LoadAsync()
	{
		(CategoryResponseDto[]? categories, string? error) = await API.GetAsync<CategoryResponseDto[]>("categories");
		CategoriesList.ItemsSource = categories ?? [];

		if (error is not null)
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
	}

	private void CategoriesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		NameBox.Text = _selected?.Name ?? string.Empty;
		EditButton.IsEnabled = DeleteButton.IsEnabled = _selected is not null;
	}

	private async void Add_Click(object sender, RoutedEventArgs e)
	{
		string name = NameBox.Text.Trim();

		string? error = await API.PostAsync("categories", new CreateCategoryRequestDto(name));

		if (error is not null)
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);

		NameBox.Clear();
	}

	private async void Edit_Click(object sender, RoutedEventArgs e)
	{
		if (_selected is not { } category || string.IsNullOrWhiteSpace(NameBox.Text))
			return;

		string? error = await API.PutAsync($"categories/{category.CategoryId}", new EditCategoryRequestDto(NameBox.Text.Trim()));

		if (error is not null)
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
	}

	private async void Delete_Click(object sender, RoutedEventArgs e)
	{
		if (_selected is not { } category)
			return;

		if (MessageBox.Show($"Удалить категорию \"{category.Name}\"?", string.Empty,
			MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
			return;

		string? error = await API.DeleteAsync($"categories/{category.CategoryId}");

		if (error is not null)
			MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
		else
			NameBox.Clear();
	}
}
