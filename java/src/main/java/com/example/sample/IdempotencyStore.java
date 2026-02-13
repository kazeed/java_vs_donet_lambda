package com.example.sample;

import com.amazonaws.services.lambda.runtime.events.APIGatewayProxyResponseEvent;
import java.util.concurrent.ConcurrentHashMap;

public class IdempotencyStore {
    private final ConcurrentHashMap<String, APIGatewayProxyResponseEvent> store = new ConcurrentHashMap<>();

    public APIGatewayProxyResponseEvent get(String key) {
        return store.get(key);
    }

    public void set(String key, APIGatewayProxyResponseEvent value) {
        store.putIfAbsent(key, value);
    }
}
