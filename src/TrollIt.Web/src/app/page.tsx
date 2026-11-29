import { redirect } from "next/navigation";
import { getCurrentTrollProfile, getCurrentUser } from "@/lib/current-user";
import HomeDashboard from "@/components/home-dashboard";

export default async function HomePage() {
  const user = await getCurrentUser();
  if (!user) redirect("/connexion");
  const profile = await getCurrentTrollProfile();
  return <HomeDashboard user={user} profile={profile} />;
}
