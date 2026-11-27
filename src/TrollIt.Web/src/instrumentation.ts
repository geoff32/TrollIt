import { OTLPLogExporter } from "@opentelemetry/exporter-logs-otlp-grpc";
import { OTLPMetricExporter } from "@opentelemetry/exporter-metrics-otlp-grpc";
import { OTLPTraceExporter } from "@opentelemetry/exporter-trace-otlp-grpc";
import { BatchLogRecordProcessor } from "@opentelemetry/sdk-logs";
import { PeriodicExportingMetricReader } from "@opentelemetry/sdk-metrics";
import { registerOTel } from "@vercel/otel";

const endpoint = process.env.OTEL_EXPORTER_OTLP_ENDPOINT;
const aspireGrpcEndpoint =
  process.env.OTEL_EXPORTER_OTLP_PROTOCOL === "grpc" ? endpoint : undefined;

export function register() {
  registerOTel({
    serviceName: "trollit-web",
    traceExporter: aspireGrpcEndpoint
      ? new OTLPTraceExporter({ url: aspireGrpcEndpoint })
      : "auto",
    metricReaders: aspireGrpcEndpoint
      ? [
          new PeriodicExportingMetricReader({
            exporter: new OTLPMetricExporter({ url: aspireGrpcEndpoint }),
            exportIntervalMillis: 5_000,
          }),
        ]
      : undefined,
    logRecordProcessors: aspireGrpcEndpoint
      ? [
          new BatchLogRecordProcessor({
            exporter: new OTLPLogExporter({ url: aspireGrpcEndpoint }),
          }),
        ]
      : undefined,
    instrumentationConfig: {
      fetch: {
        propagateContextUrls: [
          process.env.TROLLIT_API_URL ?? "http://localhost:5093",
        ],
      },
    },
  });
}
