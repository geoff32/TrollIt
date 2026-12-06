import { proxyApi } from "@/lib/auth-proxy";

export async function GET(
  request: Request,
  { params }: { params: Promise<{ trollId: string }> },
) {
  const { trollId } = await params;
  return proxyApi(request, `/api/trolls/scripts/${encodeURIComponent(trollId)}`);
}
