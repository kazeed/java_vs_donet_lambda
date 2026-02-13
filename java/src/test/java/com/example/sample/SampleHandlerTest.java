package com.example.sample;

import com.amazonaws.services.lambda.runtime.events.APIGatewayProxyRequestEvent;
import org.junit.jupiter.api.Test;

import java.nio.charset.StandardCharsets;
import java.time.OffsetDateTime;
import java.util.Base64;
import java.util.Map;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.*;

class SampleHandlerTest {
    private final SampleHandler handler = new SampleHandler();

    @Test
    void returns401WhenNoAuth() {
        var response = handler.handleRequest(baseRequest(), null);
        assertEquals(401, response.getStatusCode());
    }


    @Test
    void returns400WhenIdempotencyMissing() {
        var req = new APIGatewayProxyRequestEvent()
                .withHttpMethod("POST")
                .withPath("/sample/java")
                .withBody("{}")
                .withHeaders(Map.of("Authorization", "Bearer " + token("u1")));
        var response = handler.handleRequest(req, null);
        assertEquals(400, response.getStatusCode());
    }

    @Test
    void acceptsCaseInsensitiveHeaders() {
        var json = String.format("{\"id\":\"%s\",\"period_start\":\"%s\",\"period_end\":\"%s\",\"report_name\":\"report\"}",
                UUID.randomUUID(), OffsetDateTime.now(), OffsetDateTime.now().plusDays(1));
        var req = new APIGatewayProxyRequestEvent()
                .withHttpMethod("POST")
                .withPath("/sample/java")
                .withBody(json)
                .withHeaders(Map.of("authorization", "Bearer " + token("lower"), "idempotency-key", "lower-key"));
        var response = handler.handleRequest(req, null);
        assertEquals(200, response.getStatusCode());
    }

    @Test
    void returns422WhenPeriodInvalid() {
        var json = String.format("{\"id\":\"%s\",\"period_start\":\"%s\",\"period_end\":\"%s\",\"report_name\":\"report\"}",
                UUID.randomUUID(), OffsetDateTime.now(), OffsetDateTime.now().minusDays(1));
        var req = new APIGatewayProxyRequestEvent()
                .withHttpMethod("POST")
                .withPath("/sample/java")
                .withBody(json)
                .withHeaders(Map.of("Authorization", "Bearer " + token("demo-sub"), "Idempotency-Key", "bad-period"));
        var response = handler.handleRequest(req, null);
        assertEquals(422, response.getStatusCode());
    }
    @Test
    void returns422ForValidation() {
        var req = baseRequest();
        req.setHeaders(Map.of("Authorization", "Bearer " + token("u1"), "Idempotency-Key", "k2"));
        req.setBody("{}");
        var response = handler.handleRequest(req, null);
        assertEquals(422, response.getStatusCode());
    }

    @Test
    void returnsIdempotentResponse() {
        var req = validRequest("same");
        var first = handler.handleRequest(req, null);
        var second = handler.handleRequest(req, null);
        assertEquals(first.getBody(), second.getBody());
    }

    @Test
    void returnsHelloSub() {
        var req = validRequest("new");
        var response = handler.handleRequest(req, null);
        assertEquals(200, response.getStatusCode());
        assertTrue(response.getBody().contains("demo-sub"));
    }

    private APIGatewayProxyRequestEvent baseRequest() {
        return new APIGatewayProxyRequestEvent()
                .withHttpMethod("POST")
                .withPath("/sample/java")
                .withBody("{}")
                .withHeaders(Map.of("Idempotency-Key", UUID.randomUUID().toString()));
    }

    private APIGatewayProxyRequestEvent validRequest(String key) {
        var json = String.format("{\"id\":\"%s\",\"period_start\":\"%s\",\"period_end\":\"%s\",\"report_name\":\"report\"}",
                UUID.randomUUID(), OffsetDateTime.now(), OffsetDateTime.now().plusDays(1));
        return new APIGatewayProxyRequestEvent()
                .withHttpMethod("POST")
                .withPath("/sample/java")
                .withBody(json)
                .withHeaders(Map.of("Authorization", "Bearer " + token("demo-sub"), "Idempotency-Key", key));
    }

    private String token(String sub) {
        return b64("{\"alg\":\"none\"}") + "." + b64("{\"sub\":\"" + sub + "\"}") + ".";
    }

    private String b64(String value) {
        return Base64.getUrlEncoder().withoutPadding().encodeToString(value.getBytes(StandardCharsets.UTF_8));
    }
}
