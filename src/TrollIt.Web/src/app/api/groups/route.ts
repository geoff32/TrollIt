import { proxyGroups } from "@/lib/auth-proxy";

export const GET = (request: Request) => proxyGroups(request, []);
export const POST = (request: Request) => proxyGroups(request, []);
