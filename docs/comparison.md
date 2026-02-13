# Java vs .NET Native Lambda Comparison

## Common implementation choices

Both handlers use a middleware pipeline with the same order:

1. Authentication (`Authorization: Bearer <jwt>`)
2. Idempotency (`Idempotency-Key`)
3. Payload validation
4. Business response generation

Both decode JWT payload without signature verification for demo purposes. In production, use Cognito/JWKS verification.

## Native compilation approach

- **.NET**: Native AOT publish targeting `linux-arm64` using `PublishAot=true`.
- **Java**: GraalVM Native Image build targeting `linux-aarch64`.

Both are configured for API Gateway proxy + custom runtime (`provided.al2023`) in CDK.

## Pros and cons

### .NET Native AOT

**Pros**
- Strong C# ergonomics and excellent test experience.
- Very fast cold starts with AOT binaries.
- Low memory footprint for simple handlers.

**Cons**
- AOT compatibility constraints for reflection-heavy libraries.
- Requires careful trimming/AOT-safe coding.

### Java + GraalVM Native

**Pros**
- Mature Java ecosystem and tooling.
- Significant cold-start improvement over JVM mode.
- Good performance at steady throughput.

**Cons**
- Native-image builds can be slower and more complex.
- Reflection/configuration can require extra metadata.

## Expected performance

For simple API handlers like this sample:

- **Cold start**: .NET AOT and Java Native should both be significantly faster than managed runtimes, with results often close depending on memory/CPU settings.
- **Warm latency**: likely very similar; often dominated by API Gateway and network overhead.
- **Build time**: Java native-image generally takes longer.

Use the provided `perf/k6-sample.js` script to measure real environment behavior and compare p95 latency and throughput.
