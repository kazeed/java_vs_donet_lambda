using System.Text.Json.Serialization;

namespace Sample.DotnetLambda;

public sealed record SampleRequest(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("period_start")] DateTimeOffset PeriodStart,
    [property: JsonPropertyName("period_end")] DateTimeOffset PeriodEnd,
    [property: JsonPropertyName("report_name")] string ReportName);

public sealed record TokenClaims(string Sub);

public sealed class RequestContext
{
    public required Amazon.Lambda.APIGatewayEvents.APIGatewayProxyRequest Request { get; init; }
    public SampleRequest? Body { get; set; }
    public TokenClaims? Claims { get; set; }
}
