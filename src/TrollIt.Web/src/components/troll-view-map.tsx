"use client";

import { useCallback, useEffect, useMemo, useRef, useState, type ComponentProps } from "react";
import { createPortal } from "react-dom";
import type { TrollView, TrollViewEntity } from "@/lib/current-user";
import { formatProfileRetrievedAt } from "@/lib/format-profile";
import { readJson } from "@/lib/read-json";
import { CategoryIcon } from "@/components/troll-category-icon";

const categoryDetails: Record<TrollViewEntity["category"], { label: string }> = {
  troll: { label: "Trolls" },
  monstre: { label: "Monstres" },
  tresor: { label: "Trésors" },
  lieu: { label: "Lieux" },
  champignon: { label: "Champignons" },
};
const categoryOrder: Record<TrollViewEntity["category"], number> = {
  monstre: 0,
  troll: 1,
  tresor: 2,
  champignon: 3,
  lieu: 4,
};
const VIEW_RADIUS = 5;
const MONSTER_RESULTS_PAGE_SIZE = 10;
const TROLL_RESULTS_PAGE_SIZE = 10;

type TrollViewLocation = { x: number; y: number; entities: TrollViewEntity[] };

function responseError(response: Response) {
  return response.json()
    .then((result) => result?.message ?? "Une erreur est survenue. Veuillez réessayer.")
    .catch(() => "Une erreur est survenue. Veuillez réessayer.");
}

function createTicks(minimum: number, maximum: number, descending: boolean) {
  return Array.from({ length: 5 }, (_, index) => {
    const position = index / 4;
    return {
      value: Math.round(descending
        ? maximum - (maximum - minimum) * position
        : minimum + (maximum - minimum) * position),
      position,
    };
  });
}

function createGridLines(minimum: number, maximum: number, step: number, descending: boolean) {
  const lines = [];
  for (let coordinate = Math.ceil((minimum + 0.5) / step) * step - 0.5; coordinate <= maximum; coordinate += step) {
    lines.push({
      coordinate,
      position: descending
        ? (maximum - coordinate) / (maximum - minimum)
        : (coordinate - minimum) / (maximum - minimum),
    });
  }
  return lines;
}

function getEntityName(entity: TrollViewEntity) {
  return entity.name?.trim() || `${categoryDetails[entity.category].label.slice(0, -1)} #${entity.id}`;
}

function getDiplomacyLabel(relation: TrollViewEntity["diplomaticRelation"]) {
  if (relation === "ally") return "Allié";
  if (relation === "enemy") return "Ennemi";
  return null;
}

function normalizeSearch(value: string) {
  return value.normalize("NFD").replace(/\p{Diacritic}/gu, "").toLowerCase().trim();
}

function getDefaultDepthRange(originN: number) {
  return {
    min: originN - 3,
    max: originN + 3,
  };
}

function getViewDepthRange(view: TrollView) {
  return view.entities.reduce<{ min: number; max: number } | null>((bounds, entity) => {
    const depth = Math.min(0, entity.n);
    return bounds
      ? { min: Math.min(bounds.min, depth), max: Math.max(bounds.max, depth) }
      : { min: depth, max: depth };
  }, null);
}

function getMonsterLevelRange(view: TrollView) {
  return view.entities.reduce<{ min: number; max: number } | null>((bounds, entity) => {
    if (entity.category !== "monstre" || entity.level == null) return bounds;
    return bounds
      ? { min: Math.min(bounds.min, entity.level), max: Math.max(bounds.max, entity.level) }
      : { min: entity.level, max: entity.level };
  }, null);
}

const sliderKeyDeltas: Record<string, number> = {
  ArrowLeft: -1,
  ArrowDown: -1,
  ArrowRight: 1,
  ArrowUp: 1,
};

function getSliderKeyValue(key: string, current: number, lower: number, upper: number) {
  if (key in sliderKeyDeltas) {
    return Math.max(lower, Math.min(upper, current + sliderKeyDeltas[key]));
  }
  if (key === "Home") return lower;
  if (key === "End") return upper;
  return null;
}

function groupEntitiesByLevel(entities: TrollViewEntity[]) {
  const entitiesByLevel = new Map<number, TrollViewEntity[]>();
  for (const entity of entities) {
    const levelEntities = entitiesByLevel.get(entity.n) ?? [];
    levelEntities.push(entity);
    entitiesByLevel.set(entity.n, levelEntities);
  }
  return [...entitiesByLevel.entries()]
    .sort(([levelA], [levelB]) => levelB - levelA)
    .map(([level, levelEntities]) => ({
      level,
      entities: [...levelEntities].sort(
        (entityA, entityB) => categoryOrder[entityA.category] - categoryOrder[entityB.category],
      ),
    }));
}

function buildChart(
  view: TrollView,
  locationsByCoordinate: Map<string, { x: number; y: number; entities: TrollViewEntity[] }>,
  pan: { x: number; y: number },
  radius: number,
  selectedDepthMin: number | null,
  selectedDepthMax: number | null,
) {
  const baseXMin = view.origin.x - radius;
  const baseXMax = view.origin.x + radius;
  const baseYMin = view.origin.y - radius;
  const baseYMax = view.origin.y + radius;
  const xMin = baseXMin + pan.x;
  const xMax = baseXMax + pan.x;
  const yMin = baseYMin + pan.y;
  const yMax = baseYMax + pan.y;
  const gridStep = radius > 20 ? 5 : 1;
  const visibleLocations: { x: number; y: number; entities: TrollViewEntity[] }[] = [];
  for (let x = Math.ceil(xMin); x <= Math.floor(xMax); x++) {
    for (let y = Math.ceil(yMin); y <= Math.floor(yMax); y++) {
      const location = locationsByCoordinate.get(`${x},${y}`);
      if (!location) continue;
      const entities = location.entities.filter((entity) =>
        (selectedDepthMin === null || entity.n >= selectedDepthMin) &&
        (selectedDepthMax === null || entity.n <= selectedDepthMax),
      );
      if (entities.length > 0) visibleLocations.push({ ...location, entities });
    }
  }

  return {
    xMin,
    xMax,
    yMin,
    yMax,
    xSpan: baseXMax - baseXMin,
    ySpan: baseYMax - baseYMin,
    xTicks: createTicks(xMin, xMax, false),
    yTicks: createTicks(yMin, yMax, true),
    gridStep,
    xGridLines: createGridLines(xMin, xMax, gridStep, false),
    yGridLines: createGridLines(yMin, yMax, gridStep, true),
    locations: visibleLocations,
  };
}

function LocationEntityItem({ entity, isSearchMatch }: Readonly<{ entity: TrollViewEntity; isSearchMatch: boolean }>) {
  const monsterLevel = entity.category === "monstre" ? entity.level : null;
  const raceName = entity.race ?? "Race inconnue";
  const raceTooltipLevel = entity.level != null ? ` · Niveau ${entity.level}` : "";
  const raceAriaLevel = entity.level != null ? `, niveau ${entity.level}` : "";
  const raceTooltip = `${raceName}${raceTooltipLevel}`;
  const raceAriaLabel = `${raceName}${raceAriaLevel}`;
  return (
    <div className={`troll-map-tooltip-item${isSearchMatch ? " troll-map-tooltip-item--search-match" : ""}`}>
      <span>
        <CategoryIcon category={entity.category} /> {getEntityName(entity)} · {entity.id}
        {monsterLevel != null && (
          <span className="troll-map-details-guild"> · Niveau {monsterLevel}</span>
        )}
        {entity.category === "troll" && entity.guildName && (
          <span className="troll-map-details-guild"> · {entity.guildName}</span>
        )}
      </span>
      {isSearchMatch && <small className="troll-map-search-match-label">Recherché</small>}
      {entity.category === "troll" && entity.shortRaceName && (
        <span
          className="shared-troll-tag troll-map-race-tag"
          data-race={entity.shortRaceName}
          data-tooltip={raceTooltip}
          aria-label={raceAriaLabel}
        >
          {entity.shortRaceName}{entity.level != null ? ` ${entity.level}` : ""}
        </span>
      )}
      {entity.category === "troll" && entity.diplomaticRelation && (
        <small className={`troll-map-diplomacy-tag troll-map-diplomacy-tag--${entity.diplomaticRelation}`}>
          {getDiplomacyLabel(entity.diplomaticRelation)}
        </small>
      )}
    </div>
  );
}

