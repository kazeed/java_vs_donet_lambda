# Java vs .NET Lambda Sample APIs

This repository contains two equivalent AWS Lambda implementations behind one API Gateway:

- `POST /sample/dotnet`
- `POST /sample/java`

Both endpoints implement:

- Bearer-token authentication validation (middleware/filter style)
- Idempotency with `Idempotency-Key` header replay
- JSON body validation (`id`, `period_start`, `period_end`, `report_name` max 100)
- Success response: `{ "message": "Hello World! Your sub is {sub}" }`

> Note: The original request listed `period_start` twice. This implementation assumes the second one is `period_end`.

## Project layout

- `dotnet/` .NET Lambda implementation + tests
- `java/` Java Lambda implementation + tests
- `infra/` AWS CDK stack (single API Gateway + both Lambdas)
- `perf/` performance test scripts (k6)
- `docs/comparison.md` stack comparison and expected performance

## Build and test

### .NET Lambda

```bash
cd dotnet
DOTNET_EnableWriteXorExecute=0 dotnet test --collect:"XPlat Code Coverage"
dotnet publish src/Sample.DotnetLambda/Sample.DotnetLambda.csproj -c Release -r linux-arm64 -o publish
```

### Java Lambda

```bash
cd java
mvn test
mvn -Pcoverage test
mvn -Pnative native:compile
mkdir -p publish && cp target/sample-java-lambda publish/bootstrap
```

## CDK deployment

```bash
cd infra
npm install
npm run build
npx cdk deploy
```

The stack exposes routes under the deployed API Gateway URL:

- `.../sample/dotnet`
- `.../sample/java`

## Performance testing

Use k6 against deployed endpoints:

```bash
DOTNET_URL="https://<api-id>.execute-api.<region>.amazonaws.com/prod" \
JAVA_URL="https://<api-id>.execute-api.<region>.amazonaws.com/prod" \
k6 run perf/k6-sample.js
```

Compare latency metrics (`p95`, `avg`) and request throughput.
