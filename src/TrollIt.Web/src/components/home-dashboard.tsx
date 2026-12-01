"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import type { AuthenticatedUser, TrollProfile } from "@/lib/current-user";
import { formatProfileRetrievedAt } from "@/lib/format-profile";
import DashboardHeader from "@/components/dashboard-header";
import RefreshTrollProfileButton from "@/components/refresh-troll-profile-button";
import TrollDetails from "@/components/troll-details";
import TrollViewMap from "@/components/troll-view-map";
import ScriptCallUsagePanel from "@/components/script-call-usage-panel";

function formatInteger(value: number) {
  return Math.round(value).toString();
}

export default function HomeDashboard({ user, profile }: { user: AuthenticatedUser; profile: TrollProfile | null }) {
  const router = useRouter();
  const maximumHealth = profile
    ? profile.characteristics.maximumHealth.value +
      profile.characteristics.maximumHealth.bonusMalus +
      profile.characteristics.maximumHealth.magicalBonusMalus
    : 0;
  const healthPercentage = profile && maximumHealth > 0
    ? Math.max(0, Math.min(100, (profile.characteristics.currentHealth.value / maximumHealth) * 100))
    : 0;
  const healthTone = healthPercentage >= 100
    ? "full"
    : healthPercentage >= 75
      ? "high"
      : healthPercentage >= 50
        ? "medium"
        : healthPercentage > 25
          ? "medium"
          : "low";

  return (
    <main className="dashboard-shell">
      <DashboardHeader displayName={user.displayName} activePage="home" />
      <section className="dashboard-content">
        <div className="welcome-row">
          <div>
            <span className="eyebrow">TABLEAU DE BORD · TERRES DU MILIEU</span>
            <h1>Salut, {user.displayName}<span className="welcome-mark">.</span></h1>
            <p className="muted">Le Hall vous réserve encore quelques surprises.</p>
          </div>
          <div className="date-chip"><span>✦</span> VOTRE QUARTIER GÉNÉRAL</div>
        </div>
        <div className="dashboard-grid">
          <article className="feature-card">
            <div className="card-kicker"><span className="feature-icon">⌖</span> ESPACE TACTIQUE</div>
            <h2>Votre prochaine décision commence ici.</h2>
            <p>Repérez les trolls, monstres, trésors et autres présences autour de vous sur la vue tactique MountyHall.</p>
            <div className="feature-bottom"><span className="status-dot" /> COMPTE ACTIF <span className="feature-arrow">↗</span></div>
          </article>
          <article className="side-card">
            <span className="eyebrow">VOTRE PROFIL</span>
            <div className="profile-monogram">{user.displayName.slice(0, 1).toUpperCase()}</div>
            <h3>{user.displayName}</h3>
            <p>Troll n° {user.trollNumber}</p>
            <div className="profile-divider" />
            <span className="profile-status"><span className="status-dot" /> Aventurier du Hall</span>
          </article>
        </div>
        {profile ? (
          <section className="troll-profile-card" aria-labelledby="troll-profile-heading">
            <div className="profile-heading">
              <div>
                <span className="eyebrow">PROFIL MOUNTYHALL</span>
                <h2 id="troll-profile-heading">{profile.name}</h2>
                <p className="muted">{profile.race} · Niveau {profile.level}</p>
              </div>
              <div className="profile-heading-actions">
                <RefreshTrollProfileButton onRefreshed={() => router.refresh()} />
                <span className="profile-updated">
                  Dernière mise à jour : {formatProfileRetrievedAt(profile.retrievedAt)}
                </span>
                <span className="profile-coordinate">Position {profile.situation.x}, {profile.situation.y}, {profile.situation.n}</span>
              </div>
            </div>
            <div className="vital-stats">
              <div className="vital-stat">
                <span>POINTS DE VIE</span>
                <strong>
                  <span className={`health-value health-value--${healthTone}`}>
                    {formatInteger(profile.characteristics.currentHealth.value)}
                  </span>{" "}
                  <small>/ {formatInteger(maximumHealth)}</small>
                </strong>
                <div
                  className={`health-bar health-bar--${healthTone}`}
                  role="progressbar"
                  aria-label="Points de vie"
                  aria-valuemin={0}
                  aria-valuemax={Math.max(0, maximumHealth)}
                  aria-valuenow={Math.max(0, Math.min(profile.characteristics.currentHealth.value, maximumHealth))}
                >
                  <span style={{ width: `${healthPercentage}%` }} />
                </div>
              </div>
              <div className="vital-stat">
                <span>FATIGUE</span>
                <strong>{profile.situation.exhaustion.value} <small>{profile.situation.exhaustion.bonusMalus >= 0 ? "+" : ""}{profile.situation.exhaustion.bonusMalus} BM</small></strong>
              </div>
            </div>
            <TrollViewMap />
            <TrollDetails
              characteristics={profile.characteristics}
              skills={profile.skills}
              spells={profile.spells}
              bonusMaluses={profile.bonusMaluses}
              onBonusMalusesRefreshed={() => router.refresh()}
              equipment={profile.equipment}
              equipmentRetrievedAt={profile.equipmentRetrievedAt}
              onEquipmentRefreshed={() => router.refresh()}
              emptyTalentMessage="Aucun talent enregistré."
            />
            <ScriptCallUsagePanel />
          </section>
        ) : (
          <section className="troll-profile-card">
            <span className="eyebrow">PROFIL MOUNTYHALL</span>
            <p className="muted">Aucun profil enregistré pour ce compte.</p>
          </section>
        )}
        <footer className="dashboard-footer">Un outil communautaire indépendant pour les aventuriers de MountyHall.</footer>
      </section>
    </main>
  );
}