function LocationDetailsPanel({
  location,
  position,
  entitiesByLevel,
  highlightedSearchEntities,
  onCancelClose,
  onScheduleClose,
  onClose,
}: Readonly<{
  location: TrollViewLocation;
  position: { left: number; top: number; above: boolean };
  entitiesByLevel: ReturnType<typeof groupEntitiesByLevel>;
  highlightedSearchEntities: ReadonlySet<string>;
  onCancelClose: () => void;
  onScheduleClose: () => void;
  onClose: () => void;
}>) {
  return (
    <section
      className="troll-map-details-panel"
      style={{
        left: `${position.left}px`,
        top: `${position.top}px`,
        transform: position.above ? "translateY(-100%)" : undefined,
      }}
      aria-label={`Éléments sur la case X ${location.x}, Y ${location.y}`}
      onPointerEnter={onCancelClose}
      onPointerLeave={onScheduleClose}
      onFocusCapture={onCancelClose}
      onBlurCapture={(event) => {
        if (!(event.relatedTarget instanceof Node) || !event.currentTarget.contains(event.relatedTarget)) {
          onScheduleClose();
        }
      }}
    >
      <div className="troll-map-details-heading">
        <strong>Case X {location.x} · Y {location.y}</strong>
        <span>{location.entities.length} élément{location.entities.length > 1 ? "s" : ""}</span>
        <button
          type="button"
          aria-label="Fermer le détail de la case"
          onClick={onClose}
        >×</button>
      </div>
      <div className="troll-map-tooltip-items">
        {entitiesByLevel.map(({ level, entities }) => (
          <section className="troll-map-details-level" key={level} aria-label={`Niveau ${level}`}>
            <strong>N {level}</strong>
            {entities.map((entity, index) => (
              <LocationEntityItem
                key={`${entity.category}-${entity.id}-${index}`}
                entity={entity}
                isSearchMatch={highlightedSearchEntities.has(`${entity.category}:${entity.id}:${location.x},${location.y}`)}
              />
            ))}
          </section>
        ))}
      </div>
    </section>
  );
}

function clampSelection(
  value: number | null,
  bounds: { min: number; max: number } | null,
) {
  if (!bounds) return value;
  return Math.max(bounds.min, Math.min(bounds.max, value ?? bounds.min));
}

function filterMonsterSearchResults(
  entities: TrollViewEntity[],
  criteria: {
    name: string | null;
    family: string | null;
    number: string;
    nameQuery: string;
    levelMin: number | null;
    levelMax: number | null;
  },
) {
  const numberQuery = criteria.number.trim();
  const nameQuery = criteria.nameQuery.trim();
  return entities
    .filter((entity) =>
      entity.category === "monstre" &&
      entity.level != null &&
      (!criteria.family || entity.family === criteria.family) &&
      (!criteria.name || entity.monsterBaseName === criteria.name) &&
      (!numberQuery || (Number.isInteger(Number(numberQuery)) && entity.id === Number(numberQuery))) &&
      (!nameQuery || normalizeSearch(entity.monsterBaseName ?? "").includes(normalizeSearch(nameQuery))) &&
      (criteria.levelMin === null || entity.level >= criteria.levelMin) &&
      (criteria.levelMax === null || entity.level <= criteria.levelMax),
    )
    .sort((left, right) =>
      (left.level ?? 0) - (right.level ?? 0) ||
      getEntityName(left).localeCompare(getEntityName(right), "fr"),
    );
}

function filterTrollSearchResults(
  entities: TrollViewEntity[],
  criteria: { number: string; nameQuery: string; guild: string | null },
) {
  const numberQuery = criteria.number.trim();
  const nameQuery = criteria.nameQuery.trim();
  return entities
    .filter((entity) =>
      entity.category === "troll" &&
      (!numberQuery || (Number.isInteger(Number(numberQuery)) && entity.id === Number(numberQuery))) &&
      (!nameQuery || normalizeSearch(entity.name ?? "").includes(normalizeSearch(nameQuery))) &&
      (!criteria.guild ||
        entity.guildName?.split(",").some((guild) =>
          normalizeSearch(guild) === normalizeSearch(criteria.guild!),
        )),
    )
    .sort((left, right) =>
      getEntityName(left).localeCompare(getEntityName(right), "fr") || left.id - right.id,
    );
}

function ViewStatusMessages({
  loading,
  view,
  error,
}: Readonly<{ loading: boolean; view: TrollView | null; error: string | null }>) {
  return (
    <>
      {error && <p className="profile-refresh-error troll-view-error" role="alert">{error}</p>}
      {loading && <output className="troll-view-state">Chargement de la vue enregistrée…</output>}
      {!loading && !view && !error && (
        <p className="troll-view-state">La vue n’a pas encore été récupérée. Utilisez le bouton pour la charger une première fois.</p>
      )}
    </>
  );
}

function getHoverCell(event: React.PointerEvent<HTMLElement>, chart: ReturnType<typeof buildChart>): { x: number; y: number } | null {
  if (event.pointerType === "touch" || (event.target as Element).closest(".troll-map-marker")) return null;
  const plot = event.currentTarget;
  const bounds = plot.getBoundingClientRect();
  const x = Math.round(chart.xMin + ((event.clientX - bounds.left - plot.clientLeft) / plot.clientWidth) * chart.xSpan);
  const y = Math.round(chart.yMax - ((event.clientY - bounds.top - plot.clientTop) / plot.clientHeight) * chart.ySpan);
  if (chart.locations.some((location) => location.x === x && location.y === y)) return null;
  return { x, y };
}

function isSameCell(
  left: { x: number; y: number } | null,
  right: { x: number; y: number } | null,
) {
  if (left === null || right === null) return left === right;
  return left.x === right.x && left.y === right.y;
}

function getPlotClassName(dragging: boolean) {
  return dragging ? "troll-map-plot troll-map-plot--dragging" : "troll-map-plot";
}

function refreshLabel(refreshing: boolean) {
  return refreshing ? "Actualisation…" : "↻ Actualiser la vue";
}

function suppressClickAfterDrag(
  event: React.MouseEvent<HTMLElement>,
  draggedClick: { current: { clientX: number; clientY: number; timeout: number } | null },
) {
  const drag = draggedClick.current;
  if (drag && Math.hypot(event.clientX - drag.clientX, event.clientY - drag.clientY) < 3) {
    event.preventDefault();
    event.stopPropagation();
    window.clearTimeout(drag.timeout);
    draggedClick.current = null;
  }
}

function getPointerSliderValue(event: React.PointerEvent<HTMLButtonElement>, sliderMax: number) {
  if (!event.currentTarget.hasPointerCapture(event.pointerId)) return null;
  const track = event.currentTarget.parentElement;
  if (!track) return null;
  const bounds = track.getBoundingClientRect();
  const position = Math.max(0, Math.min(1, (event.clientX - bounds.left) / bounds.width));
  return Math.round(position * sliderMax);
}

function SearchPagination({
  label,
  page,
  pageCount,
  onPageChange,
}: Readonly<{
  label: string;
  page: number;
  pageCount: number;
  onPageChange: (page: number) => void;
}>) {
  if (pageCount <= 1) return null;
  return (
    <nav className="troll-map-search-pagination" aria-label={label}>
      <button type="button" onClick={() => onPageChange(Math.max(1, page - 1))} disabled={page === 1}>
        Précédent
      </button>
      <span>Page {page} sur {pageCount}</span>
      <button
        type="button"
        onClick={() => onPageChange(Math.min(pageCount, page + 1))}
        disabled={page === pageCount}
      >
        Suivant
      </button>
    </nav>
  );
}

