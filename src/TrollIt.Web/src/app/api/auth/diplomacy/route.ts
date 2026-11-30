import { proxyAuth } from "@/lib/auth-proxy";

export const GET = (request: Request) => proxyAuth(request, "diplomacy");
export const PUT = (request: Request) => proxyAuth(request, "diplomacy");
