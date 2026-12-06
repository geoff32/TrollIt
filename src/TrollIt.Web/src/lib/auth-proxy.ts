import {
  recordAuthProxyException,
  recordAuthProxyRequest,
} from "@/lib/telemetry";

const apiBaseUrl = process.env.TROLLIT_API_URL ?? "http://localhost:5093";

type AuthAction =
  | "register"
  | "migration"
  | "login"
  | "reset-password"
  | "password"
  | "restricted-password"
  | "me"
  | "logout";

export function proxyAuth(request: Request, action: AuthAction) {
  const extraHeaders = new Headers();
  if (action === "migration") {
    const migrationKey = request.headers.get("x-trollit-migration-key");
    if (migrationKey) extraHeaders.set("x-trollit-migration-key", migrationKey);
  }
  return forwardToApi(request, `/api/auth/${action}`, action, extraHeaders);
}

export function proxyApi(request: Request, upstreamPath: string) {
  return forwardToApi(request, upstreamPath, upstreamPath);
}

async function forwardToApi(
  request: Request,
  upstreamPath: string,
  telemetryLabel: string,
  extraHeaders: Headers = new Headers(),
) {
  const startedAt = performance.now();
  const headers = new Headers(extraHeaders);
  const cookie = request.headers.get("cookie");
  if (cookie) headers.set("cookie", cookie);

  let body: string | undefined;
  if (request.method !== "GET") {
    body = await request.text();
    headers.set("content-type", request.headers.get("content-type") ?? "application/json");
  }

  let upstream: Response;
  try {
    upstream = await fetch(`${apiBaseUrl}${upstreamPath}`, {
      method: request.method,
      headers,
      body,
      cache: "no-store",
      redirect: "manual",
      signal: AbortSignal.timeout(15_000),
    });
  } catch (error) {
    if (error instanceof DOMException && error.name === "TimeoutError") {
      recordAuthProxyRequest(telemetryLabel, 504, performance.now() - startedAt);
      return Response.json(
        { message: "Le service met trop de temps à répondre. Veuillez réessayer." },
        { status: 504 },
      );
    }
    recordAuthProxyException(telemetryLabel, performance.now() - startedAt);
    throw error;
  }
  recordAuthProxyRequest(telemetryLabel, upstream.status, performance.now() - startedAt);
  const responseHeaders = new Headers();
  const contentType = upstream.headers.get("content-type");
  if (contentType) responseHeaders.set("content-type", contentType);
  for (const value of upstream.headers.getSetCookie()) {
    responseHeaders.append("set-cookie", value);
  }

  return new Response(upstream.body, {
    status: upstream.status,
    headers: responseHeaders,
  });
}

export async function proxyGroups(request: Request, path: string[]) {
  const headers = new Headers();
  const cookie = request.headers.get("cookie");
  if (cookie) headers.set("cookie", cookie);

  let body: string | undefined;
  if (request.method !== "GET") {
    body = await request.text();
    headers.set("content-type", request.headers.get("content-type") ?? "application/json");
  }

  let upstream: Response;
  try {
    upstream = await fetch(`${apiBaseUrl}/api/groups/${path.map(encodeURIComponent).join("/")}`, {
      method: request.method,
      headers,
      body,
      cache: "no-store",
      redirect: "manual",
      signal: AbortSignal.timeout(15_000),
    });
  } catch (error) {
    if (error instanceof DOMException && error.name === "TimeoutError") {
      return Response.json(
        { message: "Le service met trop de temps à répondre. Veuillez réessayer." },
        { status: 504 },
      );
    }
    throw error;
  }

  const responseHeaders = new Headers();
  const contentType = upstream.headers.get("content-type");
  if (contentType) responseHeaders.set("content-type", contentType);
  return new Response(upstream.body, { status: upstream.status, headers: responseHeaders });
}
