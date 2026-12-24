using System.Threading;
using System.Threading.Tasks;

namespace DesktopApp.Services.ApiClient;

public interface IApiClient
{
    Task<TResponse> GetAsync<TResponse>(string endpoint, CancellationToken ct = default);
    Task<TResponse> PostAsync<TRequest, TResponse>(string endpoint, TRequest payload, CancellationToken ct = default);
}