"use client";

import { useCallback, useEffect, useMemo, useRef, useState } from "react";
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
  const [guilds, setGuilds] = useState<string[]>([]);
  const [guildError, setGuildError] = useState("");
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

  const selectedDepthMin = depthBounds
    ? Math.max(depthBounds.min, Math.min(depthBounds.max, depthMin ?? depthBounds.min))
    : depthMin;
  const selectedDepthMax = depthBounds
    ? Math.max(depthBounds.min, Math.min(depthBounds.max, depthMax ?? depthBounds.max))
    : depthMax;
  const selectedMonsterLevelMin = monsterLevelBounds
    ? Math.max(monsterLevelBounds.min, Math.min(monsterLevelBounds.max, monsterLevelMin ?? monsterLevelBounds.min))
    : monsterLevelMin;
  const selectedMonsterLevelMax = monsterLevelBounds
    ? Math.max(monsterLevelBounds.min, Math.min(monsterLevelBounds.max, monsterLevelMax ?? monsterLevelBounds.max))
    : monsterLevelMax;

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
    () => hasMonsterSearchCriteria
      ? view?.entities
      .filter((entity) =>
        entity.category === "monstre" &&
        entity.level != null &&
        (!selectedMonsterFamily || entity.family === selectedMonsterFamily) &&
        (!selectedMonsterName || entity.monsterBaseName === selectedMonsterName) &&
        (!monsterNumberQuery.trim() ||
          (Number.isInteger(Number(monsterNumberQuery)) && entity.id === Number(monsterNumberQuery))) &&
        (!monsterNameQuery.trim() ||
          normalizeSearch(entity.monsterBaseName ?? "").includes(normalizeSearch(monsterNameQuery))) &&
        (selectedMonsterLevelMin === null || entity.level >= selectedMonsterLevelMin) &&
        (selectedMonsterLevelMax === null || entity.level <= selectedMonsterLevelMax),
      )
      .sort((left, right) =>
        (left.level ?? 0) - (right.level ?? 0) ||
        getEntityName(left).localeCompare(getEntityName(right), "fr"),
      ) ?? []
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
    () => {
      if (!trollNumberQuery.trim() && !trollNameQuery.trim() && !selectedTrollGuild) return [];
      return view?.entities
        .filter((entity) =>
          entity.category === "troll" &&
          (!trollNumberQuery.trim() ||
            (Number.isInteger(Number(trollNumberQuery)) && entity.id === Number(trollNumberQuery))) &&
          (!trollNameQuery.trim() ||
            normalizeSearch(entity.name ?? "").includes(normalizeSearch(trollNameQuery))) &&
          (!selectedTrollGuild ||
            entity.guildName?.split(",").some((guild) =>
              normalizeSearch(guild) === normalizeSearch(selectedTrollGuild),
            )),
        )
        .sort((left, right) =>
          getEntityName(left).localeCompare(getEntityName(right), "fr") || left.id - right.id,
        ) ?? [];
    },
    [view, trollNumberQuery, trollNameQuery, selectedTrollGuild],
  );
  const hasTrollSearchCriteria = Boolean(
    trollNumberQuery.trim() || trollNameQuery.trim() || selectedTrollGuild,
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

  function startDragging(event: React.PointerEvent<HTMLDivElement>) {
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

  function dragMap(event: React.PointerEvent<HTMLDivElement>) {
    const start = dragStart.current;
    if (!chart) return;
    if (!start) {
      if (event.pointerType === "touch" || (event.target as Element).closest(".troll-map-marker")) {
        setHoveredCell(null);
        return;
      }
      const plot = event.currentTarget;
      const bounds = plot.getBoundingClientRect();
      const x = Math.round(chart.xMin + ((event.clientX - bounds.left - plot.clientLeft) / plot.clientWidth) * chart.xSpan);
      const y = Math.round(chart.yMax - ((event.clientY - bounds.top - plot.clientTop) / plot.clientHeight) * chart.ySpan);
      if (chart.locations.some((location) => location.x === x && location.y === y)) {
        setHoveredCell(null);
      } else {
        setHoveredCell((previous) => previous?.x === x && previous.y === y ? previous : { x, y });
      }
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
    if (!event.currentTarget.hasPointerCapture(event.pointerId)) return;
    const track = event.currentTarget.parentElement;
    if (!track) return;
    const bounds = track.getBoundingClientRect();
    const position = Math.max(0, Math.min(1, (event.clientX - bounds.left) / bounds.width));
    setMonsterLevelHandle(handle, Math.round(position * monsterLevelSliderMax));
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
        <div
          className="profile-section-meta"
          onClick={(event) => event.stopPropagation()}
          onKeyDown={(event) => event.stopPropagation()}
        >
          <div className="profile-refresh">
            <button
              type="button"
              className="profile-refresh-button"
              onClick={() => void refreshView()}
              disabled={loading || refreshing}
            >
              {refreshing ? "Actualisation…" : "↻ Actualiser la vue"}
            </button>
          </div>
          {view?.retrievedAt && (
            <span className="profile-updated">
              Dernière mise à jour : {formatProfileRetrievedAt(view.retrievedAt)}
            </span>
          )}
        </div>
      </summary>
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
      {monsterLevelBounds && (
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
              disabled={!view}
            />
          </label>
          <div className="troll-map-monster-name-search">
            <span>Nom du monstre</span>
            <details className="troll-map-monster-name-picker">
              <summary><strong>{selectedMonsterName || "Tous les monstres"}</strong></summary>
              <div className="troll-map-monster-name-dropdown">
                <input
                  type="search"
                  value={monsterNameQuery}
                  onChange={(event) => {
                    setMonsterNameQuery(event.currentTarget.value);
                    setSelectedMonsterName("");
                    setMonsterResultsPage(1);
                  }}
                  placeholder="Filtrer les noms…"
                  disabled={!view}
                  aria-label="Filtrer les noms de monstres"
                />
                <div className="troll-map-monster-name-options" role="listbox" aria-label="Monstres">
                  <button
                    type="button"
                    role="option"
                    aria-selected={!selectedMonsterName}
                    onClick={(event) => {
                      setSelectedMonsterName("");
                      setMonsterNameQuery("");
                      setMonsterResultsPage(1);
                      event.currentTarget.closest("details")?.removeAttribute("open");
                    }}
                  >
                    Tous les monstres
                  </button>
                  {filteredMonsterNames.map((name) => (
                    <button
                      type="button"
                      role="option"
                      aria-selected={selectedMonsterName === name}
                      key={name}
                      onClick={(event) => {
                        setSelectedMonsterName(name);
                        setMonsterNameQuery("");
                        setMonsterResultsPage(1);
                        event.currentTarget.closest("details")?.removeAttribute("open");
                      }}
                    >
                      {name}
                    </button>
                  ))}
                  {filteredMonsterNames.length === 0 && (
                    <span className="troll-map-search-empty">Aucun nom correspondant.</span>
                  )}
                </div>
              </div>
            </details>
          </div>
          <label className="troll-map-monster-family-search">
            <span>Famille du monstre</span>
            <select
              value={selectedMonsterFamily}
              onChange={(event) => {
                setSelectedMonsterFamily(event.currentTarget.value);
                setMonsterResultsPage(1);
              }}
              disabled={!view}
            >
              <option value="">Toutes les familles</option>
              {monsterFamilies.map((family) => <option key={family} value={family}>{family}</option>)}
            </select>
          </label>
          <fieldset className="troll-map-depth-filter" disabled={!view}>
            <legend>Niveau du monstre</legend>
            <div className="troll-map-depth-values" aria-live="polite">
              <span>De <strong>{selectedMonsterLevelMin}</strong></span>
              <span>à <strong>{selectedMonsterLevelMax}</strong></span>
            </div>
            <div
              className="troll-map-depth-range"
              style={{
                "--depth-start": `${(monsterLevelFrom / Math.max(1, monsterLevelSliderMax)) * 100}%`,
                "--depth-end": `${(monsterLevelTo / Math.max(1, monsterLevelSliderMax)) * 100}%`,
              } as React.CSSProperties}
            >
              <span className="troll-map-depth-track" aria-hidden="true" />
              <span className="troll-map-depth-selection" aria-hidden="true" />
              <button
                type="button"
                className="troll-map-depth-thumb"
                style={{ left: `${(monsterLevelFrom / Math.max(1, monsterLevelSliderMax)) * 100}%` }}
                role="slider"
                aria-label="Niveau minimum des monstres"
                aria-valuemin={monsterLevelBounds.min}
                aria-valuemax={selectedMonsterLevelMax ?? monsterLevelBounds.max}
                aria-valuenow={selectedMonsterLevelMin ?? monsterLevelBounds.min}
                onPointerDown={(event) => {
                  event.preventDefault();
                  event.currentTarget.setPointerCapture(event.pointerId);
                }}
                onPointerMove={(event) => moveMonsterLevelHandle("from", event)}
                onPointerUp={(event) => event.currentTarget.releasePointerCapture(event.pointerId)}
                onPointerCancel={(event) => event.currentTarget.releasePointerCapture(event.pointerId)}
                onKeyDown={(event) => handleMonsterLevelKeyDown("from", event)}
              />
              <button
                type="button"
                className="troll-map-depth-thumb"
                style={{ left: `${(monsterLevelTo / Math.max(1, monsterLevelSliderMax)) * 100}%` }}
                role="slider"
                aria-label="Niveau maximum des monstres"
                aria-valuemin={selectedMonsterLevelMin ?? monsterLevelBounds.min}
                aria-valuemax={monsterLevelBounds.max}
                aria-valuenow={selectedMonsterLevelMax ?? monsterLevelBounds.max}
                onPointerDown={(event) => {
                  event.preventDefault();
                  event.currentTarget.setPointerCapture(event.pointerId);
                }}
                onPointerMove={(event) => moveMonsterLevelHandle("to", event)}
                onPointerUp={(event) => event.currentTarget.releasePointerCapture(event.pointerId)}
                onPointerCancel={(event) => event.currentTarget.releasePointerCapture(event.pointerId)}
                onKeyDown={(event) => handleMonsterLevelKeyDown("to", event)}
              />
            </div>
          </fieldset>
          {!chart && <p className="troll-map-search-empty">Chargez la vue pour rechercher des monstres.</p>}
          {view && (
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
                  {monsterResultsPageCount > 1 && (
                    <nav className="troll-map-search-pagination" aria-label="Pagination des résultats des monstres">
                      <button
                        type="button"
                        onClick={() => setMonsterResultsPage((page) => Math.max(1, page - 1))}
                        disabled={monsterResultsPage === 1}
                      >
                        Précédent
                      </button>
                      <span>Page {monsterResultsPage} sur {monsterResultsPageCount}</span>
                      <button
                        type="button"
                        onClick={() => setMonsterResultsPage((page) => Math.min(monsterResultsPageCount, page + 1))}
                        disabled={monsterResultsPage === monsterResultsPageCount}
                      >
                        Suivant
                      </button>
                    </nav>
                  )}
                </>
              ) : (
                <p className="troll-map-search-empty">{monsterEmptyMessage}</p>
              )}
            </section>
          )}
          </div>
        </details>
      )}
      {view?.entities.some((entity) => entity.category === "troll") && (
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
            {!chart && <p className="troll-map-search-empty">Chargez la vue pour rechercher des trolls.</p>}
            {view && (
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
                    {trollResultsPageCount > 1 && (
                      <nav className="troll-map-search-pagination" aria-label="Pagination des résultats des trolls">
                        <button
                          type="button"
                          onClick={() => setTrollResultsPage((page) => Math.max(1, page - 1))}
                          disabled={trollResultsPage === 1}
                        >
                          Précédent
                        </button>
                        <span>Page {trollResultsPage} sur {trollResultsPageCount}</span>
                        <button
                          type="button"
                          onClick={() => setTrollResultsPage((page) => Math.min(trollResultsPageCount, page + 1))}
                          disabled={trollResultsPage === trollResultsPageCount}
                        >
                          Suivant
                        </button>
                      </nav>
                    )}
                  </>
                ) : (
                  <p className="troll-map-search-empty">{trollEmptyMessage}</p>
                )}
              </section>
            )}
          </div>
        </details>
      )}
      <p className="troll-map-instruction">
        Rayon de {radius} cases autour de l’origine de la vue.{" "}
        <span>{chart && <>Chaque maille représente {chart.gridStep} case{chart.gridStep > 1 ? "s" : ""} par côté.</>}</span>{" "}
        Faites glisser la carte pour explorer les alentours.
      </p>

      {error && <p className="profile-refresh-error troll-view-error" role="alert">{error}</p>}
      {loading && <p className="troll-view-state" role="status">Chargement de la vue enregistrée…</p>}
      {!loading && !view && !error && (
        <p className="troll-view-state">La vue n’a pas encore été récupérée. Utilisez le bouton pour la charger une première fois.</p>
      )}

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
              <div
                className={`troll-map-plot${dragStart.current ? " troll-map-plot--dragging" : ""}`}
                style={{ "--map-cells": radius * 2 } as React.CSSProperties}
                onPointerDown={startDragging}
                onPointerMove={dragMap}
                onPointerUp={stopDragging}
                onPointerCancel={stopDragging}
                onPointerLeave={() => setHoveredCell(null)}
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
                {chart.locations.map((location) => {
                  const left = ((location.x - chart.xMin) / (chart.xMax - chart.xMin)) * 100;
                  const top = ((chart.yMax - location.y) / (chart.yMax - chart.yMin)) * 100;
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
                      key={`${location.x},${location.y}`}
                      style={{ left: `${left}%`, top: `${top}%` }}
                      aria-label={markerAriaLabel}
                      onPointerEnter={(event) => showLocationDetails(location, event.currentTarget)}
                      onPointerLeave={scheduleLocationDetailsClose}
                      onFocus={(event) => showLocationDetails(location, event.currentTarget)}
                      onBlur={scheduleLocationDetailsClose}
                      onClick={(event) => showLocationDetails(location, event.currentTarget, true)}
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
                })}
              </div>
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
                  const monsterLevel = entity.category === "monstre"
                    ? entity.level
                    : null;
                  const isSearchMatch = highlightedSearchEntities.has(
                    `${entity.category}:${entity.id}:${detailLocation.x},${detailLocation.y}`,
                  );
                  const raceTooltip = `${entity.race ?? "Race inconnue"}${entity.level != null ? ` · Niveau ${entity.level}` : ""}`;
                  const raceAriaLabel = `${entity.race ?? "Race inconnue"}${entity.level != null ? `, niveau ${entity.level}` : ""}`;
                  return (
                    <div
                      className={`troll-map-tooltip-item${isSearchMatch ? " troll-map-tooltip-item--search-match" : ""}`}
                      key={`${entity.category}-${entity.id}-${index}`}
                    >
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
                          tabIndex={0}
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
                })}
              </section>
            ))}
          </div>
        </div>,
        document.body,
      )}
    </details>
  );
}
