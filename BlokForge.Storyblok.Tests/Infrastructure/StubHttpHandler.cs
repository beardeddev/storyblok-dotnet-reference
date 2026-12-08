using System.Net;

namespace BlokForge.Storyblok.Tests.Infrastructure;

internal sealed class StubHttpHandler(
    Func<CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    public StubHttpHandler(string json, HttpStatusCode status = HttpStatusCode.OK)
        : this(_ => Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        }))
    {
    }

    public List<(HttpMethod Method, Uri Uri)> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add((request.Method, request.RequestUri!));
        return respond(cancellationToken);
    }
}
