namespace Sample.DotnetLambda;

public static class HttpHeaders
{
    public static bool TryGet(IDictionary<string, string> headers, string name, out string value)
    {
        if (headers.TryGetValue(name, out value!))
        {
            return true;
        }

        var kv = headers.FirstOrDefault(h => string.Equals(h.Key, name, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(kv.Key))
        {
            value = kv.Value;
            return true;
        }

        value = string.Empty;
        return false;
    }
}
