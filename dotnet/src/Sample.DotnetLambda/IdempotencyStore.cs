using Amazon.Lambda.APIGatewayEvents;
using System.Collections.Concurrent;

namespace Sample.DotnetLambda;

public interface IIdempotencyStore
{
    APIGatewayProxyResponse? Get(string key);
    void Set(string key, APIGatewayProxyResponse response);
}

public sealed class InMemoryIdempotencyStore : IIdempotencyStore
{
    private readonly ConcurrentDictionary<string, APIGatewayProxyResponse> _store = new();

    public APIGatewayProxyResponse? Get(string key) => _store.TryGetValue(key, out var value) ? value : null;

    public void Set(string key, APIGatewayProxyResponse response) => _store.TryAdd(key, response);
}
