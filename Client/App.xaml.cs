namespace Client;

using System.IO;
using System.Windows;

public partial class App : Application
{
    public static Schema.UserResponseDto? CurrentUser { get; set; }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (Protocol.TryParse(e.Args, out Guid gameId, out string versionName))
        {
            try
            {
                API.LoadCookies();

                (Schema.GameResponseDto? game, string? error) = await API.GetAsync<Schema.GameResponseDto>($"games/{gameId}");
                
                if (error is not null || game is null)
                    throw new InvalidOperationException(error ?? "Игра не найдена.");

                await GameInstaller.InstallAsync(gameId, game.Name, versionName);
                GameInstaller.Launch(game.Name, versionName);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or InvalidOperationException or System.Net.Http.HttpRequestException)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }

            Shutdown();

            return;
        }

        new Authorization().Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { API.SaveCookies(); } catch (IOException) { }
        base.OnExit(e);
    }
}
