using System;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace Soenneker.Fred.HttpClients.Tests;

public sealed class FredOpenApiHttpClientTests
{
    [Test]
    public async Task SelectsCredentialsPerRequestAndPreservesEncodedQueries()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        config["Fred:ApiKey"] = "shared+key";
        config["Fred:V2:ApiKey"] = "second";
        var origin = new Uri("https://api.stlouisfed.org");
        var capture = new CaptureHandler();
        using var client = new HttpClient(new FredAuthenticationHandler(origin, config) { InnerHandler = capture }) { BaseAddress = origin };
        using var v1 = await client.GetAsync("/fred/example?search_text=a%26b&api_key=old");
        await Assert.That(capture.Query).IsEqualTo("?search_text=a%26b&file_type=json&api_key=shared%2Bkey");
        await Assert.That(capture.Authorization).IsNull();

        using var v2 = await client.GetAsync("/fred/v2/example?next_cursor=a%2Cb&api_key=old");
        await Assert.That(capture.Query).IsEqualTo("?next_cursor=a%2Cb&format=json");
        await Assert.That(capture.Authorization).IsEqualTo("Bearer second");

        config["Fred:V1:ApiKey"] = "first";
        using var xml = await client.GetAsync("/fred/example?file_type=xml");
        await Assert.That(capture.Query).IsEqualTo("?file_type=xml&api_key=first");
        await Assert.That(capture.Authorization).IsNull();
        await Assert.That(async () => await client.GetAsync("https://invalid.example/fred/test")).Throws<InvalidOperationException>();
    }
}