function DepthFieldset({
  disabled,
  selectedMin,
  selectedMax,
  from,
  to,
  sliderMax,
  onMove,
  onKeyDown,
}: Readonly<{
  disabled: boolean;
  selectedMin: number | null;
  selectedMax: number | null;
  from: number;
  to: number;
  sliderMax: number;
  onMove: (handle: "from" | "to", event: React.PointerEvent<HTMLButtonElement>) => void;
  onKeyDown: (handle: "from" | "to", event: React.KeyboardEvent<HTMLButtonElement>) => void;
}>) {
  const fromPercent = `${(from / Math.max(1, sliderMax)) * 100}%`;
  const toPercent = `${(to / Math.max(1, sliderMax)) * 100}%`;
  const pointerCapture = {
    onPointerDown: (event: React.PointerEvent<HTMLButtonElement>) => {
      event.preventDefault();
      event.currentTarget.setPointerCapture(event.pointerId);
    },
    onPointerUp: (event: React.PointerEvent<HTMLButtonElement>) =>
      event.currentTarget.releasePointerCapture(event.pointerId),
    onPointerCancel: (event: React.PointerEvent<HTMLButtonElement>) =>
      event.currentTarget.releasePointerCapture(event.pointerId),
  };
  return (
    <fieldset className="troll-map-depth-filter" disabled={disabled}>
      <legend>Profondeur N</legend>
      <div className="troll-map-depth-values" aria-live="polite">
        <span>De <strong>{selectedMax}</strong></span>
        <span>à <strong>{selectedMin}</strong></span>
      </div>
      <div
        className="troll-map-depth-range"
        style={{
          "--depth-start": fromPercent,
          "--depth-end": toPercent,
        } as React.CSSProperties}
      >
        <span className="troll-map-depth-track" aria-hidden="true" />
        <span className="troll-map-depth-selection" aria-hidden="true" />
        <button
          type="button"
          className="troll-map-depth-thumb"
          style={{ left: fromPercent }}
          role="slider"
          aria-label="Profondeur de, limite la moins profonde"
          aria-valuemin={0}
          aria-valuemax={to}
          aria-valuenow={from}
          {...pointerCapture}
          onPointerMove={(event) => onMove("from", event)}
          onKeyDown={(event) => onKeyDown("from", event)}
        />
        <button
          type="button"
          className="troll-map-depth-thumb"
          style={{ left: toPercent }}
          role="slider"
          aria-label="Profondeur à, limite la plus profonde"
          aria-valuemin={from}
          aria-valuemax={sliderMax}
          aria-valuenow={to}
          {...pointerCapture}
          onPointerMove={(event) => onMove("to", event)}
          onKeyDown={(event) => onKeyDown("to", event)}
        />
      </div>
    </fieldset>
  );
}

function MonsterNamePicker({
  disabled,
  selectedName,
  nameQuery,
  names,
  onQueryChange,
  onSelectName,
  onSelectAll,
}: Readonly<{
  disabled: boolean;
  selectedName: string;
  nameQuery: string;
  names: string[];
  onQueryChange: (query: string) => void;
  onSelectName: (name: string) => void;
  onSelectAll: () => void;
}>) {
  return (
    <div className="troll-map-monster-name-search">
      <span>Nom du monstre</span>
      <details className="troll-map-monster-name-picker">
        <summary><strong>{selectedName || "Tous les monstres"}</strong></summary>
        <div className="troll-map-monster-name-dropdown">
          <input
            type="search"
            value={nameQuery}
            onChange={(event) => onQueryChange(event.currentTarget.value)}
            placeholder="Filtrer les noms…"
            disabled={disabled}
            aria-label="Filtrer les noms de monstres"
          />
          <div className="troll-map-monster-name-options" role="listbox" aria-label="Monstres">
            <button
              type="button"
              role="option"
              aria-selected={!selectedName}
              onClick={(event) => {
                onSelectAll();
                event.currentTarget.closest("details")?.removeAttribute("open");
              }}
            >
              Tous les monstres
            </button>
            {names.map((name) => (
              <button
                type="button"
                role="option"
                aria-selected={selectedName === name}
                key={name}
                onClick={(event) => {
                  onSelectName(name);
                  event.currentTarget.closest("details")?.removeAttribute("open");
                }}
              >
                {name}
              </button>
            ))}
            {names.length === 0 && (
              <span className="troll-map-search-empty">Aucun nom correspondant.</span>
            )}
          </div>
        </div>
      </details>
    </div>
  );
}

function MonsterLevelFieldset({
  disabled,
  bounds,
  selectedMin,
  selectedMax,
  from,
  to,
  sliderMax,
  onMove,
  onKeyDown,
}: Readonly<{
  disabled: boolean;
  bounds: { min: number; max: number };
  selectedMin: number | null;
  selectedMax: number | null;
  from: number;
  to: number;
  sliderMax: number;
  onMove: (handle: "from" | "to", event: React.PointerEvent<HTMLButtonElement>) => void;
  onKeyDown: (handle: "from" | "to", event: React.KeyboardEvent<HTMLButtonElement>) => void;
}>) {
  const fromPercent = `${(from / Math.max(1, sliderMax)) * 100}%`;
  const toPercent = `${(to / Math.max(1, sliderMax)) * 100}%`;
  const pointerCapture = {
    onPointerDown: (event: React.PointerEvent<HTMLButtonElement>) => {
      event.preventDefault();
      event.currentTarget.setPointerCapture(event.pointerId);
    },
    onPointerUp: (event: React.PointerEvent<HTMLButtonElement>) =>
      event.currentTarget.releasePointerCapture(event.pointerId),
    onPointerCancel: (event: React.PointerEvent<HTMLButtonElement>) =>
      event.currentTarget.releasePointerCapture(event.pointerId),
  };
  return (
    <fieldset className="troll-map-depth-filter" disabled={disabled}>
      <legend>Niveau du monstre</legend>
      <div className="troll-map-depth-values" aria-live="polite">
        <span>De <strong>{selectedMin}</strong></span>
        <span>à <strong>{selectedMax}</strong></span>
      </div>
      <div
        className="troll-map-depth-range"
        style={{
          "--depth-start": fromPercent,
          "--depth-end": toPercent,
        } as React.CSSProperties}
      >
        <span className="troll-map-depth-track" aria-hidden="true" />
        <span className="troll-map-depth-selection" aria-hidden="true" />
        <button
          type="button"
          className="troll-map-depth-thumb"
          style={{ left: fromPercent }}
          role="slider"
          aria-label="Niveau minimum des monstres"
          aria-valuemin={bounds.min}
          aria-valuemax={selectedMax ?? bounds.max}
          aria-valuenow={selectedMin ?? bounds.min}
          {...pointerCapture}
          onPointerMove={(event) => onMove("from", event)}
          onKeyDown={(event) => onKeyDown("from", event)}
        />
        <button
          type="button"
          className="troll-map-depth-thumb"
          style={{ left: toPercent }}
          role="slider"
          aria-label="Niveau maximum des monstres"
          aria-valuemin={selectedMin ?? bounds.min}
          aria-valuemax={bounds.max}
          aria-valuenow={selectedMax ?? bounds.max}
          {...pointerCapture}
          onPointerMove={(event) => onMove("to", event)}
          onKeyDown={(event) => onKeyDown("to", event)}
        />
      </div>
    </fieldset>
  );
}

function LocationMarker({
  location,
  bounds,
  highlightedSearchEntities,
  onShow,
  onHide,
}: Readonly<{
  location: TrollViewLocation;
  bounds: { xMin: number; xMax: number; yMin: number; yMax: number };
  highlightedSearchEntities: ReadonlySet<string>;
  onShow: (location: TrollViewLocation, anchor: HTMLButtonElement, pin?: boolean) => void;
  onHide: () => void;
}>) {
  const left = ((location.x - bounds.xMin) / (bounds.xMax - bounds.xMin)) * 100;
  const top = ((bounds.yMax - location.y) / (bounds.yMax - bounds.yMin)) * 100;
  const categories = [...new Set(location.entities.map((entity) => entity.category))];
  const markerCategory = categories.length === 1 ? categories[0] : "group";
  const diplomaticRelations = [...new Set(location.entities
    .filter((entity) => entity.category === "troll")
    .map((entity) => entity.diplomaticRelation)
    .filter((relation): relation is "ally" | "enemy" => relation != null))];
  const markerRelation = diplomaticRelations.length === 1 ? diplomaticRelations[0] : null;
  const hasSearchMatch = location.entities.some((entity) =>
    highlightedSearchEntities.has(`${entity.category}:${entity.id}:${location.x},${location.y}`),
  );
  const markerClassName = [
    "troll-map-marker",
    `troll-map-marker--${markerCategory}`,
    markerRelation && `troll-map-marker--${markerRelation}`,
    hasSearchMatch && "troll-map-marker--search-match",
  ].filter(Boolean).join(" ");
  const relationLabel = markerRelation ? `, ${getDiplomacyLabel(markerRelation)?.toLowerCase()}` : "";
  const searchLabel = hasSearchMatch ? ", résultat de recherche" : "";
  const markerAriaLabel = `Case X ${location.x}, Y ${location.y} : ${location.entities.length} élément${location.entities.length > 1 ? "s" : ""}${relationLabel}${searchLabel}`;
  return (
    <button
      type="button"
      className={markerClassName}
      style={{ left: `${left}%`, top: `${top}%` }}
      aria-label={markerAriaLabel}
      onPointerEnter={(event) => onShow(location, event.currentTarget)}
      onPointerLeave={onHide}
      onFocus={(event) => onShow(location, event.currentTarget)}
      onBlur={onHide}
      onClick={(event) => onShow(location, event.currentTarget, true)}
    >
      <span className="troll-map-group-icons" aria-hidden="true">
        {categories.slice(0, 3).map((category) => (
          <span key={category}><CategoryIcon category={category} /></span>
        ))}
      </span>
      {location.entities.length > 1 && (
        <span className="troll-map-group-count" aria-hidden="true">{location.entities.length}</span>
      )}
    </button>
  );
}

