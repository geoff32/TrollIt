import { context, metrics, SpanStatusCode, trace } from "@opentelemetry/api";
import { logs, SeverityNumber } from "@opentelemetry/api-logs";

const meter = metrics.getMeter("trollit-web");
const logger = logs.getLogger("trollit-web");
const tracer = trace.getTracer("trollit-web");

const proxyRequests = meter.createCounter("trollit.auth.proxy.requests", {
  description: "Authentication requests forwarded by the Next.js server",
});
const proxyDuration = meter.createHistogram("trollit.auth.proxy.duration", {
  description: "Duration of authentication requests forwarded by Next.js",
  unit: "ms",
});

function getAuthProxySeverity(statusCode: number) {
  if (statusCode >= 500) {
    return { severityNumber: SeverityNumber.ERROR, severityText: "ERROR" };
  }
  if (statusCode >= 400) {
    return { severityNumber: SeverityNumber.WARN, severityText: "WARN" };
  }
  return { severityNumber: SeverityNumber.INFO, severityText: "INFO" };
}

export function recordAuthProxyRequest(
  action: string,
  statusCode: number,
  durationMs: number,
) {
  const attributes = {
    "trollit.auth.action": action,
    "http.response.status_code": statusCode,
  };
  const { severityNumber, severityText } = getAuthProxySeverity(statusCode);

  proxyRequests.add(1, attributes);
  proxyDuration.record(durationMs, attributes);
  logger.emit({
    eventName: "trollit.auth.proxy.request",
    severityNumber,
    severityText,
    body: "Authentication proxy request completed",
    attributes: { ...attributes, "http.server.duration": durationMs },
    context: context.active(),
  });
}

export function recordAuthProxyException(action: string, durationMs: number) {
  const span = trace.getActiveSpan();
  span?.recordException(new Error(`Authentication proxy request failed: ${action}`));
  span?.setStatus({
    code: SpanStatusCode.ERROR,
    message: "Authentication proxy request failed",
  });
  recordAuthProxyRequest(action, 502, durationMs);
}
