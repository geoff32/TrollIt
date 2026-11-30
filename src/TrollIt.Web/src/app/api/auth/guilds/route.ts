import { proxyAuth } from "@/lib/auth-proxy";

export const GET = (request: Request) => proxyAuth(request, "guilds");
