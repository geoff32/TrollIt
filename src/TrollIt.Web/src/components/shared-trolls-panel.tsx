"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import type {
  SharedGroupProfile,
  TrollGroup,
  TrollGroupFavorite,
  TrollHuntingGroup,
} from "@/lib/current-user";
import { formatProfileRetrievedAt } from "@/lib/format-profile";
import { readJson } from "@/lib/read-json";
import RefreshTrollProfileButton from "@/components/refresh-troll-profile-button";
import TrollSituationConditions from "@/components/troll-situation-conditions";

interface SharedTroll {
  userId: string;
  trollId: number;
  name: string;
  race: string;
  shortRaceName: string;
  level: number;
  actionPoints: number;
  dla: number;
  situation: SharedGroupProfile["situation"];
  retrievedAt: string;
  turnDurationMinutes: number;
  position?: SharedGroupProfile["position"];
  currentHealth: number;
  maximumHealth: number;
  concentration: number;
  exhaustion: { value: number; bonusMalus: number };
  groups: string[];
  groupIds: string[];
  isOwn: boolean;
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

function formatDlaDate(date: Date) {
  return new Intl.DateTimeFormat("fr-FR", {
    day: "2-digit",
    month: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  }).format(date);
}

function defaultGroupFilter(favorite: TrollGroupFavorite | null) {
  return favorite ? `${favorite.type}:${favorite.id}` : "";
}

function compareSharedTrolls(first: SharedTroll, second: SharedTroll) {
  return Number(second.isOwn) - Number(first.isOwn) || first.name.localeCompare(second.name, "fr");
}

function getFilterLabel(
  filterType: string,
  filterId: string,
  sharingGroups: TrollGroup[],
  huntingGroupFilter: TrollHuntingGroup | undefined,
) {
  if (filterType === "group") return sharingGroups.find((group) => group.id === filterId)?.name;
  if (filterType === "sharedHuntingGroup" || filterType === "privateHuntingGroup") return huntingGroupFilter?.name;
  return undefined;
}

function hasActionPointsAvailable(troll: SharedTroll, availabilityWindowMinutes: number, now: number) {
  const estimatedNextDla = troll.dla + troll.turnDurationMinutes * 60;
  const hasCurrentActionPoints = troll.actionPoints > 0;
  const hasActionPointsInWindow =
    Number.isFinite(troll.dla) &&
    troll.dla > 0 &&
    Number.isFinite(troll.turnDurationMinutes) &&
    troll.turnDurationMinutes > 0 &&
    Number.isFinite(estimatedNextDla) &&
    estimatedNextDla * 1000 <= now + availabilityWindowMinutes * 60_000;
  return hasCurrentActionPoints || hasActionPointsInWindow;
}

function getHealthTone(healthPercentage: number) {
  if (healthPercentage >= 100) return "full";
  if (healthPercentage >= 75) return "high";
  if (healthPercentage >= 50) return "medium";
  return "low";
}

function getEstimatedNextDla(troll: SharedTroll) {
  return Number.isFinite(troll.dla) && troll.dla > 0 &&
    Number.isFinite(troll.turnDurationMinutes) && troll.turnDurationMinutes > 0
    ? new Date((troll.dla + troll.turnDurationMinutes * 60) * 1000)
    : null;
}

async function fetchSharedTrollsData() {
  const [groupsResponse, huntingGroupsResponse, favoriteResponse] = await Promise.all([
    fetch("/api/groups", { cache: "no-store" }),
    fetch("/api/groups/hunting", { cache: "no-store" }),
    fetch("/api/groups/favorite", { cache: "no-store" }),
  ]);
  if (!groupsResponse.ok) throw new Error(await responseError(groupsResponse));
  if (!huntingGroupsResponse.ok) throw new Error(await responseError(huntingGroupsResponse));
  if (!favoriteResponse.ok) throw new Error(await responseError(favoriteResponse));
  const groups = await readJson<TrollGroup[]>(groupsResponse, []);
  const loadedHuntingGroups = await readJson<TrollHuntingGroup[]>(huntingGroupsResponse, []);
  const favorite = await readJson<TrollGroupFavorite | null>(favoriteResponse, null);
  const sharedTrollsResponse = await fetch("/api/groups/shared-trolls", { cache: "no-store" });
  if (!sharedTrollsResponse.ok) throw new Error(await responseError(sharedTrollsResponse));
  const loadedSharedTrolls = await readJson<SharedTroll[]>(sharedTrollsResponse, []);
  return { groups, loadedHuntingGroups, favorite, loadedSharedTrolls };
}

function toggleSetMember(current: Set<string>, value: string) {
  const next = new Set(current);
  if (next.has(value)) next.delete(value);
  else next.add(value);
  return next;
}

function isInSelectedGroup(
  troll: SharedTroll,
  filterType: string,
  filterId: string,
  huntingGroupFilter: TrollHuntingGroup | undefined,
) {
  if (filterType === "group") return troll.groupIds.includes(filterId);
  if (filterType === "sharedHuntingGroup" || filterType === "privateHuntingGroup") {
    return huntingGroupFilter?.trollUserIds.some((id) => id.toLowerCase() === troll.userId) ?? false;
  }
  return true;
}

function matchesSharedTrollFilters(
  troll: SharedTroll,
  filters: {
    filterType: string;
    filterId: string;
    huntingGroupFilter: TrollHuntingGroup | undefined;
    trollNumberSearch: string;
    raceSearch: string;
    filterAvailability: boolean;
    availabilityWindowMinutes: number;
    now: number;
  },
) {
  if (troll.isOwn) return true;
  if (!isInSelectedGroup(troll, filters.filterType, filters.filterId, filters.huntingGroupFilter)) return false;
  if (filters.trollNumberSearch && !String(troll.trollId).includes(filters.trollNumberSearch.trim())) return false;
  if (filters.raceSearch && troll.race !== filters.raceSearch) return false;
  if (filters.filterAvailability && !hasActionPointsAvailable(troll, filters.availabilityWindowMinutes, filters.now)) {
    return false;
  }
  return true;
}

function SharedTrollCard({
  troll,
  expanded,
  onToggleExpanded,
  onRefreshed,
}: Readonly<{
  troll: SharedTroll;
  expanded: boolean;
  onToggleExpanded: () => void;
  onRefreshed: () => void;
}>) {
  const healthPercentage = troll.maximumHealth > 0
    ? Math.max(0, Math.min(100, (troll.currentHealth / troll.maximumHealth) * 100))
    : 0;
  const healthTone = getHealthTone(healthPercentage);
  const estimatedNextDla = getEstimatedNextDla(troll);
  const hasPassedDla = Number.isFinite(troll.dla) && troll.dla > 0 &&
    troll.dla * 1000 <= Date.now();
  const actionAvailable = troll.actionPoints > 0 || hasPassedDla;

  return (
    <article
      className={`shared-troll-card${expanded ? " shared-troll-card--list-expanded" : ""}`}
    >
      <div className="shared-troll-details">
        <div className="shared-troll-identity">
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
          </div>
          <p className="shared-troll-list-updated">
            Mis à jour : {formatProfileRetrievedAt(troll.retrievedAt)}
          </p>
          <button
              type="button"
              className="shared-troll-expand"
              aria-expanded={expanded}
              onClick={onToggleExpanded}
            >
              {expanded ? "Réduire" : "Plus d’infos"}
          </button>
        </div>
        <div className="shared-troll-action">
            <div className="shared-troll-action-primary">
              <span
                className={`action-points-badge${actionAvailable ? " action-points-badge--available" : ""}`}
                aria-label={`${troll.actionPoints} PA restants`}
              >
                {troll.actionPoints} PA
              </span>
              <span className="shared-troll-dla-block">
                <span className="shared-troll-dla">
                  Fin DLA {Number.isFinite(troll.dla) && troll.dla > 0
                    ? formatDlaDate(new Date(troll.dla * 1000))
                    : "indisponible"}
                </span>
                <span className="shared-troll-estimated-dla">
                  Estimée {estimatedNextDla ? formatDlaDate(estimatedNextDla) : "indisponible"}
                </span>
              </span>
            </div>
        </div>
        <div className="shared-troll-health">
          <div
            className="health-bar-tooltip"
            data-tooltip={`${Math.round(troll.currentHealth)} / ${Math.round(troll.maximumHealth)} PV`}
            aria-label={`${Math.round(troll.currentHealth)} points de vie sur ${Math.round(troll.maximumHealth)} pour ${troll.name}`}
            tabIndex={0}
          >
            <span className="shared-troll-health-value">
              {Math.round(troll.currentHealth)} / {Math.round(troll.maximumHealth)} PV
            </span>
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
        <dl className="shared-troll-stats">
          <div>
            <dt>Position</dt>
            <dd>{troll.position ? `${troll.position.x}, ${troll.position.y}, ${troll.position.n}` : "Indisponible"}</dd>
          </div>
          <div>
            <dt>Concentration</dt>
            <dd>{Math.round(Math.max(0, Math.min(100, troll.concentration)))} %</dd>
          </div>
          <div>
            <dt>Fatigue</dt>
            <dd>{troll.exhaustion.value} <small>{troll.exhaustion.bonusMalus >= 0 ? "+" : ""}{troll.exhaustion.bonusMalus}</small></dd>
          </div>
        </dl>
        <div className="shared-troll-status-badges">
          <TrollSituationConditions situation={troll.situation} />
        </div>
        <div className="shared-troll-card-footer">
          <button
            type="button"
            className="shared-troll-groups-info"
            data-tooltip={`Groupes : ${troll.groups.join(", ")}`}
            aria-label={`Groupes auxquels appartient ${troll.name} : ${troll.groups.join(", ")}`}
          >
            <svg aria-hidden="true" viewBox="0 0 16 16">
              <circle cx="8" cy="8" r="6.25" />
              <path d="M8 7v4M8 4.75h.01" />
            </svg>
          </button>
        </div>
        <div className="shared-troll-profile-actions">
          <RefreshTrollProfileButton
            trollId={troll.isOwn ? undefined : troll.trollId}
            onRefreshed={onRefreshed}
          />
        </div>
      </div>
    </article>
  );
}

function SharedTrollSearchFilters({
  sharingGroups,
  huntingGroups,
  selectedGroupFilter,
  setSelectedGroupFilter,
  trollNumberSearch,
  setTrollNumberSearch,
  raceSearch,
  setRaceSearch,
  races,
  filterAvailability,
  setFilterAvailability,
  availabilityHours,
  setAvailabilityHours,
  availabilityMinutes,
  setAvailabilityMinutes,
}: Readonly<{
  sharingGroups: TrollGroup[];
  huntingGroups: TrollHuntingGroup[];
  selectedGroupFilter: string | null;
  setSelectedGroupFilter: (value: string) => void;
  trollNumberSearch: string;
  setTrollNumberSearch: (value: string) => void;
  raceSearch: string;
  setRaceSearch: (value: string) => void;
  races: string[];
  filterAvailability: boolean;
  setFilterAvailability: (value: boolean) => void;
  availabilityHours: string;
  setAvailabilityHours: (value: string) => void;
  availabilityMinutes: string;
  setAvailabilityMinutes: (value: string) => void;
}>) {
  return (
    <div
      id="shared-troll-search"
      className="shared-troll-search"
      role="search"
      aria-label="Rechercher un troll partagé"
    >
    <label>
      {"Groupe"}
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
      {"Numéro de troll"}
      <input
        type="search"
        inputMode="numeric"
        value={trollNumberSearch}
        onChange={(event) => setTrollNumberSearch(event.target.value.trim())}
        placeholder="Tous les numéros"
      />
    </label>
    <label>
      {"Race"}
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
        {"PA disponibles dans les prochaines"}
      </label>
      <div className="shared-troll-duration-fields">
        <label>
          {"Heures"}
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
          {"Minutes"}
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
  );
}

async function loadSharedTrollsState(
  isActive: () => boolean,
  setters: {
    setLoading: (value: boolean) => void;
    setError: (value: string) => void;
    setSharingGroups: (value: TrollGroup[]) => void;
    setHuntingGroups: (value: TrollHuntingGroup[]) => void;
    setSelectedGroupFilter: (value: (current: string | null) => string | null) => void;
    setTrolls: (value: SharedTroll[]) => void;
  },
) {
  setters.setLoading(true);
  setters.setError("");
  try {
    const { groups, loadedHuntingGroups, favorite, loadedSharedTrolls } = await fetchSharedTrollsData();

    if (isActive()) {
      setters.setSharingGroups(groups);
      setters.setHuntingGroups(loadedHuntingGroups);
      setters.setSelectedGroupFilter((current) => current === null ? defaultGroupFilter(favorite) : current);
      setters.setTrolls(loadedSharedTrolls.toSorted(compareSharedTrolls));
    }
  } catch (loadError) {
    if (isActive()) {
      setters.setError(loadError instanceof Error ? loadError.message : "Impossible de charger les partages.");
    }
  } finally {
    if (isActive()) setters.setLoading(false);
  }
}

export default function SharedTrollsPanel({
  userId,
  trollNumber,
}: Readonly<{
  userId: string;
  trollNumber: string;
}>) {
  const router = useRouter();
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
  const [expandedListTrolls, setExpandedListTrolls] = useState<Set<string>>(() => new Set());
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;

    void loadSharedTrollsState(() => active, {
      setLoading,
      setError,
      setSharingGroups,
      setHuntingGroups,
      setSelectedGroupFilter,
      setTrolls,
    });
    return () => {
      active = false;
    };
  }, [reloadKey, trollNumber, userId]);

  function reloadSharedTrolls() {
    setReloadKey((key) => key + 1);
    router.refresh();
  }

  const allTrolls = trolls;

  const availabilityWindowMinutes =
    (Number(availabilityHours) || 0) * 60 + (Number(availabilityMinutes) || 0);
  const [filterType, filterId] = selectedGroupFilter?.split(":", 2) ?? ["", ""];
  const huntingGroupFilter = huntingGroups.find((group) => group.id === filterId);
  const selectedFilterLabel = getFilterLabel(filterType, filterId, sharingGroups, huntingGroupFilter);
  const now = Date.now();
  const filteredTrolls = allTrolls.filter((troll) => matchesSharedTrollFilters(troll, {
    filterType,
    filterId,
    huntingGroupFilter,
    trollNumberSearch,
    raceSearch,
    filterAvailability,
    availabilityWindowMinutes,
    now,
  }));
  const races = [...new Set(allTrolls.map((troll) => troll.race))].sort((first, second) =>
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
            {filteredTrolls.length} / {allTrolls.length} troll{allTrolls.length > 1 ? "s" : ""}
            {selectedFilterLabel ? ` · Filtre : ${selectedFilterLabel}` : ""}
          </p>
        )}
      </div>
      {!loading && !error && allTrolls.length > 0 && (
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
        <p className="muted"><output>Chargement des partages…</output></p>
      ) : null}
      {!loading && !error && allTrolls.length === 0 ? (
        <p className="muted">Aucun profil de troll n’est actuellement partagé avec vous via vos groupes.</p>
      ) : null}
      {!loading && !error && allTrolls.length > 0 ? (
        <>
          {searchOpen && (
            <SharedTrollSearchFilters
              sharingGroups={sharingGroups}
              huntingGroups={huntingGroups}
              selectedGroupFilter={selectedGroupFilter}
              setSelectedGroupFilter={setSelectedGroupFilter}
              trollNumberSearch={trollNumberSearch}
              setTrollNumberSearch={setTrollNumberSearch}
              raceSearch={raceSearch}
              setRaceSearch={setRaceSearch}
              races={races}
              filterAvailability={filterAvailability}
              setFilterAvailability={setFilterAvailability}
              availabilityHours={availabilityHours}
              setAvailabilityHours={setAvailabilityHours}
              availabilityMinutes={availabilityMinutes}
              setAvailabilityMinutes={setAvailabilityMinutes}
            />
          )}
          {filteredTrolls.length === 0 ? (
            <p className="muted">Aucun troll ne correspond à ces critères.</p>
          ) : (
        <div className="shared-troll-list shared-troll-list--list">
          {filteredTrolls.map((troll) => (
            <SharedTrollCard
              key={troll.userId}
              troll={troll}
              expanded={expandedListTrolls.has(troll.userId)}
              onToggleExpanded={() => setExpandedListTrolls((current) => toggleSetMember(current, troll.userId))}
              onRefreshed={reloadSharedTrolls}
            />
          ))}
        </div>
          )}
        </>
      ) : null}
    </section>
  );
}
