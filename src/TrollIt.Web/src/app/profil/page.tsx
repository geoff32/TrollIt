import { redirect } from "next/navigation";
import AccountSecurityPanel from "@/components/account-security-panel";
import DashboardHeader from "@/components/dashboard-header";
import ScriptCallUsagePanel from "@/components/script-call-usage-panel";
import { getCurrentUser } from "@/lib/current-user";

export default async function ProfileAdministrationPage() {
  const user = await getCurrentUser();
  if (!user) redirect("/connexion");

  return (
    <div className="dashboard-shell">
      <DashboardHeader displayName={user.displayName} activePage="profile" />
      <main className="dashboard-content groups-page-content">
        <div className="welcome-row">
          <div>
            <span className="eyebrow">ESPACE PERSONNEL · PROFIL</span>
            <h1>Administration du profil<span className="welcome-mark">.</span></h1>
            <p className="muted">
              Consultez vos appels aux scripts publics et choisissez des limites plus basses.
            </p>
          </div>
        </div>
        <section className="troll-profile-card">
          <span className="eyebrow">TROLL N° {user.trollNumber}</span>
          <ScriptCallUsagePanel editable />
        </section>
        <section className="troll-profile-card">
          <AccountSecurityPanel />
        </section>
        <footer className="dashboard-footer">Un outil communautaire indépendant pour les aventuriers de MountyHall.</footer>
      </main>
    </div>
  );
}
