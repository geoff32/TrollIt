import { proxyAuth } from "@/lib/auth-proxy";

export async function POST(
  request: Request,
  { params }: { params: Promise<{ trollId: string }> },
) {
  const { trollId } = await params;
  if (!/^\d+$/.test(trollId)) {
    return Response.json({ message: "Le numéro de troll demandé est invalide." }, { status: 400 });
  }
  return proxyAuth(request, `view/shared/${encodeURIComponent(trollId)}/refresh`);
}
