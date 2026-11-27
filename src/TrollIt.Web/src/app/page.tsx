import { redirect } from "next/navigation";
import { getCurrentUser } from "@/lib/current-user";
import HomeDashboard from "@/components/home-dashboard";

export default async function HomePage() {
  const user = await getCurrentUser();
  if (!user) redirect("/connexion");
  return <HomeDashboard user={user} />;
}
