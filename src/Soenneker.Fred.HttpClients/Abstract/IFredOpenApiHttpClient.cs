using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Threading;

namespace Soenneker.Fred.HttpClients.Abstract;

/// <summary>
/// Provides an authenticated FRED HTTP client. Fred:V1:ApiKey and Fred:V2:ApiKey override Fred:ApiKey.
/// </summary>
public interface IFredOpenApiHttpClient : IDisposable, IAsyncDisposable
{
    /// <summary>Gets the cached client. Requests default to JSON.</summary>
    ValueTask<HttpClient> Get(CancellationToken cancellationToken = default);
}

