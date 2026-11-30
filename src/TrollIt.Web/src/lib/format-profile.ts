export function formatProfileRetrievedAt(retrievedAt?: string) {
  if (!retrievedAt) return "Indisponible";
  const date = new Date(retrievedAt);
  if (!Number.isFinite(date.getTime())) return "Indisponible";

  return new Intl.DateTimeFormat("fr-FR", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  }).format(date);
}
