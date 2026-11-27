"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import type { AuthenticatedUser } from "@/lib/current-user";

export default function HomeDashboard({ user }: { user: AuthenticatedUser }) {
  const router = useRouter();
  const [loggingOut, setLoggingOut] = useState(false);
  const [error, setError] = useState("");

  async function logout() {
    setLoggingOut(true);
    setError("");
    try {
      const response = await fetch("/api/auth/logout", { method: "POST" });
      if (!response.ok) throw new Error("La déconnexion a échoué.");
      router.replace("/connexion");
      router.refresh();
    } catch {
      setError("La déconnexion a échoué. Veuillez réessayer.");
    } finally {
      setLoggingOut(false);
    }
  }

  return (
    <main className="dashboard-shell">
      <header className="topbar">
        <a className="brand" href="/"><span className="brand-mark">T</span><span>Troll<span className="brand-light">It</span></span></a>
        <div className="topbar-right">
          <span className="online-label"><span className="status-dot" /> ESPACE PERSONNEL</span>
          <span className="avatar">{user.displayName.slice(0, 1).toUpperCase()}</span>
          <button className="quiet-button" onClick={logout} disabled={loggingOut}>{loggingOut ? "Déconnexion…" : "Quitter"}</button>
        </div>
      </header>
      <section className="dashboard-content">
        <div className="welcome-row">
          <div>
            <span className="eyebrow">TABLEAU DE BORD · TERRES DU MILIEU</span>
            <h1>Salut, {user.displayName}<span className="welcome-mark">.</span></h1>
            <p className="muted">Le Hall vous réserve encore quelques surprises.</p>
          </div>
          <div className="date-chip"><span>✦</span> VOTRE QUARTIER GÉNÉRAL</div>
        </div>
        {error && <p className="form-error" role="alert">{error}</p>}
        <div className="dashboard-grid">
          <article className="feature-card">
            <div className="card-kicker"><span className="feature-icon">⌖</span> ESPACE TACTIQUE</div>
            <h2>Votre prochaine décision commence ici.</h2>
            <p>Votre compte est prêt. Le tableau tactique et les outils d’analyse de MountyHall prendront bientôt leur place dans votre quartier général.</p>
            <div className="feature-bottom"><span className="status-dot" /> COMPTE ACTIF <span className="feature-arrow">↗</span></div>
          </article>
          <article className="side-card">
            <span className="eyebrow">VOTRE PROFIL</span>
            <div className="profile-monogram">{user.displayName.slice(0, 1).toUpperCase()}</div>
            <h3>{user.displayName}</h3>
            <p>{user.email}</p>
            <div className="profile-divider" />
            <span className="profile-status"><span className="status-dot" /> Aventurier du Hall</span>
          </article>
        </div>
        <footer className="dashboard-footer">Un outil communautaire indépendant pour les aventuriers de MountyHall.</footer>
      </section>
    </main>
  );
}
