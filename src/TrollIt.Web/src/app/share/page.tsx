import { redirect } from "next/navigation";
import DashboardHeader from "@/components/dashboard-header";
import SharedTrollsPanel from "@/components/shared-trolls-panel";
import { getCurrentTrollProfile, getCurrentUser } from "@/lib/current-user";

export default async function SharingPage() {
  const user = await getCurrentUser();
  if (!user) redirect("/connexion");
  const ownProfile = await getCurrentTrollProfile();

  return (
    <div className="dashboard-shell">
      <DashboardHeader displayName={user.displayName} activePage="sharing" />
      <main className="dashboard-content groups-page-content">
        <div className="welcome-row">
          <div>
            <span className="eyebrow">COMMUNAUTÉ · PROFILS PARTAGÉS AVEC VOUS</span>
            <h1>Profils partagés<span className="welcome-mark">.</span></h1>
            <p className="muted">Consultez les profils des trolls qui les partagent avec vous, tous groupes confondus.</p>
          </div>
        </div>
        <SharedTrollsPanel userId={user.id} trollNumber={user.trollNumber} ownProfile={ownProfile} />
        <footer className="dashboard-footer">Un outil communautaire indépendant pour les aventuriers de MountyHall.</footer>
      </main>
    </div>
  );
}
