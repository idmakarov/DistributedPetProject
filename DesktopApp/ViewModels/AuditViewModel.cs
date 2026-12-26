using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using Common.Contracts.Audit;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopApp.Models;
using DesktopApp.Services.ApiClient;
using DesktopApp.Services.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace DesktopApp.ViewModels;

public partial class AuditViewModel : PageViewModelBase
{
    private readonly IAuthService _authService;
    private readonly IApiClient _auditApi;
    
    public ObservableCollection<AuditEventMessage> AuditLogs { get; } = [];
    
    [ObservableProperty]
    public partial string? AuditErrorMessage { get; private set; }
    public bool IsAuthenticated => _authService.IsAuthenticated;
    
    /// <inheritdoc/>
    public AuditViewModel(IAuthService authService,
        [FromKeyedServices("Audit")] IApiClient auditApi)
    {
        _authService = authService;
        _auditApi = auditApi;

        _authService.AuthStateChanged += OnAuthStateChanged;
        Title = "Audit Logs";
    }

    private async void OnAuthStateChanged()
    {
        OnPropertyChanged(nameof(IsAuthenticated));

        if (_authService.IsAuthenticated)
        {
            await LoadAuditLogsCommand.ExecuteAsync(null);
        }
        else
        {
            AuditLogs.Clear();
        }
    }
    
    [RelayCommand]
    private async Task LoadAuditLogsAsync(CancellationToken ct)
    {
        if (_authService.CurrentUser is null)
            return;

        try
        {
            AuditErrorMessage = null;
            
            var logs = await _auditApi.GetAsync<List<AuditEventMessage>>(
                $"api/audit/users/{_authService.CurrentUser.Id}",
                ct);

            AuditLogs.Clear();
            foreach (var log in logs)
            {
                AuditLogs.Add(log);
            }
        }
        catch (ApiException ex)
        {
            AuditErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            AuditErrorMessage = "Failed to load audit history.";
        }
    }
}