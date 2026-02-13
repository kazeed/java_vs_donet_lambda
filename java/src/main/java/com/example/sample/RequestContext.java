package com.example.sample;

import com.amazonaws.services.lambda.runtime.events.APIGatewayProxyRequestEvent;

public class RequestContext {
    public APIGatewayProxyRequestEvent request;
    public SampleRequest body;
    public String sub;
}
