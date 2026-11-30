"use client";

import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { createPortal } from "react-dom";
import type { TrollView, TrollViewEntity } from "@/lib/current-user";
import { formatProfileRetrievedAt } from "@/lib/format-profile";

const categoryDetails: Record<TrollViewEntity["category"], { label: string; icon: string }> = {
  troll: { label: "Trolls", icon: "🧌" },
  monstre: { label: "Monstres", icon: "🐉" },
  tresor: { label: "Trésors", icon: "💎" },
  lieu: { label: "Lieux", icon: "🏰" },
  champignon: { label: "Champignons", icon: "🍄" },
};
const categoryOrder: Record<TrollViewEntity["category"], number> = {
  monstre: 0,
  troll: 1,
  tresor: 2,
  champignon: 3,
  lieu: 4,
};
const VIEW_RADIUS = 5;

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

function getEntityName(entity: TrollViewEntity) {
  return entity.name?.trim() || `${categoryDetails[entity.category].label.slice(0, -1)} #${entity.id}`;
}

function getDefaultDepthRange(originN: number) {
  return {
    min: Math.min(0, originN - 3),
    max: Math.min(0, originN + 3),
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

export default function TrollViewMap({
  viewUrl = "/api/auth/view",
  refreshUrl = "/api/auth/view/refresh",
  heading = "Autour de vous",
}: {
  viewUrl?: string;
  refreshUrl?: string;
  heading?: string;
}) {
  const [view, setView] = useState<TrollView | null>(null);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState("");
  const [pan, setPan] = useState({ x: 0, y: 0 });
  const [radius, setRadius] = useState(VIEW_RADIUS);
  const [depthMin, setDepthMin] = useState<number | null>(null);
  const [depthMax, setDepthMax] = useState<number | null>(null);
  const [detailLocation, setDetailLocation] = useState<TrollViewLocation | null>(null);
  const [detailPosition, setDetailPosition] = useState({ left: 12, top: 12, above: false });
  const detailPinnedRef = useRef(false);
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
      const refreshedView = await response.json() as TrollView;
      setView(refreshedView);
      const defaultDepthRange = getDefaultDepthRange(refreshedView.origin.n);
      setDepthMin(defaultDepthRange.min);
      setDepthMax(defaultDepthRange.max);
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
        return response.json() as Promise<TrollView | null>;
      })
      .then((storedView) => {
        if (active) {
          setView(storedView);
          if (storedView) {
            const defaultDepthRange = getDefaultDepthRange(storedView.origin.n);
            setDepthMin(defaultDepthRange.min);
            setDepthMax(defaultDepthRange.max);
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

  const selectedDepthMin = depthBounds
    ? Math.max(depthBounds.min, Math.min(depthBounds.max, depthMin ?? depthBounds.min))
    : depthMin;
  const selectedDepthMax = depthBounds
    ? Math.max(depthBounds.min, Math.min(depthBounds.max, depthMax ?? depthBounds.max))
    : depthMax;

  const chart = useMemo(() => {
    if (!view) return null;

    const baseXMin = view.origin.x - radius;
    const baseXMax = view.origin.x + radius;
    const baseYMin = view.origin.y - radius;
    const baseYMax = view.origin.y + radius;
    const xMin = baseXMin + pan.x;
    const xMax = baseXMax + pan.x;
    const yMin = baseYMin + pan.y;
    const yMax = baseYMax + pan.y;
    const visibleLocations = [];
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
      locations: visibleLocations,
    };
  }, [view, locationsByCoordinate, pan, radius, selectedDepthMin, selectedDepthMax]);

  function startDragging(event: React.PointerEvent<HTMLDivElement>) {
    if (event.button !== 0 || !chart) return;
    dragStart.current = {
      pointerId: event.pointerId,
      clientX: event.clientX,
      clientY: event.clientY,
      panX: pan.x,
      panY: pan.y,
      moved: false,
    };
  }

  function dragMap(event: React.PointerEvent<HTMLDivElement>) {
    const start = dragStart.current;
    if (!start || start.pointerId !== event.pointerId || !chart) return;
    if (Math.hypot(event.clientX - start.clientX, event.clientY - start.clientY) > 3) {
      if (!start.moved) event.currentTarget.setPointerCapture(event.pointerId);
      start.moved = true;
    }
    const bounds = event.currentTarget.getBoundingClientRect();
    pendingPan.current = {
      x: start.panX - ((event.clientX - start.clientX) / bounds.width) * chart.xSpan,
      y: start.panY + ((event.clientY - start.clientY) / bounds.height) * chart.ySpan,
    };
    if (panFrame.current === null) {
      panFrame.current = requestAnimationFrame(() => {
        if (pendingPan.current) setPan(pendingPan.current);
        panFrame.current = null;
      });
    }
  }

  function stopDragging(event: React.PointerEvent<HTMLDivElement>) {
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

  function resetFilters() {
    setRadius(VIEW_RADIUS);
    if (view) {
      const defaultDepthRange = getDefaultDepthRange(view.origin.n);
      setDepthMin(defaultDepthRange.min);
      setDepthMax(defaultDepthRange.max);
    } else {
      setDepthMin(null);
      setDepthMax(null);
    }
  }

  const depthSliderMax = depthBounds ? depthBounds.max - depthBounds.min : 0;
  const depthFrom = depthBounds && selectedDepthMax !== null
    ? depthBounds.max - selectedDepthMax
    : 0;
  const depthTo = depthBounds && selectedDepthMin !== null
    ? depthBounds.max - selectedDepthMin
    : 0;
  const detailEntitiesByLevel = useMemo(() => {
    if (!detailLocation) return [];
    const entitiesByLevel = new Map<number, TrollViewEntity[]>();
    for (const entity of detailLocation.entities) {
      const entities = entitiesByLevel.get(entity.n) ?? [];
      entities.push(entity);
      entitiesByLevel.set(entity.n, entities);
    }
    return [...entitiesByLevel.entries()]
      .sort(([levelA], [levelB]) => levelB - levelA)
      .map(([level, entities]) => ({
        level,
        entities: entities.sort(
          (entityA, entityB) => categoryOrder[entityA.category] - categoryOrder[entityB.category],
        ),
      }));
  }, [detailLocation]);

  function setDepthHandle(handle: "from" | "to", selectedDepth: number) {
    if (handle === "from") {
      if (depthBounds) setDepthMax(depthBounds.max - Math.min(depthTo, Math.max(0, selectedDepth)));
    } else {
      if (depthBounds) setDepthMin(depthBounds.max - Math.max(depthFrom, Math.min(depthSliderMax, selectedDepth)));
    }
  }

  function moveDepthHandle(
    handle: "from" | "to",
    event: React.PointerEvent<HTMLButtonElement>,
  ) {
    if (!event.currentTarget.hasPointerCapture(event.pointerId)) return;
    const track = event.currentTarget.parentElement;
    if (!track) return;
    const bounds = track.getBoundingClientRect();
    const position = Math.max(0, Math.min(1, (event.clientX - bounds.left) / bounds.width));
    setDepthHandle(handle, Math.round(position * depthSliderMax));
  }

  function handleDepthKeyDown(
    handle: "from" | "to",
    event: React.KeyboardEvent<HTMLButtonElement>,
  ) {
    const currentDepth = handle === "from" ? depthFrom : depthTo;
    const lowerBound = handle === "from" ? 0 : depthFrom;
    const upperBound = handle === "from" ? depthTo : depthSliderMax;
    let nextDepth: number;
    switch (event.key) {
      case "ArrowLeft":
      case "ArrowDown":
        nextDepth = currentDepth - 1;
        break;
      case "ArrowRight":
      case "ArrowUp":
        nextDepth = currentDepth + 1;
        break;
      case "Home":
        nextDepth = lowerBound;
        break;
      case "End":
        nextDepth = upperBound;
        break;
      default:
        return;
    }
    event.preventDefault();
    setDepthHandle(handle, Math.max(lowerBound, Math.min(upperBound, nextDepth)));
  }

  return (
    <section className="troll-view-section" aria-labelledby="troll-view-heading">
      <div className="troll-view-heading">
        <div>
          <span className="eyebrow">REPÉRAGE · VUE 2D</span>
          <h3 id="troll-view-heading">{heading}</h3>
          <p className="muted">Les présences sont placées selon leurs coordonnées X et Y ; survolez une case pour afficher les détails et le niveau N.</p>
        </div>
        <div className="troll-view-actions">
          <button
            type="button"
            className="profile-refresh-button"
            onClick={recenterMap}
            disabled={loading || !view}
          >
            ◎ Recentrer
          </button>
          <button
            type="button"
            className="profile-refresh-button"
            onClick={() => void refreshView()}
            disabled={loading || refreshing}
          >
            {refreshing ? "Actualisation…" : "↻ Actualiser la vue"}
          </button>
        </div>
      </div>

      <div className="troll-view-legend" aria-label="Catégories affichées">
        {Object.entries(categoryDetails).map(([category, details]) => (
          <span key={category}><span aria-hidden="true">{details.icon}</span> {details.label}</span>
        ))}
      </div>
      {view && (
        <div className="troll-map-origin" aria-label="Origine de la vue">
          <strong>Origine de la vue</strong>
          <span>X {view.origin.x} · Y {view.origin.y} · N {view.origin.n}</span>
          {view.origin.horizontalSight > 0 && (
            <span>Portée horizontale : {view.origin.horizontalSight}</span>
          )}
        </div>
      )}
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
            <fieldset className="troll-map-depth-filter" disabled={!view}>
              <legend>Profondeur N</legend>
              <div className="troll-map-depth-values" aria-live="polite">
                <span>De <strong>{selectedDepthMax}</strong></span>
                <span>à <strong>{selectedDepthMin}</strong></span>
              </div>
              <div
                className="troll-map-depth-range"
                style={{
                  "--depth-start": `${(depthFrom / Math.max(1, depthSliderMax)) * 100}%`,
                  "--depth-end": `${(depthTo / Math.max(1, depthSliderMax)) * 100}%`,
                } as React.CSSProperties}
              >
                <span className="troll-map-depth-track" aria-hidden="true" />
                <span className="troll-map-depth-selection" aria-hidden="true" />
                <button
                  type="button"
                  className="troll-map-depth-thumb"
                  style={{ left: `${(depthFrom / Math.max(1, depthSliderMax)) * 100}%` }}
                  role="slider"
                  aria-label="Profondeur de, limite la moins profonde"
                  aria-valuemin={0}
                  aria-valuemax={depthTo}
                  aria-valuenow={depthFrom}
                  onPointerDown={(event) => {
                    event.preventDefault();
                    event.currentTarget.setPointerCapture(event.pointerId);
                  }}
                  onPointerMove={(event) => moveDepthHandle("from", event)}
                  onPointerUp={(event) => event.currentTarget.releasePointerCapture(event.pointerId)}
                  onPointerCancel={(event) => event.currentTarget.releasePointerCapture(event.pointerId)}
                  onKeyDown={(event) => handleDepthKeyDown("from", event)}
                />
                <button
                  type="button"
                  className="troll-map-depth-thumb"
                  style={{ left: `${(depthTo / Math.max(1, depthSliderMax)) * 100}%` }}
                  role="slider"
                  aria-label="Profondeur à, limite la plus profonde"
                  aria-valuemin={depthFrom}
                  aria-valuemax={depthSliderMax}
                  aria-valuenow={depthTo}
                  onPointerDown={(event) => {
                    event.preventDefault();
                    event.currentTarget.setPointerCapture(event.pointerId);
                  }}
                  onPointerMove={(event) => moveDepthHandle("to", event)}
                  onPointerUp={(event) => event.currentTarget.releasePointerCapture(event.pointerId)}
                  onPointerCancel={(event) => event.currentTarget.releasePointerCapture(event.pointerId)}
                  onKeyDown={(event) => handleDepthKeyDown("to", event)}
                />
              </div>
            </fieldset>
          )}
          <button type="button" className="profile-refresh-button" onClick={resetFilters} disabled={!view}>
            Réinitialiser les filtres
          </button>
        </div>
      </details>
      <p className="troll-map-instruction">Rayon de {radius} cases autour de l’origine de la vue. Faites glisser la carte pour explorer les alentours.</p>

      {error && <p className="profile-refresh-error troll-view-error" role="alert">{error}</p>}
      {loading && <p className="troll-view-state" role="status">Chargement de la vue enregistrée…</p>}
      {!loading && !view && !error && (
        <p className="troll-view-state">La vue n’a pas encore été récupérée. Utilisez le bouton pour la charger une première fois.</p>
      )}

      {chart && view && (
        <>
          <div className="troll-map-scroll">
            <div className="troll-map-layout">
              <div className="troll-map-y-axis" aria-hidden="true">
                <strong>Y</strong>
                {chart.yTicks.map((tick, index) => (
                  <span key={index} style={{ top: `${tick.position * 100}%` }}>{tick.value}</span>
                ))}
              </div>
              <div
                className={`troll-map-plot${dragStart.current ? " troll-map-plot--dragging" : ""}`}
                onPointerDown={startDragging}
                onPointerMove={dragMap}
                onPointerUp={stopDragging}
                onPointerCancel={stopDragging}
                onClickCapture={(event) => {
                  const drag = draggedClick.current;
                  if (drag && Math.hypot(event.clientX - drag.clientX, event.clientY - drag.clientY) < 3) {
                    event.preventDefault();
                    event.stopPropagation();
                    window.clearTimeout(drag.timeout);
                    draggedClick.current = null;
                  }
                }}
                role="group"
                aria-label="Carte déplaçable des présences MountyHall"
              >
                <div className="troll-map-grid" aria-hidden="true">
                  {chart.xTicks.map((tick, index) => (
                    <span className="troll-map-grid-line troll-map-grid-line--vertical" key={`x-${index}`} style={{ left: `${tick.position * 100}%` }} />
                  ))}
                  {chart.yTicks.map((tick, index) => (
                    <span className="troll-map-grid-line troll-map-grid-line--horizontal" key={`y-${index}`} style={{ top: `${tick.position * 100}%` }} />
                  ))}
                </div>
                {chart.locations.map((location) => {
                  const left = ((location.x - chart.xMin) / (chart.xMax - chart.xMin)) * 100;
                  const top = ((chart.yMax - location.y) / (chart.yMax - chart.yMin)) * 100;
                  const categories = [...new Set(location.entities.map((entity) => entity.category))];
                  const markerCategory = categories.length === 1 ? categories[0] : "group";
                  return (
                    <button
                      type="button"
                      className={`troll-map-marker troll-map-marker--${markerCategory}`}
                      key={`${location.x},${location.y}`}
                      style={{ left: `${left}%`, top: `${top}%` }}
                      aria-label={`Case X ${location.x}, Y ${location.y} : ${location.entities.length} élément${location.entities.length > 1 ? "s" : ""}`}
                      onPointerEnter={(event) => showLocationDetails(location, event.currentTarget)}
                      onPointerLeave={scheduleLocationDetailsClose}
                      onFocus={(event) => showLocationDetails(location, event.currentTarget)}
                      onBlur={scheduleLocationDetailsClose}
                      onClick={(event) => showLocationDetails(location, event.currentTarget, true)}
                    >
                      <span className="troll-map-group-icons" aria-hidden="true">
                        {categories.slice(0, 3).map((category) => (
                          <span key={category}>{categoryDetails[category].icon}</span>
                        ))}
                      </span>
                      {location.entities.length > 1 && (
                        <span className="troll-map-group-count" aria-hidden="true">{location.entities.length}</span>
                      )}
                    </button>
                  );
                })}
              </div>
              <aside className="troll-map-center" aria-live="polite" aria-label="Centre de la vue actuellement affichée">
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
                {chart.xTicks.map((tick, index) => (
                  <span key={index} style={{ left: `${tick.position * 100}%` }}>{tick.value}</span>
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
        <div
          className="troll-map-details-panel"
          style={{
            left: `${detailPosition.left}px`,
            top: `${detailPosition.top}px`,
            transform: detailPosition.above ? "translateY(-100%)" : undefined,
          }}
          role="region"
          aria-label={`Éléments sur la case X ${detailLocation.x}, Y ${detailLocation.y}`}
          onPointerEnter={() => {
            if (detailCloseTimer.current !== null) {
              window.clearTimeout(detailCloseTimer.current);
              detailCloseTimer.current = null;
            }
          }}
          onPointerLeave={scheduleLocationDetailsClose}
          onFocusCapture={() => {
            if (detailCloseTimer.current !== null) {
              window.clearTimeout(detailCloseTimer.current);
              detailCloseTimer.current = null;
            }
          }}
          onBlurCapture={(event) => {
            if (!(event.relatedTarget instanceof Node) || !event.currentTarget.contains(event.relatedTarget)) {
              scheduleLocationDetailsClose();
            }
          }}
        >
          <div className="troll-map-details-heading">
            <strong>Case X {detailLocation.x} · Y {detailLocation.y}</strong>
            <span>{detailLocation.entities.length} élément{detailLocation.entities.length > 1 ? "s" : ""}</span>
            <button
              type="button"
              aria-label="Fermer le détail de la case"
              onClick={closeLocationDetails}
            >×</button>
          </div>
          <div className="troll-map-tooltip-items">
            {detailEntitiesByLevel.map(({ level, entities }) => (
              <section className="troll-map-details-level" key={level} aria-label={`Niveau ${level}`}>
                <strong>N {level}</strong>
                {entities.map((entity, index) => {
                  const details = categoryDetails[entity.category];
                  return (
                    <div className="troll-map-tooltip-item" key={`${entity.category}-${entity.id}-${index}`}>
                      <span>{details.icon} {getEntityName(entity)} · {details.label} #{entity.id}</span>
                      {entity.category === "troll" && entity.shortRaceName && (
                        <span
                          className="shared-troll-tag troll-map-race-tag"
                          data-race={entity.shortRaceName}
                          data-tooltip={`${entity.race ?? "Race inconnue"}${entity.level != null ? ` · Niveau ${entity.level}` : ""}`}
                          aria-label={`${entity.race ?? "Race inconnue"}${entity.level != null ? `, niveau ${entity.level}` : ""}`}
                          tabIndex={0}
                        >
                          {entity.shortRaceName}{entity.level != null ? ` ${entity.level}` : ""}
                        </span>
                      )}
                      {entity.category === "troll" && entity.guildName && (
                        <small>Guilde : {entity.guildName}</small>
                      )}
                    </div>
                  );
                })}
              </section>
            ))}
          </div>
        </div>,
        document.body,
      )}
    </section>
  );
}