function RetrievedAtLabel({ retrievedAt }: Readonly<{ retrievedAt: string | null }>) {
  if (!retrievedAt) return null;
  return (
    <span className="profile-updated">
      Dernière mise à jour : {formatProfileRetrievedAt(retrievedAt)}
    </span>
  );
}

function TrollViewLegend({ view }: Readonly<{ view: TrollView | null }>) {
  return (
    <div className="troll-view-legend" aria-label="Catégories affichées">
      {Object.entries(categoryDetails).map(([category, details]) => (
        <span key={category}><CategoryIcon category={category as TrollViewEntity["category"]} /> {details.label}</span>
      ))}
      {view?.entities.some((entity) => entity.diplomaticRelation === "ally") && (
        <span className="troll-map-legend-ally">● Alliés</span>
      )}
      {view?.entities.some((entity) => entity.diplomaticRelation === "enemy") && (
        <span className="troll-map-legend-enemy">● Ennemis</span>
      )}
    </div>
  );
}

function OriginSummary({ origin }: Readonly<{ origin: TrollView["origin"] }>) {
  return (
    <div className="troll-map-origin" aria-label="Origine de la vue">
      <strong>Origine de la vue</strong>
      <span>X {origin.x} · Y {origin.y} · N {origin.n}</span>
      {origin.horizontalSight > 0 && (
        <span>Portée horizontale : {origin.horizontalSight}</span>
      )}
    </div>
  );
}

function useGuildDirectory(guildsUrl: string) {
  const [guilds, setGuilds] = useState<string[]>([]);
  const [guildError, setGuildError] = useState("");

  useEffect(() => {
    let active = true;
    fetch(guildsUrl, { cache: "no-store" })
      .then(async (response) => {
        if (!response.ok) throw new Error(await responseError(response));
        return readJson<string[]>(response, []);
      })
      .then((directory) => {
        if (active) setGuilds(directory);
      })
      .catch((loadError: unknown) => {
        if (active) {
          setGuildError(loadError instanceof Error ? loadError.message : "Impossible de charger les guildes.");
        }
      });

    return () => { active = false; };
  }, [guildsUrl]);

  return { guilds, guildError };
}

function TrollSearchPanel({
  hasChart,
  hasView,
  trollNumberQuery,
  setTrollNumberQuery,
  trollNameQuery,
  setTrollNameQuery,
  trollGuildQuery,
  setTrollGuildQuery,
  selectedTrollGuild,
  setSelectedTrollGuild,
  filteredGuilds,
  guildError,
  trollSearchResults,
  paginatedTrollSearchResults,
  trollResultsPage,
  setTrollResultsPage,
  trollResultsPageCount,
  trollEmptyMessage,
  centerOnEntity,
}: Readonly<{
  hasChart: boolean;
  hasView: boolean;
  trollNumberQuery: string;
  setTrollNumberQuery: (value: string) => void;
  trollNameQuery: string;
  setTrollNameQuery: (value: string) => void;
  trollGuildQuery: string;
  setTrollGuildQuery: (value: string) => void;
  selectedTrollGuild: string;
  setSelectedTrollGuild: (value: string) => void;
  filteredGuilds: string[];
  guildError: string;
  trollSearchResults: TrollViewEntity[];
  paginatedTrollSearchResults: TrollViewEntity[];
  trollResultsPage: number;
  setTrollResultsPage: (page: number) => void;
  trollResultsPageCount: number;
  trollEmptyMessage: string;
  centerOnEntity: (entity: TrollViewEntity) => void;
}>) {
  return (
    <details className="troll-map-filters troll-map-search troll-map-troll-search">
      <summary>Recherche de trolls</summary>
      <div className="troll-map-filter-controls">
        <label className="troll-map-monster-family-search">
          <span>Numéro du troll</span>
          <input
            type="number"
            min="1"
            step="1"
            value={trollNumberQuery}
            onChange={(event) => {
              setTrollNumberQuery(event.currentTarget.value);
              setTrollResultsPage(1);
            }}
            placeholder="Tous les numéros"
          />
        </label>
        <label className="troll-map-monster-family-search">
          <span>Nom du troll</span>
          <input
            type="search"
            value={trollNameQuery}
            onChange={(event) => {
              setTrollNameQuery(event.currentTarget.value);
              setTrollResultsPage(1);
            }}
            placeholder="Tous les noms"
          />
        </label>
        <div className="troll-map-monster-name-search">
          <span>Guilde</span>
          <details className="troll-map-monster-name-picker">
            <summary><strong>{selectedTrollGuild || "Toutes les guildes"}</strong></summary>
            <div className="troll-map-monster-name-dropdown">
              <input
                type="search"
                value={trollGuildQuery}
                onChange={(event) => {
                  setTrollGuildQuery(event.currentTarget.value);
                  setSelectedTrollGuild("");
                  setTrollResultsPage(1);
                }}
                placeholder="Filtrer les guildes…"
                aria-label="Filtrer les guildes"
              />
              <div className="troll-map-monster-name-options" role="listbox" aria-label="Guildes">
                <button
                  type="button"
                  role="option"
                  aria-selected={!selectedTrollGuild}
                  onClick={(event) => {
                    setSelectedTrollGuild("");
                    setTrollGuildQuery("");
                    setTrollResultsPage(1);
                    event.currentTarget.closest("details")?.removeAttribute("open");
                  }}
                >
                  Toutes les guildes
                </button>
                {filteredGuilds.map((guild) => (
                  <button
                    type="button"
                    role="option"
                    aria-selected={selectedTrollGuild === guild}
                    key={guild}
                    onClick={(event) => {
                      setSelectedTrollGuild(guild);
                      setTrollGuildQuery("");
                      setTrollResultsPage(1);
                      event.currentTarget.closest("details")?.removeAttribute("open");
                    }}
                  >
                    {guild}
                  </button>
                ))}
                {filteredGuilds.length === 0 && (
                  <span className="troll-map-search-empty">Aucune guilde correspondante.</span>
                )}
              </div>
            </div>
          </details>
        </div>
        {guildError && <p className="profile-refresh-error" role="alert">{guildError}</p>}
        {!hasChart && <p className="troll-map-search-empty">Chargez la vue pour rechercher des trolls.</p>}
        {hasView && (
          <section className="troll-map-search-results" aria-labelledby="troll-map-troll-results-heading">
            <h4 id="troll-map-troll-results-heading">
              Résultats de recherche <span>{trollSearchResults.length}</span>
            </h4>
            {trollSearchResults.length > 0 ? (
              <>
                <ul>
                  {paginatedTrollSearchResults.map((entity, index) => (
                    <li key={`${entity.id}-${index}`}>
                      <button
                        type="button"
                        className="troll-map-search-result"
                        onClick={() => centerOnEntity(entity)}
                        aria-label={`Centrer la carte sur ${getEntityName(entity)}, troll numéro ${entity.id}, X ${entity.x}, Y ${entity.y}`}
                      >
                        <strong>{getEntityName(entity)} · Troll #{entity.id}</strong>
                        {entity.guildName && <span>{entity.guildName}</span>}
                        {entity.diplomaticRelation && (
                          <span className={`troll-map-diplomacy-tag troll-map-diplomacy-tag--${entity.diplomaticRelation}`}>
                            {getDiplomacyLabel(entity.diplomaticRelation)}
                          </span>
                        )}
                        <span>X {entity.x} · Y {entity.y} · N {entity.n}</span>
                      </button>
                    </li>
                  ))}
                </ul>
                <SearchPagination
                  label="Pagination des résultats des trolls"
                  page={trollResultsPage}
                  pageCount={trollResultsPageCount}
                  onPageChange={setTrollResultsPage}
                />
              </>
            ) : (
              <p className="troll-map-search-empty">{trollEmptyMessage}</p>
            )}
          </section>
        )}
      </div>
    </details>
  );
}

