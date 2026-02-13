package com.example.sample;

import com.amazonaws.services.lambda.runtime.Context;
import com.amazonaws.services.lambda.runtime.RequestHandler;
import com.amazonaws.services.lambda.runtime.events.APIGatewayProxyRequestEvent;
import com.amazonaws.services.lambda.runtime.events.APIGatewayProxyResponseEvent;
import java.util.List;
import java.util.Map;

public class SampleHandler implements RequestHandler<APIGatewayProxyRequestEvent, APIGatewayProxyResponseEvent> {
    private static final IdempotencyStore STORE = new IdempotencyStore();
    private final List<Middleware> pipeline;

    public SampleHandler() {
        this.pipeline = List.of(
                Middlewares.authentication(),
                Middlewares.idempotency(STORE),
                Middlewares.validation());
    }

    @Override
    public APIGatewayProxyResponseEvent handleRequest(APIGatewayProxyRequestEvent input, Context context) {
        if (!"POST".equalsIgnoreCase(input.getHttpMethod())) {
            return ApiResponse.json(405, Map.of("error", "Method Not Allowed"));
        }
        if (!"/sample/java".equalsIgnoreCase(input.getPath())) {
            return ApiResponse.json(404, Map.of("error", "Not Found"));
        }

        RequestContext ctx = new RequestContext();
        ctx.request = input;

        Middleware.Next terminal = c -> ApiResponse.json(200, Map.of("message", "Hello World! Your sub is " + c.sub));

        Middleware.Next chain = terminal;
        for (int i = pipeline.size() - 1; i >= 0; i--) {
            Middleware current = pipeline.get(i);
            Middleware.Next next = chain;
            chain = c -> current.invoke(c, next);
        }
        return chain.next(ctx);
    }
}
