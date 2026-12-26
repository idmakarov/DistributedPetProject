using Avalonia.Controls;
using Avalonia.Interactivity;
using DesktopApp.ViewModels;

namespace DesktopApp.Views;

public partial class AuthView : UserControl
{
    public AuthView()
    {
        InitializeComponent();
    }

    protected override async void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        if (DataContext is AuthViewModel vm && vm.RestoreSessionCommand.CanExecute(null))
        {
            await vm.RestoreSessionCommand.ExecuteAsync(null);
        }
    }
}