function MonsterSearchPanel({
  hasChart,
  hasView,
  monsterNumberQuery,
  setMonsterNumberQuery,
  monsterNamePicker,
  selectedMonsterFamily,
  setSelectedMonsterFamily,
  setMonsterResultsPage,
  monsterFamilies,
  levelFieldset,
  monsterSearchResults,
  paginatedMonsterSearchResults,
  monsterResultsPage,
  monsterResultsPageCount,
  monsterEmptyMessage,
  centerOnEntity,
}: Readonly<{
  hasChart: boolean;
  hasView: boolean;
  monsterNumberQuery: string;
  setMonsterNumberQuery: (value: string) => void;
  monsterNamePicker: ComponentProps<typeof MonsterNamePicker>;
  selectedMonsterFamily: string;
  setSelectedMonsterFamily: (value: string) => void;
  setMonsterResultsPage: (page: number) => void;
  monsterFamilies: string[];
  levelFieldset: ComponentProps<typeof MonsterLevelFieldset>;
  monsterSearchResults: TrollViewEntity[];
  paginatedMonsterSearchResults: TrollViewEntity[];
  monsterResultsPage: number;
  monsterResultsPageCount: number;
  monsterEmptyMessage: string;
  centerOnEntity: (entity: TrollViewEntity) => void;
}>) {
  return (
    <details className="troll-map-filters troll-map-search troll-map-monster-search">
      <summary>Recherche de monstres</summary>
      <div className="troll-map-filter-controls">
        <label className="troll-map-monster-family-search">
          <span>Numéro du monstre</span>
          <input
            type="number"
            min="1"
            step="1"
            value={monsterNumberQuery}
            onChange={(event) => {
              setMonsterNumberQuery(event.currentTarget.value);
              setMonsterResultsPage(1);
            }}
            placeholder="Tous les numéros"
            disabled={!hasView}
          />
        </label>
        <MonsterNamePicker {...monsterNamePicker} />
        <label className="troll-map-monster-family-search">
          <span>Famille du monstre</span>
          <select
            value={selectedMonsterFamily}
            onChange={(event) => {
              setSelectedMonsterFamily(event.currentTarget.value);
              setMonsterResultsPage(1);
            }}
            disabled={!hasView}
          >
            <option value="">Toutes les familles</option>
            {monsterFamilies.map((family) => <option key={family} value={family}>{family}</option>)}
          </select>
        </label>
        <MonsterLevelFieldset {...levelFieldset} />
        {!hasChart && <p className="troll-map-search-empty">Chargez la vue pour rechercher des monstres.</p>}
        {hasView && (
          <section className="troll-map-search-results" aria-labelledby="troll-map-search-results-heading">
            <h4 id="troll-map-search-results-heading">
              Résultats de recherche <span>{monsterSearchResults.length}</span>
            </h4>
            {monsterSearchResults.length > 0 ? (
              <>
                <ul>
                  {paginatedMonsterSearchResults.map((entity, index) => (
                    <li key={`${entity.id}-${index}`}>
                      <button
                        type="button"
                        className="troll-map-search-result"
                        onClick={() => centerOnEntity(entity)}
                        aria-label={`Centrer la carte sur ${getEntityName(entity)}, niveau ${entity.level}, X ${entity.x}, Y ${entity.y}`}
                      >
                        <strong>{getEntityName(entity)}</strong>
                        <span>Niveau {entity.level}</span>
                        <span>X {entity.x} · Y {entity.y} · N {entity.n}</span>
                      </button>
                    </li>
                  ))}
                </ul>
                <SearchPagination
                  label="Pagination des résultats des monstres"
                  page={monsterResultsPage}
                  pageCount={monsterResultsPageCount}
                  onPageChange={setMonsterResultsPage}
                />
              </>
            ) : (
              <p className="troll-map-search-empty">{monsterEmptyMessage}</p>
            )}
          </section>
        )}
      </div>
    </details>
  );
}

