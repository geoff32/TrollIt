import { proxyApi } from "@/lib/auth-proxy";

export const GET = (request: Request) => proxyApi(request, "/api/trolls/scripts");
export const PUT = (request: Request) => proxyApi(request, "/api/trolls/scripts");
