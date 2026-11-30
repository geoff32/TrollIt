import { redirect } from "next/navigation";
import DashboardHeader from "@/components/dashboard-header";
import DiplomacyPanel from "@/components/diplomacy-panel";
import { getCurrentUser } from "@/lib/current-user";

export default async function DiplomacyPage() {
  const user = await getCurrentUser();
  if (!user) redirect("/connexion");

  return (
    <div className="dashboard-shell">
      <DashboardHeader displayName={user.displayName} activePage="diplomacy" />
      <main className="dashboard-content groups-page-content">
        <div className="welcome-row">
          <div>
            <span className="eyebrow">RELATIONS · ALLIANCES ET CONFLITS</span>
            <h1>Ma diplomatie<span className="welcome-mark">.</span></h1>
            <p className="muted">Consultez la diplomatie de vos guildes et définissez vos propres relations.</p>
          </div>
        </div>
        <DiplomacyPanel />
        <footer className="dashboard-footer">Un outil communautaire indépendant pour les aventuriers de MountyHall.</footer>
      </main>
    </div>
  );
}
