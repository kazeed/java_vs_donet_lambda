package com.example.sample;

import com.amazonaws.services.lambda.runtime.events.APIGatewayProxyResponseEvent;
import com.fasterxml.jackson.databind.ObjectMapper;
import java.nio.charset.StandardCharsets;
import java.util.Base64;
import java.util.Map;

public final class Middlewares {
    private static final ObjectMapper MAPPER = new ObjectMapper().findAndRegisterModules();

    private Middlewares() {}

    public static Middleware authentication() {
        return (ctx, next) -> {
            String auth = header(ctx, "Authorization");
            if (auth == null || !auth.startsWith("Bearer ")) {
                return ApiResponse.json(401, Map.of("error", "Missing bearer token"));
            }
            try {
                String token = auth.substring(7).trim();
                String[] parts = token.split("\\.");
                if (parts.length < 2) return ApiResponse.json(401, Map.of("error", "Invalid token"));
                String payload = new String(Base64.getUrlDecoder().decode(parts[1]), StandardCharsets.UTF_8);
                var node = MAPPER.readTree(payload);
                String sub = node.path("sub").asText();
                if (sub == null || sub.isBlank()) return ApiResponse.json(401, Map.of("error", "Invalid token"));
                ctx.sub = sub;
                return next.next(ctx);
            } catch (Exception e) {
                return ApiResponse.json(401, Map.of("error", "Invalid token"));
            }
        };
    }

    public static Middleware idempotency(IdempotencyStore store) {
        return (ctx, next) -> {
            String key = header(ctx, "Idempotency-Key");
            if (key == null || key.isBlank()) {
                return ApiResponse.json(400, Map.of("error", "Idempotency-Key is required"));
            }
            APIGatewayProxyResponseEvent cached = store.get(key);
            if (cached != null) return cached;
            APIGatewayProxyResponseEvent response = next.next(ctx);
            if (response.getStatusCode() < 400) store.set(key, response);
            return response;
        };
    }

    public static Middleware validation() {
        return (ctx, next) -> {
            try {
                if (ctx.request.getBody() == null || ctx.request.getBody().isBlank()) {
                    return ApiResponse.json(400, Map.of("error", "Body is required"));
                }
                SampleRequest req = MAPPER.readValue(ctx.request.getBody(), SampleRequest.class);
                if (req == null || req.id() == null || req.periodStart() == null || req.periodEnd() == null
                        || !req.periodEnd().isAfter(req.periodStart())
                        || req.reportName() == null || req.reportName().isBlank() || req.reportName().length() > 100) {
                    return ApiResponse.json(422, Map.of("error", "Body validation failed"));
                }
                ctx.body = req;
                return next.next(ctx);
            } catch (Exception e) {
                return ApiResponse.json(400, Map.of("error", "Body is invalid JSON"));
            }
        };
    }

    private static String header(RequestContext ctx, String name) {
        if (ctx.request.getHeaders() == null) return null;
        String direct = ctx.request.getHeaders().get(name);
        if (direct != null) return direct;
        for (Map.Entry<String, String> entry : ctx.request.getHeaders().entrySet()) {
            if (entry.getKey() != null && entry.getKey().equalsIgnoreCase(name)) return entry.getValue();
        }
        return null;
    }
}
