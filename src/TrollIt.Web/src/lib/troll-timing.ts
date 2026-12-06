import type { TrollProfile } from "@/lib/current-user";

type TrollCharacteristics = TrollProfile["characteristics"];

const BASE_TURN_MINUTES = 720;

// Total gain G after n improvements is 30n − 3n(n−1)/2; invert it to find n.
export function getTimeImprovementCount(delayValue: number) {
  const gain = BASE_TURN_MINUTES - delayValue;
  if (!Number.isFinite(gain) || gain <= 0) {
    return 0;
  }
  const discriminant = Math.max(0, 31.5 * 31.5 - 6 * gain);
  const n = Math.round((31.5 - Math.sqrt(discriminant)) / 3);
  return Math.min(11, Math.max(0, n));
}

// Reserve after n improvements is the sum of 3k for k = 0..n-1, i.e. 3n(n−1)/2.
export function getTimeReserveMinutes(delayValue: number) {
  const n = getTimeImprovementCount(delayValue);
  return (3 * n * (n - 1)) / 2;
}

export function getTurnDurationMinutes(characteristics: TrollCharacteristics) {
  const { delay, weight, injuryPenaltyMinutes } = characteristics;
  const timeReserveMinutes = getTimeReserveMinutes(delay.value);
  return Math.max(
    delay.value,
    delay.value +
      delay.bonusMalus +
      delay.magicalBonusMalus -
      timeReserveMinutes +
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
