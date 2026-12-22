import { redirect } from "next/navigation";
import GroupInvitationAcceptance from "@/components/group-invitation-acceptance";
import { getCurrentUser } from "@/lib/current-user";

export default async function GroupInvitationPage({
  searchParams,
}: Readonly<{
  searchParams: Promise<{ code?: string }>;
}>) {
  const [{ code }, user] = await Promise.all([searchParams, getCurrentUser()]);
  if (!code) redirect("/groups");
  if (!user) {
    const returnTo = `/groups/invitation?code=${encodeURIComponent(code)}`;
    redirect(`/connexion?returnTo=${encodeURIComponent(returnTo)}`);
  }

  return <GroupInvitationAcceptance code={code} displayName={user.displayName} />;
}
