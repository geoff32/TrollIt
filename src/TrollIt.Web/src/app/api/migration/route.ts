import { proxyMigration } from "@/lib/auth-proxy";

export const POST = (request: Request) => proxyMigration(request);
