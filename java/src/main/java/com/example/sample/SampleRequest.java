package com.example.sample;

import com.fasterxml.jackson.annotation.JsonProperty;
import java.time.OffsetDateTime;
import java.util.UUID;

public record SampleRequest(
        @JsonProperty("id") UUID id,
        @JsonProperty("period_start") OffsetDateTime periodStart,
        @JsonProperty("period_end") OffsetDateTime periodEnd,
        @JsonProperty("report_name") String reportName) {
}
