using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Networking;

namespace SkyCD.Plugin.Metadata.MusicBrainz.Tests;

internal sealed class StubHttpClient(string body = "{}") : IHttpClient
{
    public List<string> Requested { get; } = [];

    public TimeSpan MinimumRequestInterval { get; private set; }

    public Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken,
        TimeSpan minimumRequestInterval = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Requested.Add(request.RequestUri!.AbsoluteUri);
        MinimumRequestInterval = minimumRequestInterval;
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
    }
}
