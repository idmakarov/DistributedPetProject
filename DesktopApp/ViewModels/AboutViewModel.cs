namespace DesktopApp.ViewModels;

public class AboutViewModel : PageViewModelBase
{
    public string DeveloperName => "Ivan Makarov";
    public string Position => ".NET Frontend Developer (Avalonia UI)";
    public string GitHubText => "https://github.com/idmakarov/DistributedPetProject";
    public string GitHubUrl => "https://github.com/idmakarov/DistributedPetProject";
    public string TelegramText => "https://t.me/imadiwici";
    public string TelegramUrl => "https://t.me/imadiwici";

    public AboutViewModel()
    {
        Title = "About";
    }
}