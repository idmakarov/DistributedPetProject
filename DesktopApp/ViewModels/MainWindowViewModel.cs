using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DesktopApp.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    public AuthViewModel AuthViewModel { get; }

    public ObservableCollection<PageViewModelBase> Pages { get; }

    [ObservableProperty]
    public partial PageViewModelBase CurrentPage { get; set; }

    public MainWindowViewModel(
        AuthViewModel authViewModel,
        AuditViewModel auditViewModel,
        ProfileViewModel profileViewModel,
        AboutViewModel aboutViewModel)
    {
        AuthViewModel = authViewModel;

        Pages =
        [
            profileViewModel,
            auditViewModel,
            aboutViewModel
        ];
        CurrentPage = Pages.First();
    }

    [RelayCommand]
    private void NavigateTo(PageViewModelBase page)
    {
        CurrentPage = page;
    }
}