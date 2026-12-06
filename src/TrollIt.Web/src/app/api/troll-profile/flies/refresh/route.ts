import { proxyApi } from "@/lib/auth-proxy";

export const POST = (request: Request) => proxyApi(request, "/api/trolls/profile/flies/refresh");
