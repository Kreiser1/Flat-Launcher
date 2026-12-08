namespace Client;

using System.Windows;
using Schema;

public partial class App : Application
{
    public static UserResponseDto? CurrentUser { get; set; }

    protected override void OnExit(ExitEventArgs e)
    {
        API.SaveCookies();
        base.OnExit(e);
    }
}
