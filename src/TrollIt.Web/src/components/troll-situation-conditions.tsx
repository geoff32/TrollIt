import type { TrollProfile } from "@/lib/current-user";

type Situation = TrollProfile["situation"];

function formatInteger(value: number) {
  return Math.round(value).toString();
}

function getCamouflageLabel(camouflaged: boolean, invisible: boolean) {
  if (camouflaged && invisible) return "camouflé et invisible";
  return camouflaged ? "camouflé" : "invisible";
}

function getStatusIconClassName(icon: string) {
  if (icon === "glue") return "situation-glue-icon";
  if (icon === "grounded") return "situation-grounded-icon";
  if (icon === "running") return "situation-running-icon";
  if (icon === "levitating") return "situation-levitating-icon";
  return undefined;
}

export default function TrollSituationConditions({ situation }: Readonly<{ situation?: Situation }>) {
  if (!situation) {
    return null;
  }

  const activeStatuses: { label: string; icon: string; active: boolean }[] = [
    { label: "Intangible", active: situation.intangible, icon: "intangible" },
    { label: "Glue", active: situation.glue, icon: "glue" },
    { label: "À terre", active: situation.underground, icon: "grounded" },
    { label: "Course", active: situation.course !== 0, icon: "running" },
    { label: "Lévitation", active: situation.levitation !== 0, icon: "levitating" },
  ].filter((status) => status.active);
  const retreatDirections = situation.retreatDirections.trim();
  const programmedActions = [
    situation.counterAttackCount > 0
      ? `Contre-attaques : ${formatInteger(situation.counterAttackCount)}`
      : "",
    situation.paradeCount > 0
      ? `Parades : ${formatInteger(situation.paradeCount)}`
      : "",
    retreatDirections ? `Retraites : ${retreatDirections}` : "",
  ].filter(Boolean);
  const programmedActionsDescription = programmedActions.join(" · ");

  if (
    !situation.camouflaged &&
    !situation.invisible &&
    programmedActions.length === 0 &&
    activeStatuses.length === 0
  ) {
    return null;
  }

  return (
    <div className="situation-status-badges" role="group" aria-label="État et actions programmées">
      {(situation.camouflaged || situation.invisible) && (
        <span
          className="situation-status-icon situation-status-badge"
          data-tooltip={getCamouflageLabel(situation.camouflaged, situation.invisible)}
          aria-label={getCamouflageLabel(situation.camouflaged, situation.invisible)}
          tabIndex={0}
        >
          <svg aria-hidden="true" viewBox="0 0 24 24">
            <path d="M2.5 12s3.5-6 9.5-6 9.5 6 9.5 6-3.5 6-9.5 6-9.5-6-9.5-6Z" />
            <circle cx="12" cy="12" r="2.5" />
            <path d="m3 3 18 18" />
          </svg>
        </span>
      )}
      {programmedActions.length > 0 && (
        <span
          className="situation-status-icon situation-status-badge"
          data-tooltip={programmedActionsDescription}
          aria-label={programmedActionsDescription}
          tabIndex={0}
        >
          <svg aria-hidden="true" viewBox="0 0 24 24">
            <circle cx="12" cy="12" r="7" />
            <circle cx="12" cy="12" r="3" />
            <path d="M12 1.5v2m0 17v2m10.5-10.5h-2m-17 0h-2M19.42 4.58 18 6m-12 12-1.42 1.42m14.84 0L18 18M6 6 4.58 4.58" />
          </svg>
        </span>
      )}
      {activeStatuses.map(({ label, icon }) => (
        <span
          className="situation-status-icon situation-status-badge"
          data-tooltip={label}
          aria-label={label}
          tabIndex={0}
          key={icon}
        >
          <svg
            aria-hidden="true"
            viewBox={icon === "grounded" || icon === "levitating" ? "0 0 447 447" : "0 0 24 24"}
            className={getStatusIconClassName(icon)}
          >
                {icon === "intangible" && (
                  <path d="M5 20V9a7 7 0 0 1 14 0v11l-3.5-2-3.5 2-3.5-2L5 20Z" />
                )}
                {icon === "glue" && (
                  <g transform="rotate(-45 12 12)">
                    <path d="M8 2.5h8a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2h-8a2 2 0 0 1-2-2v-9a2 2 0 0 1 2-2Z" />
                    <path d="M9 5.5h6v6H9z" />
                    <path d="M7 14.5h10v1.4H7zM8.5 17.2h7l-2.2 4.5h-2.6l-2.2-4.5Z" />
                    <path d="M12 21.7s-1.8 1.8-1.8 2.4a1.8 1.8 0 0 0 3.6 0c0-.6-1.8-2.4-1.8-2.4Z" />
                  </g>
                )}
                {icon === "grounded" && (
                  <>
                    <circle cx="138" cy="127" r="27" />
                    <path d="m133 190 73-43 23-51m-89 94-48 18 10 54m38-72 35 46 81-27 66 34m-147-17 108 81" />
                    <path d="M70 362c27-20 62-27 99-28 41-1 87 7 125 15 36 8 55 18 54 28-2 12-43 17-92 14-50-3-99 4-137 3-38-1-63-8-64-17-1-6 5-11 15-15Z" />
                    <path d="m309 332 82-58m-70 73 91-50m-83 64 77-29" />
                  </>
                )}
                {icon === "running" && (
                  <>
                    <circle cx="17" cy="4.5" r="2.1" />
                    <path d="m14.7 7.2-4.1 6.3" />
                    <path d="m14.5 7.5-3 1.8-3.2-.1-1.5 2.3" />
                    <path d="m14.8 7.5 1.8 2.8 3.1-1.5" />
                    <path d="m10.6 13.5-2.1 3.7-4.1-2.1" />
                    <path d="m10.6 13.5 3.6 2.8.1 5" />
                  </>
                )}
                {icon === "levitating" && (
                  <>
                    <circle cx="223" cy="49" r="49" />
                    <path d="M167 111 207 99a58 58 0 0 1 32 0l41 12c12 4 20 12 24 24l18 53 48 29c13 8 25 17 31 29 3 6 1 14-4 18l-3 2-17-17c-8-8-20-10-30-5l-22 11-27-13c-8-4-15-11-18-20l-7-17v68l25 5-91 46-90-46 24-5v-68l-8 19c-3 8-9 14-17 18l-28 14-20-8c-11-4-23-1-30 7l-10 12-4-4c-5-5-6-13-2-19 6-10 17-19 29-27l28-18 20-58c4-12 12-20 24-24Z" />
                    <path d="m80 268 124 50-60 32-76-28c-13-5-20-20-16-33 4-17 16-25 28-21Z" />
                    <path d="m366 268-212 96c-12 6-17 20-11 32 6 12 20 17 32 11l190-86c16-7 24-26 16-42-3-7-8-11-15-11Z" />
                    <path d="m278 373-32 15 38 13c10 3 20-5 16-15l-4-10-18-3Z" />
                    <path d="M78 441h291a12 12 0 0 1 0 24H78a12 12 0 0 1 0-24Z" />
                  </>
                )}
          </svg>
        </span>
      ))}
    </div>
  );
}
