"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import type {
  SharedGroupProfile,
  TrollGroup,
  TrollGroupFavorite,
  TrollHuntingGroup,
} from "@/lib/current-user";
import { formatProfileRetrievedAt } from "@/lib/format-profile";
import RefreshTrollProfileButton from "@/components/refresh-troll-profile-button";

interface SharedTroll {
  userId: string;
  trollId: number;
  name: string;
  race: string;
  shortRaceName: string;
  level: number;
  actionPoints: number;
  dla: number;
  retrievedAt: string;
  turnDurationMinutes: number;
  position?: SharedGroupProfile["position"];
  currentHealth: number;
  maximumHealth: number;
  groups: string[];
  groupIds: string[];
}

async function responseError(response: Response) {
  const result = await response.json().catch(() => null);
  return result?.message ?? "Une erreur est survenue. Veuillez réessayer.";
}

function normalizeDurationInput(value: string, maximum: number) {
  if (value === "") return "";
  const duration = Number(value);
  return Number.isFinite(duration)
    ? String(Math.min(maximum, Math.max(0, Math.floor(duration))))
    : "";
}

export default function SharedTrollsPanel({
  userId,
  trollNumber,
}: {
  userId: string;
  trollNumber: string;
}) {
  const [trolls, setTrolls] = useState<SharedTroll[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [sharingGroups, setSharingGroups] = useState<TrollGroup[]>([]);
  const [huntingGroups, setHuntingGroups] = useState<TrollHuntingGroup[]>([]);
  const [selectedGroupFilter, setSelectedGroupFilter] = useState<string | null>(null);
  const [trollNumberSearch, setTrollNumberSearch] = useState("");
  const [raceSearch, setRaceSearch] = useState("");
  const [searchOpen, setSearchOpen] = useState(true);
  const [filterAvailability, setFilterAvailability] = useState(false);
  const [availabilityHours, setAvailabilityHours] = useState("");
  const [availabilityMinutes, setAvailabilityMinutes] = useState("");
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;

    async function loadSharedTrolls() {
      setLoading(true);
      setError("");
      try {
        const [groupsResponse, huntingGroupsResponse, favoriteResponse] = await Promise.all([
          fetch("/api/groups", { cache: "no-store" }),
          fetch("/api/groups/hunting", { cache: "no-store" }),
          fetch("/api/groups/favorite", { cache: "no-store" }),
        ]);
        if (!groupsResponse.ok) throw new Error(await responseError(groupsResponse));
        if (!huntingGroupsResponse.ok) throw new Error(await responseError(huntingGroupsResponse));
        if (!favoriteResponse.ok) throw new Error(await responseError(favoriteResponse));
        const groups = (await groupsResponse.json()) as TrollGroup[];
        const loadedHuntingGroups = (await huntingGroupsResponse.json()) as TrollHuntingGroup[];
        const favorite = (await favoriteResponse.json()) as TrollGroupFavorite | null;
        const sharedTrolls = new Map<string, SharedTroll>();

        await Promise.all(groups.map(async (group) => {
          const profilesResponse = await fetch(`/api/groups/${group.id}/profiles`, { cache: "no-store" });
          if (!profilesResponse.ok) throw new Error(await responseError(profilesResponse));
          const profiles = (await profilesResponse.json()) as SharedGroupProfile[];

          profiles.forEach((profile) => {
            const profileUserId = typeof profile.userId === "string" ? profile.userId : null;
            const isCurrentUser = profileUserId
              ? profileUserId.toLowerCase() === userId.toLowerCase()
              : String(profile.trollId) === trollNumber;
            if (isCurrentUser) return;

            const key = profileUserId?.toLowerCase() ?? String(profile.trollId);
            const troll = sharedTrolls.get(key) ?? {
              userId: key,
              trollId: profile.trollId,
              name: profile.name,
              race: profile.race,
              shortRaceName: profile.shortRaceName,
              level: profile.level,
              actionPoints: profile.actionPoints,
              dla: profile.dla,
              retrievedAt: profile.retrievedAt,
              turnDurationMinutes: profile.characteristics.delay.value +
                profile.characteristics.delay.bonusMalus +
                profile.characteristics.delay.magicalBonusMalus +
                profile.characteristics.weight.value +
                profile.characteristics.weight.bonusMalus +
                profile.characteristics.weight.magicalBonusMalus,
              position: profile.position,
              currentHealth: profile.characteristics.currentHealth.value +
                profile.characteristics.currentHealth.bonusMalus +
                profile.characteristics.currentHealth.magicalBonusMalus,
              maximumHealth: profile.characteristics.maximumHealth.value +
                profile.characteristics.maximumHealth.bonusMalus +
                profile.characteristics.maximumHealth.magicalBonusMalus,
              groups: [],
              groupIds: [],
            };
            troll.groups.push(group.name);
            troll.groupIds.push(group.id);
            sharedTrolls.set(key, troll);
          });
        }));

        if (active) {
          setSharingGroups(groups);
          setHuntingGroups(loadedHuntingGroups);
          setSelectedGroupFilter((current) => current === null
            ? favorite ? `${favorite.type}:${favorite.id}` : ""
            : current);
          setTrolls([...sharedTrolls.values()].sort((first, second) =>
            first.name.localeCompare(second.name, "fr"),
          ));
        }
      } catch (loadError) {
        if (active) {
          setError(loadError instanceof Error ? loadError.message : "Impossible de charger les partages.");
        }
      } finally {
        if (active) setLoading(false);
      }
    }

    void loadSharedTrolls();
    return () => {
      active = false;
    };
  }, [reloadKey, trollNumber, userId]);

  function reloadSharedTrolls() {
    setReloadKey((key) => key + 1);
  }

  const availabilityWindowMinutes =
    (Number(availabilityHours) || 0) * 60 + (Number(availabilityMinutes) || 0);
  const [filterType, filterId] = selectedGroupFilter?.split(":", 2) ?? ["", ""];
  const huntingGroupFilter = huntingGroups.find((group) => group.id === filterId);
  const selectedFilterLabel = filterType === "group"
    ? sharingGroups.find((group) => group.id === filterId)?.name
    : filterType === "sharedHuntingGroup" || filterType === "privateHuntingGroup"
      ? huntingGroupFilter?.name
      : undefined;
  const now = Date.now();
  const filteredTrolls = trolls.filter((troll) => {
    if (filterType === "group" && !troll.groupIds.includes(filterId)) return false;
    if ((filterType === "sharedHuntingGroup" || filterType === "privateHuntingGroup") &&
        !huntingGroupFilter?.trollUserIds.some((id) => id.toLowerCase() === troll.userId)) return false;
    if (trollNumberSearch && !String(troll.trollId).includes(trollNumberSearch.trim())) return false;
    if (raceSearch && troll.race !== raceSearch) return false;
    if (filterAvailability) {
      const estimatedNextDla = troll.dla + troll.turnDurationMinutes * 60;
      const hasCurrentActionPoints = troll.actionPoints > 0;
      const hasActionPointsInWindow =
        Number.isFinite(troll.dla) &&
        troll.dla > 0 &&
        Number.isFinite(troll.turnDurationMinutes) &&
        troll.turnDurationMinutes > 0 &&
        Number.isFinite(estimatedNextDla) &&
        estimatedNextDla * 1000 <= now + availabilityWindowMinutes * 60_000;
      if (!hasCurrentActionPoints && !hasActionPointsInWindow) return false;
    }
    return true;
  });
  const races = [...new Set(trolls.map((troll) => troll.race))].sort((first, second) =>
    first.localeCompare(second, "fr"),
  );

  return (
    <section className="groups-section" aria-labelledby="shared-trolls-heading">
      <div className="groups-title">
        <div>
          <span className="eyebrow">PROFILS DE VOS MEMBRES DE GROUPE</span>
          <h2 id="shared-trolls-heading">Trolls qui partagent leur profil avec vous</h2>
        </div>
        {!loading && !error && (
          <p className="muted">
            {filteredTrolls.length} / {trolls.length} troll{trolls.length > 1 ? "s" : ""}
            {selectedFilterLabel ? ` · Filtre : ${selectedFilterLabel}` : ""}
          </p>
        )}
      </div>
      {!loading && !error && trolls.length > 0 && (
        <div className="shared-troll-search-toggle-row">
          <button
            type="button"
            className="shared-troll-search-toggle"
            aria-expanded={searchOpen}
            aria-controls="shared-troll-search"
            onClick={() => setSearchOpen((open) => !open)}
          >
            <span>Recherche et filtres</span>
            <span className="shared-troll-search-toggle-icon" aria-hidden="true">{searchOpen ? "−" : "+"}</span>
          </button>
        </div>
      )}
      {error && <p className="form-error" role="alert">{error}</p>}
      {loading ? (
        <p className="muted" role="status">Chargement des partages…</p>
      ) : !error && trolls.length === 0 ? (
        <p className="muted">Aucun profil de troll n’est actuellement partagé avec vous via vos groupes.</p>
      ) : !error ? (
        <>
          {searchOpen && (
            <div
              id="shared-troll-search"
              className="shared-troll-search"
              role="search"
              aria-label="Rechercher un troll partagé"
            >
            <label>
              Groupe
              <select
                value={selectedGroupFilter ?? ""}
                onChange={(event) => setSelectedGroupFilter(event.target.value)}
              >
                <option value="">Tous les groupes</option>
                {sharingGroups.map((group) => (
                  <option key={`group:${group.id}`} value={`group:${group.id}`}>{group.name}</option>
                ))}
                {huntingGroups.filter((group) => group.type === "shared").map((group) => (
                  <option key={`sharedHuntingGroup:${group.id}`} value={`sharedHuntingGroup:${group.id}`}>
                    Chasse partagée · {group.name}
                  </option>
                ))}
                {huntingGroups.filter((group) => group.type === "private").map((group) => (
                  <option key={`privateHuntingGroup:${group.id}`} value={`privateHuntingGroup:${group.id}`}>
                    Chasse privée · {group.name}
                  </option>
                ))}
              </select>
            </label>
            <label>
              Numéro de troll
              <input
                type="search"
                inputMode="numeric"
                value={trollNumberSearch}
                onChange={(event) => setTrollNumberSearch(event.target.value.trim())}
                placeholder="Tous les numéros"
              />
            </label>
            <label>
              Race
              <select value={raceSearch} onChange={(event) => setRaceSearch(event.target.value)}>
                <option value="">Toutes les races</option>
                {races.map((race) => <option key={race} value={race}>{race}</option>)}
              </select>
            </label>
            <fieldset className="shared-troll-availability-filter">
              <legend>Disponibilité</legend>
              <label className="shared-troll-availability-toggle">
                <input
                  type="checkbox"
                  checked={filterAvailability}
                  onChange={(event) => setFilterAvailability(event.target.checked)}
                />
                PA disponibles dans les prochaines
              </label>
              <div className="shared-troll-duration-fields">
                <label>
                  Heures
                  <input
                    type="number"
                    min="0"
                    max="9999"
                    step="1"
                    value={availabilityHours}
                    onChange={(event) => setAvailabilityHours(normalizeDurationInput(event.target.value, 9999))}
                    disabled={!filterAvailability}
                  />
                </label>
                <label>
                  Minutes
                  <input
                    type="number"
                    min="0"
                    max="59"
                    step="1"
                    value={availabilityMinutes}
                    onChange={(event) => setAvailabilityMinutes(normalizeDurationInput(event.target.value, 59))}
                    disabled={!filterAvailability}
                  />
                </label>
              </div>
            </fieldset>
            </div>
          )}
          {filteredTrolls.length === 0 ? (
            <p className="muted">Aucun troll ne correspond à ces critères.</p>
          ) : (
        <div className="shared-troll-list">
          {filteredTrolls.map((troll) => {
            const healthPercentage = troll.maximumHealth > 0
              ? Math.max(0, Math.min(100, (troll.currentHealth / troll.maximumHealth) * 100))
              : 0;
            const healthTone = healthPercentage >= 100
              ? "full"
              : healthPercentage >= 75
                ? "high"
                : healthPercentage >= 50
                  ? "medium"
                  : "low";
            const estimatedNextDla = Number.isFinite(troll.dla) && troll.dla > 0 &&
              Number.isFinite(troll.turnDurationMinutes) && troll.turnDurationMinutes > 0
              ? new Date((troll.dla + troll.turnDurationMinutes * 60) * 1000)
              : null;

            return (
              <article className="shared-troll-card" key={troll.userId}>
                <div className="shared-troll-details">
                  <div className="shared-troll-heading">
                    <span
                      className="shared-troll-tag"
                      data-race={troll.shortRaceName}
                      data-tooltip={`${troll.race} · Niveau ${troll.level}`}
                      aria-label={`${troll.race}, niveau ${troll.level}`}
                      tabIndex={0}
                    >
                      {troll.shortRaceName} {troll.level}
                    </span>
                    <h3>
                      <Link className="shared-troll-link" href={`/trolls/${troll.trollId}`}>{troll.name}</Link>
                      <small className="shared-troll-number">· {troll.trollId}</small>
                    </h3>
                    <span className="action-points-badge" aria-label={`${troll.actionPoints} PA restants`}>
                      {troll.actionPoints} PA
                    </span>
                  </div>
                  <div className="shared-troll-health">
                    <div
                      className="health-bar-tooltip"
                      data-tooltip={`${Math.round(troll.currentHealth)} / ${Math.round(troll.maximumHealth)} PV`}
                      aria-label={`${Math.round(troll.currentHealth)} points de vie sur ${Math.round(troll.maximumHealth)} pour ${troll.name}`}
                      tabIndex={0}
                    >
                      <div
                        className={`health-bar health-bar--${healthTone}`}
                        role="progressbar"
                        aria-label={`Points de vie de ${troll.name}`}
                        aria-valuemin={0}
                        aria-valuemax={Math.max(0, troll.maximumHealth)}
                        aria-valuenow={Math.max(0, Math.min(troll.currentHealth, troll.maximumHealth))}
                      >
                        <span style={{ width: `${healthPercentage}%` }} />
                      </div>
                    </div>
                  </div>
                  {Number.isFinite(troll.dla) && troll.dla > 0 && (
                    <p className="shared-troll-meta">
                      DLA : {new Intl.DateTimeFormat("fr-FR", {
                        day: "2-digit",
                        month: "2-digit",
                        hour: "2-digit",
                        minute: "2-digit",
                      }).format(new Date(troll.dla * 1000))}
                    </p>
                  )}
                  {estimatedNextDla && (
                    <p className="shared-troll-estimated-dla">
                      DLA suivante estimée : {new Intl.DateTimeFormat("fr-FR", {
                        day: "2-digit",
                        month: "2-digit",
                        hour: "2-digit",
                        minute: "2-digit",
                      }).format(estimatedNextDla)}
                    </p>
                  )}
                  <p className="shared-troll-meta">
                    {troll.position
                      ? `Position ${troll.position.x}, ${troll.position.y}, ${troll.position.n}`
                      : "Position indisponible"}
                  </p>
                  <p className="shared-troll-meta">
                    Actualisé le {formatProfileRetrievedAt(troll.retrievedAt)}
                  </p>
                  <p>
                    {troll.groups.length === 1 ? "Groupe" : "Groupes"} : {troll.groups.join(", ")}
                  </p>
                  <Link className="shared-troll-detail-link" href={`/trolls/${troll.trollId}`}>
                    Voir le détail du profil
                  </Link>
                  <RefreshTrollProfileButton trollId={troll.trollId} onRefreshed={reloadSharedTrolls} />
                </div>
              </article>
            );
          })}
        </div>
          )}
        </>
      ) : null}
    </section>
  );
}
