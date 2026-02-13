using Amazon.Lambda.APIGatewayEvents;
using Sample.DotnetLambda;
using System.Text;
using System.Text.Json;

namespace Sample.DotnetLambda.Tests;

public class FunctionTests
{
    private readonly Function _function = new();

    [Fact]
    public async Task Returns401WhenAuthMissing()
    {
        var response = await _function.FunctionHandler(BaseRequest(), null!);
        Assert.Equal(401, response.StatusCode);
    }


    [Fact]
    public async Task Returns405WhenMethodInvalid()
    {
        var req = BaseRequest();
        req.HttpMethod = "GET";
        var response = await _function.FunctionHandler(req, null!);
        Assert.Equal(405, response.StatusCode);
    }

    [Fact]
    public async Task Returns400WhenIdempotencyMissing()
    {
        var req = BaseRequest();
        req.Headers.Remove("Idempotency-Key");
        req.Headers["Authorization"] = $"Bearer {BuildToken("u1")}";
        var response = await _function.FunctionHandler(req, null!);
        Assert.Equal(400, response.StatusCode);
    }

    [Fact]
    public async Task SupportsCaseInsensitiveAuthorizationHeader()
    {
        var req = BaseRequest();
        req.Headers.Remove("Idempotency-Key");
        req.Headers["idempotency-key"] = Guid.NewGuid().ToString();
        req.Headers["authorization"] = $"Bearer {BuildToken("sub-lower")}";
        req.Body = JsonSerializer.Serialize(new
        {
            id = Guid.NewGuid(),
            period_start = DateTimeOffset.UtcNow,
            period_end = DateTimeOffset.UtcNow.AddDays(1),
            report_name = "report"
        });
        var response = await _function.FunctionHandler(req, null!);
        Assert.Equal(200, response.StatusCode);
    }
    [Fact]
    public async Task Returns422WhenPayloadInvalid()
    {
        var req = BaseRequest();
        req.Headers["Authorization"] = $"Bearer {BuildToken("u1")}";
        req.Body = "{}";

        var response = await _function.FunctionHandler(req, null!);
        Assert.Equal(422, response.StatusCode);
    }

    [Fact]
    public async Task ReturnsSameResponseForIdempotentRequest()
    {
        var req = ValidRequest("abc");
        var first = await _function.FunctionHandler(req, null!);
        var second = await _function.FunctionHandler(req, null!);

        Assert.Equal(first.Body, second.Body);
        Assert.Equal(200, second.StatusCode);
    }

    [Fact]
    public async Task ReturnsHelloWorldAndSub()
    {
        var req = ValidRequest(Guid.NewGuid().ToString());
        var response = await _function.FunctionHandler(req, null!);

        var json = JsonDocument.Parse(response.Body);
        Assert.Equal(200, response.StatusCode);
        Assert.Contains("demo-sub", json.RootElement.GetProperty("message").GetString());
    }

    private static APIGatewayProxyRequest BaseRequest() => new()
    {
        HttpMethod = "POST",
        Path = "/sample/dotnet",
        Headers = new Dictionary<string, string>
        {
            ["Idempotency-Key"] = Guid.NewGuid().ToString()
        },
        Body = "{}"
    };

    private static APIGatewayProxyRequest ValidRequest(string idempotencyKey)
    {
        var req = BaseRequest();
        req.Headers["Idempotency-Key"] = idempotencyKey;
        req.Headers["Authorization"] = $"Bearer {BuildToken("demo-sub")}";
        req.Body = JsonSerializer.Serialize(new
        {
            id = Guid.NewGuid(),
            period_start = DateTimeOffset.UtcNow,
            period_end = DateTimeOffset.UtcNow.AddDays(1),
            report_name = "report"
        });
        return req;
    }

    private static string BuildToken(string sub)
    {
        string B64(string v) => Convert.ToBase64String(Encoding.UTF8.GetBytes(v)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return $"{B64("{\"alg\":\"none\"}")}.{B64($"{{\"sub\":\"{sub}\"}}")}.";
    }
}
