using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Extensions.Configuration;

namespace Soenneker.Fred.HttpClients;

internal sealed class FredAuthenticationHandler(Uri origin, IConfiguration configuration) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Uri uri = request.RequestUri ?? throw new InvalidOperationException("Missing FRED URI.");
        if (Uri.Compare(uri, origin, UriComponents.SchemeAndServer, UriFormat.SafeUnescaped, StringComparison.OrdinalIgnoreCase) != 0 ||
            !uri.AbsolutePath.StartsWith("/fred/", StringComparison.Ordinal) || uri.UserInfo.Length != 0 || uri.Segments.Length < 3)
            throw new InvalidOperationException("Refusing to send FRED credentials outside the configured API.");

        string segment = uri.Segments[2].TrimEnd('/');
        bool v2 = segment == "v2";
        if (!v2 && segment.StartsWith('v') && segment.Length > 1 && char.IsAsciiDigit(segment[1]))
            throw new InvalidOperationException("Unknown FRED authentication version.");

        string key = configuration[v2 ? "Fred:V2:ApiKey" : "Fred:V1:ApiKey"] ?? configuration.GetStringStrict("Fred:ApiKey");
        string format = v2 ? "format" : "file_type";
        var query = new List<string>();
        bool hasFormat = false;
        foreach (string pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string name = Uri.UnescapeDataString(pair.Split('=', 2)[0]);
            if (name.Equals("api_key", StringComparison.OrdinalIgnoreCase))
                continue;
            hasFormat |= name.Equals(format, StringComparison.OrdinalIgnoreCase);
            query.Add(pair);
        }

        if (!hasFormat)
            query.Add(format + "=json");
        if (!v2)
            query.Add("api_key=" + Uri.EscapeDataString(key));

        request.Headers.Authorization = v2 ? new AuthenticationHeaderValue("Bearer", key) : null;
        request.RequestUri = new UriBuilder(uri) { Query = string.Join('&', query) }.Uri;
        try
        {
            return await base.SendAsync(request, cancellationToken);
        }
        finally
        {
            request.RequestUri = uri;
            request.Headers.Authorization = null;
        }
    }
}


