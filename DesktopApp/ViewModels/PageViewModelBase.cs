using CommunityToolkit.Mvvm.ComponentModel;

namespace DesktopApp.ViewModels;

public abstract partial class PageViewModelBase : ViewModelBase
{
    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;
}