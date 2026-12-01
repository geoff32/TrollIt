import type { TrollProfile } from "@/lib/current-user";

type TrollCharacteristics = TrollProfile["characteristics"];

export function getTurnDurationMinutes(characteristics: TrollCharacteristics) {
  const { delay, weight, injuryPenaltyMinutes } = characteristics;
  return Math.max(
    delay.value,
    delay.value +
      delay.bonusMalus +
      delay.magicalBonusMalus +
      weight.value +
      weight.bonusMalus +
      weight.magicalBonusMalus +
      injuryPenaltyMinutes,
  );
}

export function formatDla(timestamp: number) {
  return new Intl.DateTimeFormat("fr-FR", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  }).format(new Date(timestamp * 1000));
}
