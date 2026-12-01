import type { TrollBonusMalus, TrollCharacteristic, TrollProfile, TrollTalent } from "@/lib/current-user";
import RefreshBonusMalusesButton from "@/components/refresh-bonus-maluses-button";

const characteristicLabels: [keyof TrollProfile["characteristics"], string][] = [
  ["attack", "Attaque"],
  ["dodge", "Esquive"],
  ["damage", "Dégâts"],
  ["regeneration", "Régénération"],
  ["maximumHealth", "Points de vie maximum"],
  ["currentHealth", "Points de vie actuels"],
  ["sight", "Vue"],
  ["magicResistance", "Résistance magique"],
  ["magicMastery", "Maîtrise magique"],
  ["armor", "Armure"],
  ["delay", "Durée du tour"],
  ["weight", "Poids"],
  ["concentration", "Concentration"],
];

function formatDuration(minutes: number) {
  const totalMinutes = Math.abs(Math.round(minutes));
  const hours = Math.floor(totalMinutes / 60);
  const remainingMinutes = totalMinutes % 60;
  return `${hours.toString().padStart(2, "0")}h${remainingMinutes.toString().padStart(2, "0")}`;
}

function formatInteger(value: number) {
  return Math.round(value).toString();
}

function formatSignedInteger(value: number) {
  const integer = Math.round(value);
  return `${integer >= 0 ? "+" : ""}${integer}`;
}

function formatBonuses(characteristic: TrollCharacteristic) {
  return (
    <small className="characteristic-bonuses">
      <span className="bonus-value" data-tooltip="Bonus/malus physique" aria-label="Bonus/malus physique" tabIndex={0}>
        {formatSignedInteger(characteristic.bonusMalus)}
      </span>
      {" · "}
      <span className="bonus-value" data-tooltip="Bonus/malus magique" aria-label="Bonus/malus magique" tabIndex={0}>
        {formatSignedInteger(characteristic.magicalBonusMalus)}
      </span>
    </small>
  );
}

function formatDurationBonus(value: number, label: string) {
  const signedMinutes = Math.round(value);
  const sign = signedMinutes >= 0 ? "+" : "−";
  return (
    <span className="bonus-value" data-tooltip={label} aria-label={`${label} ${sign}${formatDuration(value)}`} tabIndex={0}>
      {sign}{formatDuration(value)}
    </span>
  );
}

function formatCharacteristic(
  key: keyof TrollProfile["characteristics"],
  characteristic: TrollCharacteristic,
  weight: TrollCharacteristic,
) {
  if (key === "attack" || key === "dodge") {
    return <><strong>{formatInteger(characteristic.value)}D6</strong> {formatBonuses(characteristic)}</>;
  }
  if (key === "damage" || key === "regeneration" || key === "armor") {
    return <><strong>{formatInteger(characteristic.value)}D3</strong> {formatBonuses(characteristic)}</>;
  }
  if (key === "delay") {
    const totalWeight = weight.value + weight.bonusMalus + weight.magicalBonusMalus;
    return (
      <>
        <strong>{formatDuration(characteristic.value)}</strong>
        <small className="characteristic-bonuses">
          {formatDurationBonus(characteristic.bonusMalus, "Bonus/malus physique")}
          {" · "}{formatDurationBonus(characteristic.magicalBonusMalus, "Bonus/malus magique")}
          {" · "}Poids {formatDuration(totalWeight)}
        </small>
      </>
    );
  }
  return <><strong>{formatInteger(characteristic.value)}</strong> {formatBonuses(characteristic)}</>;
}

function TalentGrid({ talents, emptyMessage }: { talents: TrollTalent[]; emptyMessage: string }) {
  if (!talents.length) {
    return <p className="talent-empty">{emptyMessage}</p>;
  }

  return (
    <div className="talent-grid">
      {talents.map((talent) => (
        <article className="talent-card" key={talent.id}>
          <strong>{talent.name}</strong>
          <dl>
            <div>
              <dt>Maîtrise</dt>
              <dd>
                {talent.levels.length ? (
                  talent.levels.map((mastery, levelOrdinal) => (
                    <span className="talent-mastery-level" key={levelOrdinal}>
                      Niveau {levelOrdinal + 1} : {mastery}%
                    </span>
                  ))
                ) : "—"}
              </dd>
            </div>
          </dl>
        </article>
      ))}
    </div>
  );
}

function BonusMalusList({ bonusMaluses }: { bonusMaluses: TrollBonusMalus[] }) {
  if (!bonusMaluses.length) {
    return <p className="talent-empty">Aucun bonus ou malus actif.</p>;
  }

  return (
    <div className="talent-grid">
      {bonusMaluses.map((bonusMalus, index) => (
        <article className="talent-card" key={`${bonusMalus.name}-${index}`}>
          <strong>{bonusMalus.name}</strong>
          <dl>
            <div>
              <dt>Type</dt>
              <dd>{bonusMalus.type || "—"}</dd>
            </div>
            <div>
              <dt>Effet</dt>
              <dd>{bonusMalus.effect || "—"}</dd>
            </div>
            <div>
              <dt>Durée</dt>
              <dd>{bonusMalus.duration ? `${bonusMalus.duration} tours` : "—"}</dd>
            </div>
          </dl>
        </article>
      ))}
    </div>
  );
}

export default function TrollDetails({
  characteristics,
  skills,
  spells,
  bonusMaluses,
  bonusMalusTrollId,
  onBonusMalusesRefreshed,
  includeHealthCharacteristics = false,
  emptyTalentMessage = "Aucun talent.",
}: {
  characteristics: TrollProfile["characteristics"];
  skills: TrollTalent[] | undefined;
  spells: TrollTalent[] | undefined;
  bonusMaluses: TrollBonusMalus[] | undefined;
  bonusMalusTrollId?: number;
  onBonusMalusesRefreshed?: (bonusMaluses: TrollBonusMalus[]) => void | Promise<void>;
  includeHealthCharacteristics?: boolean;
  emptyTalentMessage?: string;
}) {
  const visibleCharacteristics = includeHealthCharacteristics
    ? characteristicLabels
    : characteristicLabels.filter(([key]) =>
      key !== "maximumHealth" && key !== "currentHealth" && key !== "weight",
    );

  return (
    <>
      <h3 className="characteristics-heading">Caractéristiques</h3>
      <dl className="characteristics-grid">
        {visibleCharacteristics.map(([key, label]) => (
          <div className="characteristic" key={key}>
            <dt>{label}</dt>
            <dd>{formatCharacteristic(key, characteristics[key], characteristics.weight)}</dd>
          </div>
        ))}
      </dl>

      <div className="bonus-maluses-heading">
        <h3 className="characteristics-heading">Bonus et malus actifs</h3>
        <RefreshBonusMalusesButton
          trollId={bonusMalusTrollId}
          onRefreshed={onBonusMalusesRefreshed}
        />
      </div>
      <BonusMalusList bonusMaluses={bonusMaluses ?? []} />

      <h3 className="characteristics-heading">Compétences</h3>
      <TalentGrid talents={skills ?? []} emptyMessage={emptyTalentMessage} />

      <h3 className="characteristics-heading">Sortilèges</h3>
      <TalentGrid talents={spells ?? []} emptyMessage={emptyTalentMessage} />
    </>
  );
}
