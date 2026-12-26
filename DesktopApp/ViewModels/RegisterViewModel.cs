using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopApp.Models;
using DesktopApp.Services.Auth;
using DesktopApp.Services.Dialog;

namespace DesktopApp.ViewModels;

public partial class RegisterViewModel(IAuthService authService) : ViewModelBase, IClosableDialog
{
    public string Title => "Signing up";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RegisterCommand))]
    public partial string Username { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RegisterCommand))]
    public partial string Name { get; set; } = "string.Empty";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RegisterCommand))]
    public partial string Password { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    public event Action<bool?>? RequestClose;
    
    private bool CanRegister() =>
        !string.IsNullOrWhiteSpace(Username) &&
        !string.IsNullOrWhiteSpace(Name) &&
        !string.IsNullOrWhiteSpace(Password);

    [RelayCommand(CanExecute = nameof(CanRegister))]
    private async Task RegisterAsync(CancellationToken ct)
    {
        ErrorMessage = null;
        try
        {
            await authService.RegisterAndLoginAsync(Username.Trim(), Password, ct);
            RequestClose?.Invoke(true);
        }
        catch (ApiException ex) when (ex.HasValidationErrors)
        {
            ErrorMessage = ex.GetFormattedValidationErrors();
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "Could not connect to server. Check your network connection and try again.";
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}
