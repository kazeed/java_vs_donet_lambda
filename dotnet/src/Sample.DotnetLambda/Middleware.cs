using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;
using Amazon.Lambda.APIGatewayEvents;

namespace Sample.DotnetLambda;

public delegate Task<APIGatewayProxyResponse> RequestDelegate(RequestContext context);

public interface IMiddleware
{
    Task<APIGatewayProxyResponse> InvokeAsync(RequestContext context, RequestDelegate next);
}

public static class Responses
{
    public static APIGatewayProxyResponse Json(int statusCode, object payload) => new()
    {
        StatusCode = statusCode,
        Body = JsonSerializer.Serialize(payload),
        Headers = new Dictionary<string, string> { ["Content-Type"] = "application/json" }
    };
}

public sealed class AuthenticationMiddleware : IMiddleware
{
    public Task<APIGatewayProxyResponse> InvokeAsync(RequestContext context, RequestDelegate next)
    {
        if (!HttpHeaders.TryGet(context.Request.Headers, "Authorization", out var authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(Responses.Json(401, new { error = "Missing bearer token" }));
        }

        try
        {
            var token = authHeader[7..].Trim();
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            var sub = jwt.Claims.FirstOrDefault(c => c.Type == "sub")?.Value;
            if (string.IsNullOrWhiteSpace(sub))
            {
                return Task.FromResult(Responses.Json(401, new { error = "Invalid token" }));
            }

            context.Claims = new TokenClaims(sub);
            return next(context);
        }
        catch
        {
            return Task.FromResult(Responses.Json(401, new { error = "Invalid token" }));
        }
    }
}

public sealed class IdempotencyMiddleware(IIdempotencyStore store) : IMiddleware
{
    public async Task<APIGatewayProxyResponse> InvokeAsync(RequestContext context, RequestDelegate next)
    {
        if (!HttpHeaders.TryGet(context.Request.Headers, "Idempotency-Key", out var key) || string.IsNullOrWhiteSpace(key))
        {
            return Responses.Json(400, new { error = "Idempotency-Key is required" });
        }

        var cached = store.Get(key);
        if (cached is not null)
        {
            return cached;
        }

        var response = await next(context);
        if (response.StatusCode < 400)
        {
            store.Set(key, response);
        }

        return response;
    }
}

public sealed class ValidationMiddleware : IMiddleware
{
    public Task<APIGatewayProxyResponse> InvokeAsync(RequestContext context, RequestDelegate next)
    {
        if (string.IsNullOrWhiteSpace(context.Request.Body))
        {
            return Task.FromResult(Responses.Json(400, new { error = "Body is required" }));
        }

        SampleRequest? body;
        try
        {
            body = JsonSerializer.Deserialize<SampleRequest>(context.Request.Body);
        }
        catch
        {
            return Task.FromResult(Responses.Json(400, new { error = "Body is invalid JSON" }));
        }

        if (body is null || body.Id == Guid.Empty || body.PeriodStart == default || body.PeriodEnd == default || body.PeriodEnd <= body.PeriodStart || string.IsNullOrWhiteSpace(body.ReportName) || body.ReportName.Length > 100)
        {
            return Task.FromResult(Responses.Json(422, new { error = "Body validation failed" }));
        }

        context.Body = body;
        return next(context);
    }
}
