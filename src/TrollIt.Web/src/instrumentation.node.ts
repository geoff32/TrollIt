import { readFileSync } from "node:fs";
import { credentials } from "@grpc/grpc-js";
import { logs } from "@opentelemetry/api-logs";
import { OTLPLogExporter } from "@opentelemetry/exporter-logs-otlp-grpc";
import { OTLPMetricExporter } from "@opentelemetry/exporter-metrics-otlp-grpc";
import { OTLPTraceExporter } from "@opentelemetry/exporter-trace-otlp-grpc";
import { UndiciInstrumentation } from "@opentelemetry/instrumentation-undici";
import {
  detectResources,
  hostDetector,
  osDetector,
  processDetector,
  resourceAttributesEnvDetector,
  serviceNameEnvDetector,
} from "@opentelemetry/resources";
import { BatchLogRecordProcessor, LoggerProvider } from "@opentelemetry/sdk-logs";
import { NodeSDK } from "@opentelemetry/sdk-node";
import { PeriodicExportingMetricReader } from "@opentelemetry/sdk-metrics";

// Exporters without arguments read OTEL_EXPORTER_OTLP_* (endpoint, headers, protocol) injected by Aspire.
// Plaintext endpoints need no credentials; TLS endpoints need the Aspire CA trusted explicitly.
const caPath = process.env.NODE_EXTRA_CA_CERTS;
const isTls = process.env.OTEL_EXPORTER_OTLP_ENDPOINT?.startsWith("https://") ?? false;
const grpcCredentials = isTls && caPath
  ? credentials.createSsl(readFileSync(caPath))
  : undefined;

const resource = detectResources({
  detectors: [resourceAttributesEnvDetector, serviceNameEnvDetector, processDetector, hostDetector, osDetector],
});

// NodeSDK does not register the global LoggerProvider with the installed @opentelemetry/api-logs,
// so logs emitted through logs.getLogger() would be dropped. Register it explicitly.
const loggerProvider = new LoggerProvider({
  resource,
  processors: [
    new BatchLogRecordProcessor({ exporter: new OTLPLogExporter({ credentials: grpcCredentials }) }),
  ],
});
logs.setGlobalLoggerProvider(loggerProvider);

const sdk = new NodeSDK({
  resource,
  // Injects the W3C traceparent into server-side fetch calls so TrollIt.WebApi spans join the Web trace.
  instrumentations: [new UndiciInstrumentation()],
  traceExporter: new OTLPTraceExporter({ credentials: grpcCredentials }),
  metricReaders: [
    new PeriodicExportingMetricReader({
      exporter: new OTLPMetricExporter({ credentials: grpcCredentials }),
    }),
  ],
});

sdk.start();