export default function TrollViewMap({
  viewUrl = "/api/trolls/view",
  refreshUrl = "/api/trolls/view/refresh",
  guildsUrl = "/api/trolls/view/guilds",
  heading = "Autour de vous",
}: Readonly<{
  viewUrl?: string;
  refreshUrl?: string;
  guildsUrl?: string;
  heading?: string;
}>) {
  const [view, setView] = useState<TrollView | null>(null);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState("");
  const { guilds, guildError } = useGuildDirectory(guildsUrl);
  const [pan, setPan] = useState({ x: 0, y: 0 });
  const [radius, setRadius] = useState(VIEW_RADIUS);
  const [depthMin, setDepthMin] = useState<number | null>(null);
  const [depthMax, setDepthMax] = useState<number | null>(null);
  const [monsterLevelMin, setMonsterLevelMin] = useState<number | null>(null);
  const [monsterLevelMax, setMonsterLevelMax] = useState<number | null>(null);
  const [monsterNameQuery, setMonsterNameQuery] = useState("");
  const [selectedMonsterName, setSelectedMonsterName] = useState("");
  const [selectedMonsterFamily, setSelectedMonsterFamily] = useState("");
  const [monsterNumberQuery, setMonsterNumberQuery] = useState("");
  const [monsterResultsPage, setMonsterResultsPage] = useState(1);
  const [trollNumberQuery, setTrollNumberQuery] = useState("");
  const [trollNameQuery, setTrollNameQuery] = useState("");
  const [selectedTrollGuild, setSelectedTrollGuild] = useState("");
  const [trollGuildQuery, setTrollGuildQuery] = useState("");
  const [trollResultsPage, setTrollResultsPage] = useState(1);
  const [detailLocation, setDetailLocation] = useState<TrollViewLocation | null>(null);
  const [detailPosition, setDetailPosition] = useState({ left: 12, top: 12, above: false });
  const [hoveredCell, setHoveredCell] = useState<{ x: number; y: number } | null>(null);
  const detailPinnedRef = useRef(false);
  const mapScrollRef = useRef<HTMLDivElement>(null);
  const dragStart = useRef<{ pointerId: number; clientX: number; clientY: number; panX: number; panY: number; moved: boolean } | null>(null);
  const pendingPan = useRef<{ x: number; y: number } | null>(null);
  const panFrame = useRef<number | null>(null);
  const detailCloseTimer = useRef<number | null>(null);
  const draggedClick = useRef<{ clientX: number; clientY: number; timeout: number } | null>(null);

  const refreshView = useCallback(async () => {
    setRefreshing(true);
    setError("");
    try {
      const response = await fetch(refreshUrl, { method: "POST" });
      if (!response.ok) throw new Error(await responseError(response));
      const refreshedView = await readJson<TrollView | null>(response, null);
      if (!refreshedView) throw new Error("Impossible de rafraîchir la vue.");
      setView(refreshedView);
      const defaultDepthRange = getDefaultDepthRange(refreshedView.origin.n);
      setDepthMin(defaultDepthRange.min);
      setDepthMax(defaultDepthRange.max);
      const defaultMonsterLevelRange = getMonsterLevelRange(refreshedView);
      setMonsterLevelMin(defaultMonsterLevelRange?.min ?? null);
      setMonsterLevelMax(defaultMonsterLevelRange?.max ?? null);
      setMonsterNameQuery("");
      setSelectedMonsterName("");
      setSelectedMonsterFamily("");
      setMonsterNumberQuery("");
      setTrollNumberQuery("");
      setTrollNameQuery("");
      setSelectedTrollGuild("");
      setTrollGuildQuery("");
      setTrollResultsPage(1);
      setMonsterResultsPage(1);
      setTrollNumberQuery("");
      setTrollNameQuery("");
      setSelectedTrollGuild("");
      setTrollGuildQuery("");
      setTrollResultsPage(1);
      setPan({ x: 0, y: 0 });
    } catch (refreshError) {
      setError(refreshError instanceof Error ? refreshError.message : "Impossible de récupérer la vue.");
    } finally {
      setRefreshing(false);
    }
  }, [refreshUrl]);

  useEffect(() => {
    let active = true;
    fetch(viewUrl, { cache: "no-store" })
      .then(async (response) => {
        if (!response.ok) throw new Error(await responseError(response));
        return readJson<TrollView | null>(response, null);
      })
      .then((storedView) => {
        if (active) {
          setView(storedView);
          if (storedView) {
            const defaultDepthRange = getDefaultDepthRange(storedView.origin.n);
            setDepthMin(defaultDepthRange.min);
            setDepthMax(defaultDepthRange.max);
            const defaultMonsterLevelRange = getMonsterLevelRange(storedView);
            setMonsterLevelMin(defaultMonsterLevelRange?.min ?? null);
            setMonsterLevelMax(defaultMonsterLevelRange?.max ?? null);
            setMonsterNameQuery("");
            setSelectedMonsterName("");
            setSelectedMonsterFamily("");
            setMonsterNumberQuery("");
          }
        }
      })
      .catch((loadError: unknown) => {
        if (active) {
          setError(loadError instanceof Error ? loadError.message : "Impossible de charger la vue enregistrée.");
        }
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => { active = false; };
  }, [viewUrl]);

  useEffect(() => () => {
    if (panFrame.current !== null) cancelAnimationFrame(panFrame.current);
    if (detailCloseTimer.current !== null) window.clearTimeout(detailCloseTimer.current);
    if (draggedClick.current !== null) window.clearTimeout(draggedClick.current.timeout);
  }, []);

  const locationsByCoordinate = useMemo(() => {
    if (!view) return new Map<string, { x: number; y: number; entities: TrollViewEntity[] }>();

    const locations = new Map<string, { x: number; y: number; entities: TrollViewEntity[] }>();
    for (const entity of view.entities) {
      const key = `${entity.x},${entity.y}`;
      const location = locations.get(key);
      if (location) {
        location.entities.push(entity);
      } else {
        locations.set(key, { x: entity.x, y: entity.y, entities: [entity] });
      }
    }
    return locations;
  }, [view]);

  const depthBounds = useMemo(() => {
    if (!view) return null;
    return getViewDepthRange(view);
  }, [view]);

  const monsterLevelBounds = useMemo(() => {
    if (!view) return null;
    return getMonsterLevelRange(view);
  }, [view]);

  const selectedDepthMin = clampSelection(depthMin, depthBounds);
  const selectedDepthMax = clampSelection(depthMax, depthBounds);
  const selectedMonsterLevelMin = clampSelection(monsterLevelMin, monsterLevelBounds);
  const selectedMonsterLevelMax = clampSelection(monsterLevelMax, monsterLevelBounds);

  const hasTrollSearchCriteria = Boolean(
    trollNumberQuery.trim() || trollNameQuery.trim() || selectedTrollGuild,
  );

  const monsterNames = useMemo(
    () => [...new Set(
      view?.entities.flatMap((entity) =>
        entity.category === "monstre" && entity.monsterBaseName?.trim()
          ? [entity.monsterBaseName.trim()]
          : [],
      ) ?? [],
    )].sort((left, right) => left.localeCompare(right, "fr")),
    [view],
  );
  const filteredMonsterNames = monsterNames.filter((name) =>
    normalizeSearch(name).includes(normalizeSearch(monsterNameQuery)),
  );
  const monsterFamilies = useMemo(
    () => [...new Set(
      view?.entities.flatMap((entity) =>
        entity.category === "monstre" && entity.family
          ? [entity.family]
          : [],
      ) ?? [],
    )].sort((left, right) => left.localeCompare(right, "fr")),
    [view],
  );
  const filteredGuilds = guilds.filter((guild) =>
    normalizeSearch(guild).includes(normalizeSearch(trollGuildQuery)),
  );
  const hasMonsterSearchCriteria =
    Boolean(monsterNameQuery.trim() || selectedMonsterName || selectedMonsterFamily || monsterNumberQuery.trim()) ||
    (monsterLevelBounds !== null &&
      (selectedMonsterLevelMin !== monsterLevelBounds.min ||
        selectedMonsterLevelMax !== monsterLevelBounds.max));
  const monsterEmptyMessage = hasMonsterSearchCriteria
    ? "Aucun monstre ne correspond à cette recherche."
    : "Choisissez un numéro, un nom, une famille ou une plage de niveaux pour lancer la recherche.";

  const chart = useMemo(
    () => view
      ? buildChart(view, locationsByCoordinate, pan, radius, selectedDepthMin, selectedDepthMax)
      : null,
    [view, locationsByCoordinate, pan, radius, selectedDepthMin, selectedDepthMax],
  );

  const monsterSearchResults = useMemo(
    () => hasMonsterSearchCriteria && view
      ? filterMonsterSearchResults(view.entities, {
          name: selectedMonsterName,
          family: selectedMonsterFamily,
          number: monsterNumberQuery,
          nameQuery: monsterNameQuery,
          levelMin: selectedMonsterLevelMin,
          levelMax: selectedMonsterLevelMax,
        })
      : [],
    [
      view,
      hasMonsterSearchCriteria,
      selectedMonsterName,
      selectedMonsterFamily,
      monsterNumberQuery,
      monsterNameQuery,
      selectedMonsterLevelMin,
      selectedMonsterLevelMax,
    ],
  );
  const trollSearchResults = useMemo(
    () => view && hasTrollSearchCriteria
      ? filterTrollSearchResults(view.entities, {
          number: trollNumberQuery,
          nameQuery: trollNameQuery,
          guild: selectedTrollGuild,
        })
      : [],
    [view, hasTrollSearchCriteria, trollNumberQuery, trollNameQuery, selectedTrollGuild],
  );
  const trollEmptyMessage = hasTrollSearchCriteria
    ? "Aucun troll ne correspond à cette recherche."
    : "Choisissez un numéro, un nom ou une guilde pour lancer la recherche.";
  const highlightedSearchEntities = useMemo(
    () => new Set([...monsterSearchResults, ...trollSearchResults].map(
      (entity) => `${entity.category}:${entity.id}:${entity.x},${entity.y}`,
    )),
    [monsterSearchResults, trollSearchResults],
  );
  const monsterResultsPageCount = Math.max(
    1,
    Math.ceil(monsterSearchResults.length / MONSTER_RESULTS_PAGE_SIZE),
  );
  const paginatedMonsterSearchResults = monsterSearchResults.slice(
    (monsterResultsPage - 1) * MONSTER_RESULTS_PAGE_SIZE,
    monsterResultsPage * MONSTER_RESULTS_PAGE_SIZE,
  );
  const trollResultsPageCount = Math.max(
    1,
    Math.ceil(trollSearchResults.length / TROLL_RESULTS_PAGE_SIZE),
  );
  const paginatedTrollSearchResults = trollSearchResults.slice(
    (trollResultsPage - 1) * TROLL_RESULTS_PAGE_SIZE,
    trollResultsPage * TROLL_RESULTS_PAGE_SIZE,
  );

  function startDragging(event: React.PointerEvent<HTMLElement>) {
    if (event.button !== 0 || !chart) return;
    setHoveredCell(null);
    dragStart.current = {
      pointerId: event.pointerId,
      clientX: event.clientX,
      clientY: event.clientY,
      panX: pan.x,
      panY: pan.y,
      moved: false,
    };
  }

  function dragMap(event: React.PointerEvent<HTMLElement>) {
    const start = dragStart.current;
    if (!chart) return;
    if (!start) {
      setHoveredCell((previous) => {
        const cell = getHoverCell(event, chart);
        return isSameCell(previous, cell) ? previous : cell;
      });
      return;
    }
    if (start.pointerId !== event.pointerId) return;
    if (Math.hypot(event.clientX - start.clientX, event.clientY - start.clientY) > 3) {
      if (!start.moved) event.currentTarget.setPointerCapture(event.pointerId);
      start.moved = true;
    }
    const bounds = event.currentTarget.getBoundingClientRect();
    pendingPan.current = {
      x: start.panX - ((event.clientX - start.clientX) / bounds.width) * chart.xSpan,
      y: start.panY + ((event.clientY - start.clientY) / bounds.height) * chart.ySpan,
    };
    panFrame.current ??= requestAnimationFrame(() => {
      if (pendingPan.current) setPan(pendingPan.current);
      panFrame.current = null;
    });
  }

  function stopDragging(event: React.PointerEvent<HTMLElement>) {
    if (dragStart.current?.pointerId !== event.pointerId) return;
    const finishedDrag = dragStart.current.moved;
    dragStart.current = null;
    if (panFrame.current !== null) {
      cancelAnimationFrame(panFrame.current);
      panFrame.current = null;
    }
    if (pendingPan.current) setPan(pendingPan.current);
    pendingPan.current = null;
    if (finishedDrag) {
      if (draggedClick.current !== null) window.clearTimeout(draggedClick.current.timeout);
      const position = { clientX: event.clientX, clientY: event.clientY, timeout: 0 };
      position.timeout = window.setTimeout(() => {
        if (draggedClick.current === position) draggedClick.current = null;
      }, 0);
      draggedClick.current = position;
    }
  }

  function showLocationDetails(location: TrollViewLocation, anchor: HTMLButtonElement, pin = false) {
    if (detailPinnedRef.current && !pin) return;
    if (detailCloseTimer.current !== null) {
      window.clearTimeout(detailCloseTimer.current);
      detailCloseTimer.current = null;
    }

    const bounds = anchor.getBoundingClientRect();
    const panelWidth = Math.min(340, window.innerWidth - 24);
    const panelMaxHeight = Math.min(420, window.innerHeight * 0.6);
    const above = bounds.top > panelMaxHeight + 20;
    const left = Math.max(12, Math.min(
      bounds.left + bounds.width / 2 - panelWidth / 2,
      window.innerWidth - panelWidth - 12,
    ));
    const top = above
      ? bounds.top - 8
      : Math.min(bounds.bottom + 8, window.innerHeight - panelMaxHeight - 8);

    setDetailPosition({ left, top: Math.max(8, top), above });
    setDetailLocation(location);
    if (pin) {
      detailPinnedRef.current = true;
    }
  }

  function cancelLocationDetailsClose() {
    if (detailCloseTimer.current !== null) {
      window.clearTimeout(detailCloseTimer.current);
      detailCloseTimer.current = null;
    }
  }

  function scheduleLocationDetailsClose() {
    if (detailPinnedRef.current) return;
    if (detailCloseTimer.current !== null) window.clearTimeout(detailCloseTimer.current);
    detailCloseTimer.current = window.setTimeout(() => {
      if (!detailPinnedRef.current) setDetailLocation(null);
      detailCloseTimer.current = null;
    }, 140);
  }

  function closeLocationDetails() {
    detailPinnedRef.current = false;
    setDetailLocation(null);
  }

  function recenterMap() {
    setPan({ x: 0, y: 0 });
    pendingPan.current = null;
    closeLocationDetails();
  }

  function centerOnEntity(entity: TrollViewEntity) {
    if (!view) return;
    setPan({
      x: entity.x - view.origin.x,
      y: entity.y - view.origin.y,
    });
    if (depthBounds) {
      setDepthMin(depthBounds.min);
      setDepthMax(depthBounds.max);
    }
    closeLocationDetails();
    mapScrollRef.current?.scrollIntoView({ behavior: "smooth", block: "center" });
  }

  function resetFilters() {
    setRadius(VIEW_RADIUS);
    if (view) {
      const defaultDepthRange = getDefaultDepthRange(view.origin.n);
      setDepthMin(defaultDepthRange.min);
      setDepthMax(defaultDepthRange.max);
      const defaultMonsterLevelRange = getMonsterLevelRange(view);
      setMonsterLevelMin(defaultMonsterLevelRange?.min ?? null);
      setMonsterLevelMax(defaultMonsterLevelRange?.max ?? null);
      setMonsterNameQuery("");
      setSelectedMonsterName("");
      setSelectedMonsterFamily("");
      setMonsterNumberQuery("");
      setMonsterResultsPage(1);
      setTrollNumberQuery("");
      setTrollNameQuery("");
      setSelectedTrollGuild("");
      setTrollGuildQuery("");
      setTrollResultsPage(1);
    } else {
      setDepthMin(null);
      setDepthMax(null);
      setMonsterLevelMin(null);
      setMonsterLevelMax(null);
      setMonsterNameQuery("");
      setSelectedMonsterName("");
      setSelectedMonsterFamily("");
      setMonsterNumberQuery("");
      setMonsterResultsPage(1);
      setTrollNumberQuery("");
      setTrollNameQuery("");
      setSelectedTrollGuild("");
      setTrollGuildQuery("");
      setTrollResultsPage(1);
    }
  }

  const depthSliderMax = depthBounds ? depthBounds.max - depthBounds.min : 0;
  const monsterLevelSliderMax = monsterLevelBounds
    ? monsterLevelBounds.max - monsterLevelBounds.min
    : 0;
  const depthFrom = depthBounds && selectedDepthMax !== null
    ? depthBounds.max - selectedDepthMax
    : 0;
  const depthTo = depthBounds && selectedDepthMin !== null
    ? depthBounds.max - selectedDepthMin
    : 0;
  const monsterLevelFrom = monsterLevelBounds && selectedMonsterLevelMin !== null
    ? selectedMonsterLevelMin - monsterLevelBounds.min
    : 0;
  const monsterLevelTo = monsterLevelBounds && selectedMonsterLevelMax !== null
    ? selectedMonsterLevelMax - monsterLevelBounds.min
    : 0;
  const detailEntitiesByLevel = useMemo(
    () => detailLocation ? groupEntitiesByLevel(detailLocation.entities) : [],
    [detailLocation],
  );

  function setDepthHandle(handle: "from" | "to", selectedDepth: number) {
    if (!depthBounds) return;
    if (handle === "from") {
      setDepthMax(depthBounds.max - Math.min(depthTo, Math.max(0, selectedDepth)));
    } else {
      setDepthMin(depthBounds.max - Math.max(depthFrom, Math.min(depthSliderMax, selectedDepth)));
    }
  }

  function moveDepthHandle(
    handle: "from" | "to",
    event: React.PointerEvent<HTMLButtonElement>,
  ) {
    const value = getPointerSliderValue(event, depthSliderMax);
    if (value !== null) setDepthHandle(handle, value);
  }

  function handleDepthKeyDown(
    handle: "from" | "to",
    event: React.KeyboardEvent<HTMLButtonElement>,
  ) {
    const nextValue = getSliderKeyValue(
      event.key,
      handle === "from" ? depthFrom : depthTo,
      handle === "from" ? 0 : depthFrom,
      handle === "from" ? depthTo : depthSliderMax,
    );
    if (nextValue === null) return;
    event.preventDefault();
    setDepthHandle(handle, nextValue);
  }

  function setMonsterLevelHandle(handle: "from" | "to", selectedLevel: number) {
    if (!monsterLevelBounds) return;
    setMonsterResultsPage(1);
    if (handle === "from") {
      setMonsterLevelMin(monsterLevelBounds.min + Math.min(monsterLevelTo, Math.max(0, selectedLevel)));
    } else {
      setMonsterLevelMax(
        monsterLevelBounds.min +
        Math.max(monsterLevelFrom, Math.min(monsterLevelSliderMax, selectedLevel)),
      );
    }
  }

  function moveMonsterLevelHandle(
    handle: "from" | "to",
    event: React.PointerEvent<HTMLButtonElement>,
  ) {
    const value = getPointerSliderValue(event, monsterLevelSliderMax);
    if (value !== null) setMonsterLevelHandle(handle, value);
  }

  function handleMonsterLevelKeyDown(
    handle: "from" | "to",
    event: React.KeyboardEvent<HTMLButtonElement>,
  ) {
    const nextValue = getSliderKeyValue(
      event.key,
      handle === "from" ? monsterLevelFrom : monsterLevelTo,
      handle === "from" ? 0 : monsterLevelFrom,
      handle === "from" ? monsterLevelTo : monsterLevelSliderMax,
    );
    if (nextValue === null) return;
    event.preventDefault();
    setMonsterLevelHandle(handle, nextValue);
  }

  return (
    <details className="troll-view-section profile-section-details">
      <summary className="profile-section-summary">
        <span className="eyebrow">REPÉRAGE · VUE 2D</span>
        <span className="muted profile-section-description">Les présences sont placées selon leurs coordonnées X et Y ; survolez une case pour afficher les détails et le niveau N.</span>
        <div className="profile-section-meta">
          <div className="profile-refresh">
            <button
              type="button"
              className="profile-refresh-button"
              onClick={() => void refreshView()}
              disabled={loading || refreshing}
            >
              {refreshLabel(refreshing)}
            </button>
          </div>
          <RetrievedAtLabel retrievedAt={view?.retrievedAt ?? null} />
        </div>
      </summary>
      <TrollViewLegend view={view} />
      {view && <OriginSummary origin={view.origin} />}
      <details className="troll-map-filters">
        <summary>Filtres de la vue</summary>
        <div className="troll-map-filter-controls">
          <label className="troll-map-radius-filter">
            <span>Rayon X et Y <strong>{radius} cases</strong></span>
            <input
              type="range"
              min="1"
              max="50"
              step="1"
              value={radius}
              onChange={(event) => setRadius(Number(event.currentTarget.value))}
              disabled={!view}
            />
          </label>
          {depthBounds && (
            <DepthFieldset
              disabled={!view}
              selectedMin={selectedDepthMin}
              selectedMax={selectedDepthMax}
              from={depthFrom}
              to={depthTo}
              sliderMax={depthSliderMax}
              onMove={moveDepthHandle}
              onKeyDown={handleDepthKeyDown}
            />
          )}
          <button type="button" className="profile-refresh-button" onClick={resetFilters} disabled={!view}>
            Réinitialiser les filtres
          </button>
        </div>
      </details>
      {monsterLevelBounds && (
        <MonsterSearchPanel
          hasChart={Boolean(chart)}
          hasView={Boolean(view)}
          monsterNumberQuery={monsterNumberQuery}
          setMonsterNumberQuery={setMonsterNumberQuery}
          monsterNamePicker={{
            disabled: !view,
            selectedName: selectedMonsterName,
            nameQuery: monsterNameQuery,
            names: filteredMonsterNames,
            onQueryChange: (query) => {
              setMonsterNameQuery(query);
              setSelectedMonsterName("");
              setMonsterResultsPage(1);
            },
            onSelectName: (name) => {
              setSelectedMonsterName(name);
              setMonsterNameQuery("");
              setMonsterResultsPage(1);
            },
            onSelectAll: () => {
              setSelectedMonsterName("");
              setMonsterNameQuery("");
              setMonsterResultsPage(1);
            },
          }}
          selectedMonsterFamily={selectedMonsterFamily}
          setSelectedMonsterFamily={setSelectedMonsterFamily}
          setMonsterResultsPage={setMonsterResultsPage}
          monsterFamilies={monsterFamilies}
          levelFieldset={{
            disabled: !view,
            bounds: monsterLevelBounds,
            selectedMin: selectedMonsterLevelMin,
            selectedMax: selectedMonsterLevelMax,
            from: monsterLevelFrom,
            to: monsterLevelTo,
            sliderMax: monsterLevelSliderMax,
            onMove: moveMonsterLevelHandle,
            onKeyDown: handleMonsterLevelKeyDown,
          }}
          monsterSearchResults={monsterSearchResults}
          paginatedMonsterSearchResults={paginatedMonsterSearchResults}
          monsterResultsPage={monsterResultsPage}
          monsterResultsPageCount={monsterResultsPageCount}
          monsterEmptyMessage={monsterEmptyMessage}
          centerOnEntity={centerOnEntity}
        />
      )}
      {view?.entities.some((entity) => entity.category === "troll") && (
        <TrollSearchPanel
          hasChart={Boolean(chart)}
          hasView={Boolean(view)}
          trollNumberQuery={trollNumberQuery}
          setTrollNumberQuery={setTrollNumberQuery}
          trollNameQuery={trollNameQuery}
          setTrollNameQuery={setTrollNameQuery}
          trollGuildQuery={trollGuildQuery}
          setTrollGuildQuery={setTrollGuildQuery}
          selectedTrollGuild={selectedTrollGuild}
          setSelectedTrollGuild={setSelectedTrollGuild}
          filteredGuilds={filteredGuilds}
          guildError={guildError}
          trollSearchResults={trollSearchResults}
          paginatedTrollSearchResults={paginatedTrollSearchResults}
          trollResultsPage={trollResultsPage}
          setTrollResultsPage={setTrollResultsPage}
          trollResultsPageCount={trollResultsPageCount}
          trollEmptyMessage={trollEmptyMessage}
          centerOnEntity={centerOnEntity}
        />
      )}
      <p className="troll-map-instruction">
        Rayon de {radius} cases autour de l’origine de la vue.{" "}
        <span>{chart && <>Chaque maille représente {chart.gridStep} case{chart.gridStep > 1 ? "s" : ""} par côté.</>}</span>{" "}
        Faites glisser la carte pour explorer les alentours.
      </p>

      <ViewStatusMessages loading={loading} view={view} error={error} />

      {chart && view && (
        <>
          <div className="troll-map-scroll" ref={mapScrollRef}>
            <div className="troll-map-layout">
              <div className="troll-map-y-axis" aria-hidden="true">
                <strong>Y</strong>
                {chart.yTicks.map((tick) => (
                  <span key={tick.position} style={{ top: `${tick.position * 100}%` }}>{tick.value}</span>
                ))}
              </div>
              <fieldset
                className={getPlotClassName(dragStart.current !== null)}
                style={{ "--map-cells": radius * 2 } as React.CSSProperties}
                onPointerDown={startDragging}
                onPointerMove={dragMap}
                onPointerUp={stopDragging}
                onPointerCancel={stopDragging}
                onPointerLeave={() => setHoveredCell(null)}
                onClickCapture={(event) => suppressClickAfterDrag(event, draggedClick)}
                aria-label="Carte déplaçable des présences MountyHall"
              >
                <div className="troll-map-grid" aria-hidden="true">
                  {chart.xGridLines.map((line) => (
                    <span className="troll-map-grid-line troll-map-grid-line--vertical" key={`x-${line.coordinate}`} style={{ left: `${line.position * 100}%` }} />
                  ))}
                  {chart.yGridLines.map((line) => (
                    <span className="troll-map-grid-line troll-map-grid-line--horizontal" key={`y-${line.coordinate}`} style={{ top: `${line.position * 100}%` }} />
                  ))}
                </div>
                {hoveredCell && (
                  <span
                    className="troll-map-cell-position"
                    style={{
                      left: `clamp(70px, ${((hoveredCell.x - chart.xMin) / chart.xSpan) * 100}%, calc(100% - 70px))`,
                      top: `clamp(30px, ${((chart.yMax - hoveredCell.y) / chart.ySpan) * 100}%, 100%)`,
                    }}
                  >
                    X {hoveredCell.x} · Y {hoveredCell.y}
                  </span>
                )}
                {chart.locations.map((location) => (
                  <LocationMarker
                    key={`${location.x},${location.y}`}
                    location={location}
                    bounds={chart}
                    highlightedSearchEntities={highlightedSearchEntities}
                    onShow={showLocationDetails}
                    onHide={scheduleLocationDetailsClose}
                  />
                ))}
              </fieldset>
              <aside className="troll-map-center" aria-live="polite" aria-label="Centre de la vue actuellement affichée">
                <button
                  type="button"
                  className="profile-refresh-button"
                  onClick={recenterMap}
                  disabled={loading || !view}
                >
                  ◎ Recentrer
                </button>
                <strong>Centre de la vue</strong>
                <span>X {Math.round((chart.xMin + chart.xMax) / 2)}</span>
                <span>Y {Math.round((chart.yMin + chart.yMax) / 2)}</span>
                <strong>Profondeur N</strong>
                {depthBounds && (
                  <>
                    <span>De {selectedDepthMax} à {selectedDepthMin}</span>
                    <span>Amplitude : {Math.max(0, (selectedDepthMax ?? depthBounds.max) - (selectedDepthMin ?? depthBounds.min)) + 1} niveaux</span>
                  </>
                )}
              </aside>
              <div className="troll-map-x-axis" aria-hidden="true">
                {chart.xTicks.map((tick) => (
                  <span key={tick.position} style={{ left: `${tick.position * 100}%` }}>{tick.value}</span>
                ))}
                <strong>X</strong>
              </div>
            </div>
          </div>
          <p className="troll-map-caption">
            Vue actualisée le {formatProfileRetrievedAt(view.retrievedAt)}
          </p>
        </>
      )}
      {detailLocation && typeof document !== "undefined" && createPortal(
        <LocationDetailsPanel
          location={detailLocation}
          position={detailPosition}
          entitiesByLevel={detailEntitiesByLevel}
          highlightedSearchEntities={highlightedSearchEntities}
          onCancelClose={cancelLocationDetailsClose}
          onScheduleClose={scheduleLocationDetailsClose}
          onClose={closeLocationDetails}
        />,
        document.body,
      )}
    </details>
  );
}
