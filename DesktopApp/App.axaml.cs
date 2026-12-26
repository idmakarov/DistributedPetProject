using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using DesktopApp.Models;
using DesktopApp.Services.ApiClient;
using DesktopApp.Services.Auth;
using DesktopApp.Services.Dialog;
using DesktopApp.ViewModels;
using DesktopApp.Views;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using AuthService = DesktopApp.Services.Auth.AuthService;

namespace DesktopApp;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();
        
        var services = new ServiceCollection();
        ConfigureServices(services, configuration);
        var serviceProvider = services.BuildServiceProvider();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = serviceProvider.GetRequiredService<MainWindowViewModel>(),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
    
    private void ConfigureServices(IServiceCollection services, IConfigurationRoot configuration)
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime)
            services.AddSingleton<IApplicationLifetime>(_ => ApplicationLifetime);
        
        services.Configure<ApiSettings>(configuration.GetSection(ApiSettings.SectionName));
        
        var keysDir = new DirectoryInfo(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DistributedPetClient",
            "keys"));

        services.AddDataProtection()
            .PersistKeysToFileSystem(keysDir)
            .SetApplicationName("DistributedPetClient");
        
        // services.AddSingleton<ITokenStore, InMemoryTokenStore>();
        services.AddSingleton<ITokenStore, PersistentTokenStore>();
        services.AddTransient<AuthHeaderHandler>();

        // 1. Anonymous Auth client (used internally by AuthHeaderHandler for /refresh)
        services.AddHttpClient("AuthAnonymous", (sp, client) =>
            {
                var settings = sp.GetRequiredService<IOptions<ApiSettings>>().Value;
                client.BaseAddress = new Uri(settings.AuthBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
                client.DefaultRequestHeaders.Accept.Add(
                    new MediaTypeWithQualityHeaderValue("application/json"));
            });

        // 2. Authenticated Auth client (for /login, /register, /me, /logout)
        services.AddHttpClient("AuthApi", (sp, client) =>
            {
                var settings = sp.GetRequiredService<IOptions<ApiSettings>>().Value;
                client.BaseAddress = new Uri(settings.AuthBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
                client.DefaultRequestHeaders.Accept.Add(
                    new MediaTypeWithQualityHeaderValue("application/json"));
            })
            .AddHttpMessageHandler<AuthHeaderHandler>();

        // 3. Authenticated Audit client (for /api/audit/users/{id})
        services.AddHttpClient("AuditApi", (sp, client) =>
            {
                var settings = sp.GetRequiredService<IOptions<ApiSettings>>().Value;
                client.BaseAddress = new Uri(settings.AuditBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
                client.DefaultRequestHeaders.Accept.Add(
                    new MediaTypeWithQualityHeaderValue("application/json"));
            })
            .AddHttpMessageHandler<AuthHeaderHandler>();

        // Register Keyed IApiClient instances (.NET 8 / 9 / 10)
        services.AddKeyedSingleton<IApiClient>("Auth", (sp, _) =>
        {
            var factory = sp.GetRequiredService<IHttpClientFactory>();
            return new ApiClient(factory.CreateClient("AuthApi"));
        });

        services.AddKeyedSingleton<IApiClient>("Audit", (sp, _) =>
        {
            var factory = sp.GetRequiredService<IHttpClientFactory>();
            return new ApiClient(factory.CreateClient("AuditApi"));
        });
        
        services.AddSingleton<IAuthService, AuthService>();
        services.AddSingleton<IDialogService, DialogService>();

        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<RegisterViewModel>();
        services.AddTransient<AuthViewModel>();
        services.AddTransient<AuditViewModel>();
        services.AddTransient<ProfileViewModel>();
        services.AddTransient<AboutViewModel>();
    }
}