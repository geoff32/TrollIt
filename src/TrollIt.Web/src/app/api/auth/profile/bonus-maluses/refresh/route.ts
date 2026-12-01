import { proxyAuth } from "@/lib/auth-proxy";

export const POST = (request: Request) => proxyAuth(request, "profile/bonus-maluses/refresh");
