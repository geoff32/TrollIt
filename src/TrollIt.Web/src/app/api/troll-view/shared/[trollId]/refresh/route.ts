import { proxyApi } from "@/lib/auth-proxy";

export async function POST(
  request: Request,
  { params }: { params: Promise<{ trollId: string }> },
) {
  const { trollId } = await params;
  if (!/^\d+$/.test(trollId)) {
    return Response.json({ message: "Le numéro de troll demandé est invalide." }, { status: 400 });
  }
  return proxyApi(request, `/api/trolls/view/shared/${encodeURIComponent(trollId)}/refresh`);
}
