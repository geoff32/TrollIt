import { proxyAuth } from "@/lib/auth-proxy";

export async function GET(
  request: Request,
  { params }: { params: Promise<{ trollId: string }> },
) {
  const { trollId } = await params;
  return proxyAuth(request, `script-calls/${encodeURIComponent(trollId)}`);
}
