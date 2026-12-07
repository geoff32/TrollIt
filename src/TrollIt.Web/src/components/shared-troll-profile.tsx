"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import type { SharedGroupProfile, TrollGroup } from "@/lib/current-user";
import { formatProfileRetrievedAt } from "@/lib/format-profile";
import { readJson } from "@/lib/read-json";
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

export default function SharedTrollProfile({ trollId }: { trollId: string }) {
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
        if (!/^\d+$/.test(trollId) || !Number.isSafeInteger(Number(trollId))) {
          throw new Error("Le numéro de troll demandé est invalide.");
        }

        const groupsResponse = await fetch("/api/groups", { cache: "no-store" });
        if (!groupsResponse.ok) throw new Error(await responseError(groupsResponse));
        const groups = await readJson<TrollGroup[]>(groupsResponse, []);
        const profilesByGroup = await Promise.all(groups.map(async (group) => {
          const response = await fetch(`/api/groups/${group.id}/profiles`, { cache: "no-store" });
          if (!response.ok) throw new Error(await responseError(response));
          return readJson<SharedGroupProfile[]>(response, []);
        }));
        const matchingProfile = profilesByGroup.flat().find((candidate) =>
          candidate.trollId === Number(trollId),
        );

        if (!matchingProfile) {
          throw new Error("Ce troll ne partage plus son profil avec vos groupes.");
        }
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

  const currentHealth = profile.characteristics.currentHealth;
  const maximumHealth = profile.characteristics.maximumHealth;
  const currentHealthTotal = currentHealth.value + currentHealth.bonusMalus + currentHealth.magicalBonusMalus;
  const maximumHealthTotal = maximumHealth.value + maximumHealth.bonusMalus + maximumHealth.magicalBonusMalus;
  const healthPercentage = maximumHealthTotal > 0
    ? Math.max(0, Math.min(100, (currentHealthTotal / maximumHealthTotal) * 100))
    : 0;
  const healthTone = healthPercentage >= 100
    ? "full"
    : healthPercentage >= 75
      ? "high"
      : healthPercentage >= 50
        ? "medium"
        : "low";
  const actionAvailable = profile.actionPoints > 0 ||
    (Number.isFinite(profile.dla) && profile.dla > 0 && profile.dla * 1000 <= Date.now());
  const turnDurationMinutes = getTurnDurationMinutes(profile.characteristics);
  const estimatedNextDla = profile.dla + turnDurationMinutes * 60;
  const hasEstimatedNextDla = Number.isFinite(profile.dla) && profile.dla > 0 &&
    Number.isFinite(turnDurationMinutes) && Number.isFinite(estimatedNextDla);
  const concentration = Math.max(0, Math.min(100,
    profile.characteristics.concentration.value +
    profile.characteristics.concentration.bonusMalus +
    profile.characteristics.concentration.magicalBonusMalus));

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
          <div className="profile-section-meta" onClick={(event) => event.stopPropagation()}>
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
                {Number.isFinite(profile.dla) && profile.dla > 0
                  ? formatDla(profile.dla)
                  : "Indisponible"}
                <br />
                <small>
                  Prochaine DLA estimée : {hasEstimatedNextDla
                    ? formatDla(estimatedNextDla)
                    : "Indisponible"}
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
        onFliesRefreshed={(flies, fliesRetrievedAt) => setProfile((current) =>
          current ? { ...current, flies, fliesRetrievedAt } : current,
        )}
        bonusMaluses={profile.bonusMaluses}
        bonusMalusTrollId={profile.trollId}
        onBonusMalusesRefreshed={(bonusMaluses) => setProfile((current) =>
          current ? { ...current, bonusMaluses } : current,
        )}
        equipment={profile.equipment}
        equipmentRetrievedAt={profile.equipmentRetrievedAt}
        profileRetrievedAt={profile.retrievedAt}
        equipmentTrollId={profile.trollId}
        onEquipmentRefreshed={(equipment, equipmentRetrievedAt) => setProfile((current) =>
          current ? { ...current, equipment, equipmentRetrievedAt } : current,
        )}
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
