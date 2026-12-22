"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import type { SharedGroupProfile } from "@/lib/current-user";
import { formatProfileRetrievedAt } from "@/lib/format-profile";
import TrollDetails from "@/components/troll-details";
import RefreshTrollProfileButton from "@/components/refresh-troll-profile-button";
import ScriptCallUsagePanel from "@/components/script-call-usage-panel";
import TrollViewMap from "@/components/troll-view-map";
import TrollSituationConditions from "@/components/troll-situation-conditions";
import { formatDla, getTurnDurationMinutes } from "@/lib/troll-timing";

async function responseError(response: Response) {
  const result = await response.json().catch(() => null);
  return result?.message ?? "Une erreur est survenue. Veuillez réessayer.";
}

function getHealthTone(healthPercentage: number) {
  if (healthPercentage >= 100) return "full";
  if (healthPercentage >= 75) return "high";
  if (healthPercentage >= 50) return "medium";
  return "low";
}

async function fetchSharedProfile(trollId: string) {
  if (!/^\d+$/.test(trollId) || !Number.isSafeInteger(Number(trollId))) {
    throw new Error("Le numéro de troll demandé est invalide.");
  }

  const response = await fetch(`/api/groups/shared-trolls/${Number(trollId)}`, { cache: "no-store" });
  if (response.status === 404) {
    throw new Error("Ce troll ne partage plus son profil avec vos groupes.");
  }
  if (!response.ok) throw new Error(await responseError(response));
  return (await response.json()) as SharedGroupProfile;
}

function withProfileUpdate(patch: Partial<SharedGroupProfile>) {
  return (current: SharedGroupProfile | null) => current ? { ...current, ...patch } : current;
}

function getSharedProfileStats(profile: SharedGroupProfile) {
  const currentHealth = profile.characteristics.currentHealth;
  const maximumHealth = profile.characteristics.maximumHealth;
  const currentHealthTotal = currentHealth.value + currentHealth.bonusMalus + currentHealth.magicalBonusMalus;
  const maximumHealthTotal = maximumHealth.value + maximumHealth.bonusMalus + maximumHealth.magicalBonusMalus;
  const healthPercentage = maximumHealthTotal > 0
    ? Math.max(0, Math.min(100, (currentHealthTotal / maximumHealthTotal) * 100))
    : 0;
  const turnDurationMinutes = getTurnDurationMinutes(profile.characteristics);
  const estimatedNextDla = profile.dla + turnDurationMinutes * 60;
  const hasEstimatedNextDla = Number.isFinite(profile.dla) && profile.dla > 0 &&
    Number.isFinite(turnDurationMinutes) && Number.isFinite(estimatedNextDla);

  return {
    currentHealthTotal,
    maximumHealthTotal,
    healthPercentage,
    healthTone: getHealthTone(healthPercentage),
    actionAvailable: profile.actionPoints > 0 ||
      (Number.isFinite(profile.dla) && profile.dla > 0 && profile.dla * 1000 <= Date.now()),
    dlaLabel: Number.isFinite(profile.dla) && profile.dla > 0 ? formatDla(profile.dla) : "Indisponible",
    nextDlaLabel: hasEstimatedNextDla ? formatDla(estimatedNextDla) : "Indisponible",
    concentration: Math.max(0, Math.min(100,
      profile.characteristics.concentration.value +
      profile.characteristics.concentration.bonusMalus +
      profile.characteristics.concentration.magicalBonusMalus)),
  };
}

