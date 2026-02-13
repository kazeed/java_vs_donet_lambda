package com.example.sample;

import com.amazonaws.services.lambda.runtime.events.APIGatewayProxyResponseEvent;

@FunctionalInterface
public interface Middleware {
    APIGatewayProxyResponseEvent invoke(RequestContext context, Next next);

    @FunctionalInterface
    interface Next {
        APIGatewayProxyResponseEvent next(RequestContext context);
    }
}
