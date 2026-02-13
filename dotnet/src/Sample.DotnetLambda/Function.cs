using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;

namespace Sample.DotnetLambda;

public class Function
{
    private static readonly InMemoryIdempotencyStore Store = new();
    private readonly IMiddleware[] _pipeline;

    public Function() : this([new AuthenticationMiddleware(), new IdempotencyMiddleware(Store), new ValidationMiddleware()])
    {
    }

    public Function(IMiddleware[] pipeline)
    {
        _pipeline = pipeline;
    }

    public Task<APIGatewayProxyResponse> FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
    {
        if (!HttpMethods.IsPost(request.HttpMethod))
        {
            return Task.FromResult(Responses.Json(405, new { error = "Method Not Allowed" }));
        }

        if (!string.Equals(request.Path, "/sample/dotnet", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(Responses.Json(404, new { error = "Not Found" }));
        }

        request.Headers ??= new Dictionary<string, string>();
        var requestContext = new RequestContext
        {
            Request = request
        };

        return BuildPipeline()(requestContext);
    }

    private RequestDelegate BuildPipeline()
    {
        RequestDelegate terminal = context =>
        {
            var response = new { message = $"Hello World! Your sub is {context.Claims!.Sub}" };
            return Task.FromResult(Responses.Json(200, response));
        };

        return _pipeline.Reverse().Aggregate(terminal, (next, middleware) => context => middleware.InvokeAsync(context, next));
    }
}

public static class HttpMethods
{
    public static bool IsPost(string? method) => string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase);
}
