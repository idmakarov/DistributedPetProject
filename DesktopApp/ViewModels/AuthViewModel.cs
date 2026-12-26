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

public partial class AuthViewModel : ViewModelBase, IDisposable
{
    private readonly IAuthService _authService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    public partial string Login { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    public partial string Password { get; set; } = string.Empty;
    
    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial string? ErrorMessage { get; set; }

    public bool IsAuthenticated => _authService.IsAuthenticated;

    public AuthViewModel(IAuthService authService, IDialogService dialogService)
    {
        _authService = authService;
        _dialogService = dialogService;

        _authService.AuthStateChanged += OnAuthStateChanged;
    }

    private void OnAuthStateChanged()
    {
        OnPropertyChanged(nameof(IsAuthenticated));

        if (!IsAuthenticated) return;
        
        Login = string.Empty;
        Password = string.Empty;
        ErrorMessage = null;
    }

    [RelayCommand]
    private async Task RestoreSession(CancellationToken ct)
    {
        IsLoading = true;

        try
        {
            _ = await _authService.TryRestoreSessionAsync(ct);
            IsLoading = false;
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "Could not connect to server. Check your network connection and try again.";
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }

    private bool CanLogin() =>
        !string.IsNullOrWhiteSpace(Login) &&
        !string.IsNullOrWhiteSpace(Password);

    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task LoginAsync(CancellationToken ct)
    {
        ErrorMessage = null;

        try
        {
            await _authService.LoginAsync(Login.Trim(), Password, ct);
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

    [RelayCommand]
    private async Task OpenRegisterAsync()
    {
        ErrorMessage = null;
        await _dialogService.ShowDialogAsync<RegisterViewModel>();
    }

    [RelayCommand]
    private async Task LogoutAsync(CancellationToken ct)
    {
        ErrorMessage = null;

        try
        {
            await _authService.LogoutAsync(ct);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    public void Dispose()
    {
        _authService.AuthStateChanged -= OnAuthStateChanged;
    }
}
