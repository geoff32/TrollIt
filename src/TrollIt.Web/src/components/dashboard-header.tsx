"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import Link from "next/link";

export default function DashboardHeader({
  displayName,
  activePage,
}: Readonly<{
  displayName: string;
  activePage: "home" | "groups" | "sharing" | "diplomacy" | "profile" | "help";
}>) {
  const router = useRouter();
  const [loggingOut, setLoggingOut] = useState(false);
  const [error, setError] = useState("");
  const [menuOpen, setMenuOpen] = useState(false);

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
    <header className="topbar">
      <Link className="brand" href="/">
        <img className="brand-icon" src="/icon.svg" alt="" width={34} height={34} />
        <span>Troll<span className="brand-light">It</span></span>
      </Link>
      <nav id="main-navigation" className={`main-navigation${menuOpen ? " is-open" : ""}`} aria-label="Navigation principale">
        <Link href="/" aria-current={activePage === "home" ? "page" : undefined} onClick={() => setMenuOpen(false)}>Accueil</Link>
        <Link href="/groups" aria-current={activePage === "groups" ? "page" : undefined} onClick={() => setMenuOpen(false)}>Groupes</Link>
        <Link href="/diplomacy" aria-current={activePage === "diplomacy" ? "page" : undefined} onClick={() => setMenuOpen(false)}>Diplomatie</Link>
        <Link href="/share" aria-current={activePage === "sharing" ? "page" : undefined} onClick={() => setMenuOpen(false)}>Partages</Link>
        <Link href="/profil" aria-current={activePage === "profile" ? "page" : undefined} onClick={() => setMenuOpen(false)}>Profil</Link>
        <Link href="/aide" aria-current={activePage === "help" ? "page" : undefined} onClick={() => setMenuOpen(false)}>Aide</Link>
      </nav>
      <div className="topbar-right">
        <button
          className="mobile-menu-toggle"
          type="button"
          aria-label={menuOpen ? "Fermer le menu" : "Ouvrir le menu"}
          aria-controls="main-navigation"
          aria-expanded={menuOpen}
          onClick={() => setMenuOpen((open) => !open)}
        >
          <span />
          <span />
          <span />
        </button>
        <span className="online-label"><span className="status-dot" /> ESPACE PERSONNEL</span>
        <span className="avatar" aria-label={`Compte de ${displayName}`}>{displayName.slice(0, 1).toUpperCase()}</span>
        {error && <span className="header-error" role="alert">{error}</span>}
        <button className="quiet-button" onClick={logout} disabled={loggingOut}>
          {loggingOut ? "Déconnexion…" : "Quitter"}
        </button>
      </div>
    </header>
  );
}