export default function SharedTrollProfile({ trollId }: Readonly<{ trollId: string }>) {
  const [profile, setProfile] = useState<SharedGroupProfile | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;

    async function loadProfile() {
      setLoading(true);
      setError("");
      try {
        const matchingProfile = await fetchSharedProfile(trollId);

        if (active) setProfile(matchingProfile);
      } catch (loadError) {
        if (active) {
          setError(loadError instanceof Error ? loadError.message : "Impossible de charger ce profil.");
        }
      } finally {
        if (active) setLoading(false);
      }
    }

    void loadProfile();
    return () => {
      active = false;
    };
  }, [reloadKey, trollId]);

  if (loading) {
    return <p className="muted" role="status">Chargement du profil…</p>;
  }
  if (error || !profile) {
    return (
      <section className="troll-profile-card">
        <p className="form-error" role="alert">{error || "Ce profil est indisponible."}</p>
        <Link className="shared-troll-detail-link" href="/share">Retour aux partages</Link>
      </section>
    );
  }

  const {
    currentHealthTotal,
    maximumHealthTotal,
    healthPercentage,
    healthTone,
    actionAvailable,
    dlaLabel,
    nextDlaLabel,
    concentration,
  } = getSharedProfileStats(profile);

  return (
    <section className="troll-profile-card" aria-labelledby="shared-troll-profile-heading">
      <div className="profile-heading">
        <div>
          <span className="eyebrow">PROFIL MOUNTYHALL PARTAGÉ</span>
          <h2 id="shared-troll-profile-heading">{profile.name}</h2>
          <p className="muted">{profile.race} · Niveau {profile.level} · Troll n° {profile.trollId}</p>
        </div>
        <div className="profile-heading-actions">
          <span className="profile-coordinate">
            Position {profile.position.x}, {profile.position.y}, {profile.position.n}
          </span>
        </div>
      </div>

      <ScriptCallUsagePanel trollId={profile.trollId} />
      <details className="profile-section profile-section-details" open>
        <summary className="profile-section-summary">
          <span className="eyebrow">PROFIL · SITUATION</span>
          <span className="muted profile-section-description">Santé, fatigue, concentration, points d’action et fin de DLA.</span>
          <div
            className="profile-section-meta"
            onClick={(event) => event.stopPropagation()}
            onKeyDown={(event) => event.stopPropagation()}
          >
            <div className="profile-situation-actions">
              <TrollSituationConditions situation={profile.situation} />
              <RefreshTrollProfileButton
                trollId={profile.trollId}
                onRefreshed={() => setReloadKey((key) => key + 1)}
              />
            </div>
            <span className="profile-updated">
              Dernière mise à jour : {formatProfileRetrievedAt(profile.retrievedAt)}
            </span>
          </div>
        </summary>
        <div className="vital-stats shared-troll-vitals">
          <div className="vital-stat">
            <span>POINTS DE VIE</span>
            <strong>
              <span className={`health-value health-value--${healthTone}`}>{Math.round(currentHealthTotal)}</span>
              <small> / {Math.round(maximumHealthTotal)}</small>
            </strong>
            <div
              className={`health-bar health-bar--${healthTone}`}
              role="progressbar"
              aria-label="Points de vie"
              aria-valuemin={0}
              aria-valuemax={Math.max(0, maximumHealthTotal)}
              aria-valuenow={Math.max(0, Math.min(currentHealthTotal, maximumHealthTotal))}
            >
              <span style={{ width: `${healthPercentage}%` }} />
            </div>
          </div>
          <div className={`vital-stat${actionAvailable ? " vital-stat--action-available" : ""}`}>
            <span>POINTS D’ACTION · FIN DE DLA</span>
            <div className="vital-stat-action-row">
              <strong>{profile.actionPoints} <small>PA</small></strong>
              <strong className="vital-stat-dla">
                <small>Fin de DLA </small>
                {dlaLabel}
                <br />
                <small>
                  Prochaine DLA estimée : {nextDlaLabel}
                </small>
              </strong>
            </div>
            {actionAvailable && <span className="vital-stat-status">PA DISPONIBLES</span>}
          </div>
          <div className="vital-stat">
            <span>CONCENTRATION</span>
            <strong>{Math.round(concentration)}<small> %</small></strong>
          </div>
          <div className="vital-stat">
            <span>FATIGUE</span>
            <strong>
              {profile.exhaustion.value}
              <small>{profile.exhaustion.bonusMalus >= 0 ? "+" : ""}{profile.exhaustion.bonusMalus}</small>
            </strong>
          </div>
        </div>
        <TrollDetails
          characteristics={profile.characteristics}
          skills={[]}
          spells={[]}
          flies={[]}
          bonusMaluses={[]}
          equipment={[]}
          includeHealthCharacteristics
          includeCharacteristics
          wrapCharacteristics={false}
          includeTalents={false}
          includeEquipment={false}
          includeFlies={false}
          includeBonusMaluses={false}
        />
      </details>

      <TrollViewMap
        viewUrl={`/api/trolls/view/shared/${profile.trollId}`}
        refreshUrl={`/api/trolls/view/shared/${profile.trollId}/refresh`}
        heading={`Vue de ${profile.name}`}
      />

      <TrollDetails
        characteristics={profile.characteristics}
        skills={profile.skills}
        spells={profile.spells}
        flies={profile.flies}
        fliesRetrievedAt={profile.fliesRetrievedAt}
        fliesTrollId={profile.trollId}
        onFliesRefreshed={(flies, fliesRetrievedAt) => setProfile(withProfileUpdate({ flies, fliesRetrievedAt }))}
        bonusMaluses={profile.bonusMaluses}
        bonusMalusTrollId={profile.trollId}
        onBonusMalusesRefreshed={(bonusMaluses) => setProfile(withProfileUpdate({ bonusMaluses }))}
        equipment={profile.equipment}
        equipmentRetrievedAt={profile.equipmentRetrievedAt}
        profileRetrievedAt={profile.retrievedAt}
        equipmentTrollId={profile.trollId}
        onEquipmentRefreshed={(equipment, equipmentRetrievedAt) => setProfile(withProfileUpdate({ equipment, equipmentRetrievedAt }))}
        includeCharacteristics={false}
        includeTalents={false}
        emptyTalentMessage="Aucun talent partagé."
      />

      <nav className="shared-troll-back-links" aria-label="Navigation des profils partagés">
        <Link href="/share">Retour aux partages</Link>
        <Link href="/groups">Voir les groupes</Link>
      </nav>
    </section>
  );
}
