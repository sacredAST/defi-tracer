using System.Net;
using System.Net.Http.Headers;

namespace CPTrace.Tests.Support;

public sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Dictionary<string, string> _responsesByUrl;

    public FakeHttpMessageHandler(Dictionary<string, string> responsesByUrl)
    {
        _responsesByUrl = responsesByUrl;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.ToString();

        if (!_responsesByUrl.TryGetValue(url, out var json))
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json),
        };
        response.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        return Task.FromResult(response);
    }
}
