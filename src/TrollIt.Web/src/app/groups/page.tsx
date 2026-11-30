import { redirect } from "next/navigation";
import DashboardHeader from "@/components/dashboard-header";
import GroupSharingPanel from "@/components/group-sharing-panel";
import { getCurrentUser } from "@/lib/current-user";

export default async function GroupsPage() {
  const user = await getCurrentUser();
  if (!user) redirect("/connexion");

  return (
    <div className="dashboard-shell">
      <DashboardHeader displayName={user.displayName} activePage="groups" />
      <main className="dashboard-content groups-page-content">
        <div className="welcome-row">
          <div>
            <span className="eyebrow">COMMUNAUTÉ · PARTAGE ENTRE MEMBRES</span>
            <h1>Gérer mes groupes<span className="welcome-mark">.</span></h1>
            <p className="muted">Créez un groupe, rejoignez vos alliés et gérez les accès à vos profils.</p>
          </div>
        </div>
        <GroupSharingPanel userId={user.id} />
        <footer className="dashboard-footer">Un outil communautaire indépendant pour les aventuriers de MountyHall.</footer>
      </main>
    </div>
  );
}
