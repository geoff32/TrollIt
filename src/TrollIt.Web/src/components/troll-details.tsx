import type { TrollBonusMalus, TrollCharacteristic, TrollEquipment, TrollProfile, TrollTalent } from "@/lib/current-user";
import RefreshBonusMalusesButton from "@/components/refresh-bonus-maluses-button";
import RefreshEquipmentButton from "@/components/refresh-equipment-button";
import { formatProfileRetrievedAt } from "@/lib/format-profile";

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

function EquipmentList({ equipment }: { equipment: TrollEquipment[] }) {
  if (!equipment.length) {
    return <p className="talent-empty">Aucun équipement enregistré.</p>;
  }

  const carriedEquipment = equipment
    .filter((item) => item.equipmentPosition > 0)
    .sort((left, right) => left.equipmentPosition - right.equipmentPosition);
  const otherEquipmentByType = Map.groupBy(
    equipment.filter((item) => item.equipmentPosition <= 0),
    (item) => item.type || "Autre",
  );
  const renderItem = (item: TrollEquipment, index: number, equipped: boolean) => {
    return (
      <article
        className={`talent-card equipment-card${equipped ? " equipment-card--equipped" : ""}`}
        key={`${item.id}-${index}`}
      >
        <div className="equipment-card-heading">
          <strong>{item.name || "Équipement sans nom"}</strong>
          {item.magic && <strong className="equipment-magic">{item.magic}</strong>}
        </div>
        <dl>
          <div>
            <dt>Emplacement</dt>
            <dd>{item.equipmentPositionName}</dd>
          </div>
          <div>
            <dt>Identification</dt>
            <dd>{item.isIdentified ? "Identifié" : "Non identifié"}</dd>
          </div>
          <div>
            <dt>Poids (min)</dt>
            <dd>{item.weight ? `${item.weight} min` : "—"}</dd>
          </div>
          <div>
            <dt>Solidité</dt>
            <dd>{item.solidity || "—"}</dd>
          </div>
          {item.description && (
            <div className="equipment-description">
              <dt>Description</dt>
              <dd>{item.description}</dd>
            </div>
          )}
        </dl>
      </article>
    );
  };

  return (
    <section className="equipment-list" aria-label="Équipements du troll">
      {carriedEquipment.length > 0 && (
        <div className="equipment-section">
          <h4 className="equipment-section-heading">Équipement porté</h4>
          <div className="talent-grid">
            {carriedEquipment.map((item, index) => renderItem(item, index, true))}
          </div>
        </div>
      )}
      {[...otherEquipmentByType.entries()].map(([type, items]) => (
        <details className="equipment-type" key={type}>
          <summary>{type} <span>{items.length}</span></summary>
          <div className="talent-grid">
            {items.map((item, index) => renderItem(item, index, false))}
          </div>
        </details>
      ))}
    </section>
  );
}

export default function TrollDetails({
  characteristics,
  skills,
  spells,
  bonusMaluses,
  bonusMalusTrollId,
  onBonusMalusesRefreshed,
  equipment,
  equipmentRetrievedAt,
  equipmentTrollId,
  onEquipmentRefreshed,
  includeHealthCharacteristics = false,
  emptyTalentMessage = "Aucun talent.",
}: {
  characteristics: TrollProfile["characteristics"];
  skills: TrollTalent[] | undefined;
  spells: TrollTalent[] | undefined;
  bonusMaluses: TrollBonusMalus[] | undefined;
  bonusMalusTrollId?: number;
  onBonusMalusesRefreshed?: (bonusMaluses: TrollBonusMalus[]) => void | Promise<void>;
  equipment: TrollEquipment[] | undefined;
  equipmentRetrievedAt?: string | null;
  equipmentTrollId?: number;
  onEquipmentRefreshed?: (equipment: TrollEquipment[], retrievedAt: string) => void | Promise<void>;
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

      <div className="bonus-maluses-heading">
        <h3 className="characteristics-heading">Équipement</h3>
        <RefreshEquipmentButton
          trollId={equipmentTrollId}
          onRefreshed={onEquipmentRefreshed}
        />
      </div>
      <p className="muted">Dernière mise à jour : {formatProfileRetrievedAt(equipmentRetrievedAt ?? undefined)}</p>
      <EquipmentList equipment={equipment ?? []} />
    </>
  );
}
