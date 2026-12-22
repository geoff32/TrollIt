import { redirect } from "next/navigation";
import DashboardHeader from "@/components/dashboard-header";
import SharedTrollProfile from "@/components/shared-troll-profile";
import { getCurrentUser } from "@/lib/current-user";

export default async function SharedTrollPage({
  params,
}: Readonly<{
  params: Promise<{ trollId: string }>;
}>) {
  const user = await getCurrentUser();
  if (!user) redirect("/connexion");
  const { trollId } = await params;

  return (
    <div className="dashboard-shell">
      <DashboardHeader displayName={user.displayName} activePage="sharing" />
      <main className="dashboard-content groups-page-content">
        <div className="welcome-row">
          <div>
            <span className="eyebrow">COMMUNAUTÉ · PROFIL PARTAGÉ</span>
            <h1>Détail du troll<span className="welcome-mark">.</span></h1>
            <p className="muted">Consultez les informations partagées par ce membre de vos groupes.</p>
          </div>
        </div>
        <SharedTrollProfile trollId={trollId} />
        <footer className="dashboard-footer">Un outil communautaire indépendant pour les aventuriers de MountyHall.</footer>
      </main>
    </div>
  );
}
