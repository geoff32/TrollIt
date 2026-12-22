import type { TrollBonusMalus, TrollCharacteristic, TrollEquipment, TrollFly, TrollProfile, TrollTalent } from "@/lib/current-user";
import RefreshBonusMalusesButton from "@/components/refresh-bonus-maluses-button";
import RefreshEquipmentButton from "@/components/refresh-equipment-button";
import RefreshFliesButton from "@/components/refresh-flies-button";
import { formatProfileRetrievedAt } from "@/lib/format-profile";
import { getTimeReserveMinutes } from "@/lib/troll-timing";

type TrollCharacteristicKey = Exclude<keyof TrollProfile["characteristics"], "injuryPenaltyMinutes">;

const characteristicLabels: [TrollCharacteristicKey, string][] = [
  ["delay", "Durée du tour"],
  ["attack", "Attaque"],
  ["dodge", "Esquive"],
  ["damage", "Dégâts"],
  ["maximumHealth", "Points de vie"],
  ["regeneration", "Régénération"],
  ["armor", "Armure"],
  ["sight", "Vue"],
  ["magicResistance", "Résistance magique"],
  ["magicMastery", "Maîtrise magique"],
];

function formatDuration(minutes: number) {
  const totalMinutes = Math.abs(Math.round(minutes));
  const hours = Math.floor(totalMinutes / 60);
  const remainingMinutes = totalMinutes % 60;
  return `${hours.toString().padStart(2, "0")}h${remainingMinutes.toString().padStart(2, "0")}`;
}

function parseFlyAge(age: string) {
  const match = /-?\d+(?:[.,]\d+)?/.exec(age);
  return match ? Number.parseFloat(match[0].replace(",", ".")) : Number.NEGATIVE_INFINITY;
}

function FlyList({ flies }: Readonly<{ flies: TrollFly[] }>) {
  if (!flies.length) {
    return <p className="talent-empty">Aucune mouche enregistrée.</p>;
  }

  const sortedFlies = [...flies].sort((a, b) => parseFlyAge(b.age) - parseFlyAge(a.age));

  return (
    <div className="talent-grid">
      {sortedFlies.map((fly, index) => (
        <article className="talent-card" key={`${fly.id}-${index}`}>
          <strong>{fly.name || fly.type}</strong>
          <dl>
            <div>
              <dt>Nom</dt>
              <dd>{fly.name || "—"}</dd>
            </div>
            <div>
              <dt>Type</dt>
              <dd>{fly.type || "—"}</dd>
            </div>
            <div>
              <dt>Effet</dt>
              <dd>{fly.effect}</dd>
            </div>
            <div>
              <dt>Âge</dt>
              <dd>{fly.age || "—"}</dd>
            </div>
            <div>
              <dt>Présence</dt>
              <dd>{fly.presence || "—"}</dd>
            </div>
          </dl>
        </article>
      ))}
    </div>
  );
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
  key: TrollCharacteristicKey,
  characteristic: TrollCharacteristic,
  characteristics: TrollProfile["characteristics"],
) {
  if (key === "attack" || key === "dodge") {
    return <><strong>{formatInteger(characteristic.value)}D6</strong> {formatBonuses(characteristic)}</>;
  }
  if (key === "damage" || key === "regeneration" || key === "armor") {
    return <><strong>{formatInteger(characteristic.value)}D3</strong> {formatBonuses(characteristic)}</>;
  }
  if (key === "magicMastery" || key === "magicResistance") {
    const total = characteristic.value + characteristic.bonusMalus + characteristic.magicalBonusMalus;
    return (
      <>
        <strong>{formatInteger(total)}</strong>
        <small className="characteristic-bonuses">{formatInteger(characteristic.value)}</small>
        {" "}{formatBonuses(characteristic)}
      </>
    );
  }
  if (key === "delay") {
    const weight = characteristics.weight;
    const totalWeight = weight.value + weight.bonusMalus + weight.magicalBonusMalus;
    const rawDuration = characteristic.value;
    const injuryPenalty = characteristics.injuryPenaltyMinutes;
    const timeReserve = getTimeReserveMinutes(rawDuration);
    const adjustedDuration = Math.max(
      rawDuration,
      rawDuration + characteristic.bonusMalus + characteristic.magicalBonusMalus - timeReserve + totalWeight + injuryPenalty,
    );
    const weightLabel = "Poids";
    return (
      <>
        <strong>{formatDuration(adjustedDuration)}</strong>
        <small className="characteristic-bonuses">
          {formatDuration(rawDuration)}
          {" · "}{formatDurationBonus(characteristic.bonusMalus, "Bonus/malus physique")}
          {" · "}{formatDurationBonus(characteristic.magicalBonusMalus, "Bonus/malus magique")}
          {" · "}{formatDurationBonus(-timeReserve, "Réserve de temps")}
          {" · "}{formatDurationBonus(injuryPenalty, "Blessure")}
          {" · "}
          <span
            className="bonus-value"
            data-tooltip={weightLabel}
            aria-label={`${weightLabel} ${formatDuration(totalWeight)}`}
            tabIndex={0}
          >
            {formatDuration(totalWeight)}
          </span>
        </small>
      </>
    );
  }
  return <><strong>{formatInteger(characteristic.value)}</strong> {formatBonuses(characteristic)}</>;
}

function TalentGrid({ talents, emptyMessage }: Readonly<{ talents: TrollTalent[]; emptyMessage: string }>) {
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

function BonusMalusList({ bonusMaluses }: Readonly<{ bonusMaluses: TrollBonusMalus[] }>) {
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

function EquipmentList({ equipment }: Readonly<{ equipment: TrollEquipment[] }>) {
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
      <details
        className={`talent-card equipment-card${equipped ? " equipment-card--equipped" : ""}`}
        data-tooltip={item.description || undefined}
        key={`${item.id}-${index}`}
      >
        <summary className="equipment-card-summary">
          <span className="equipment-card-name">{item.isIdentified ? item.name || "Équipement sans nom" : "Non identifié"}</span>
          {item.magic && <span className="equipment-magic">{item.magic}</span>}
        </summary>
        <div className="equipment-card-details">
          <dl>
            <div>
              <dt>ID</dt>
              <dd>{item.id}</dd>
            </div>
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
        </div>
      </details>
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
  flies,
  fliesRetrievedAt,
  fliesTrollId,
  onFliesRefreshed,
  equipmentRetrievedAt,
  equipmentTrollId,
  onEquipmentRefreshed,
  includeHealthCharacteristics = false,
  includeCharacteristics = true,
  includeTalents = true,
  wrapCharacteristics = true,
  includeEquipment = true,
  includeFlies = true,
  includeBonusMaluses = true,
  profileRetrievedAt,
  emptyTalentMessage = "Aucun talent.",
}: Readonly<{
  characteristics: TrollProfile["characteristics"];
  skills: TrollTalent[] | undefined;
  spells: TrollTalent[] | undefined;
  bonusMaluses: TrollBonusMalus[] | undefined;
  bonusMalusTrollId?: number;
  onBonusMalusesRefreshed?: (bonusMaluses: TrollBonusMalus[]) => void | Promise<void>;
  equipment: TrollEquipment[] | undefined;
  flies: TrollFly[] | undefined;
  fliesRetrievedAt?: string | null;
  fliesTrollId?: number;
  onFliesRefreshed?: (flies: TrollFly[], retrievedAt: string) => void | Promise<void>;
  equipmentRetrievedAt?: string | null;
  equipmentTrollId?: number;
  onEquipmentRefreshed?: (equipment: TrollEquipment[], retrievedAt: string) => void | Promise<void>;
  includeHealthCharacteristics?: boolean;
  includeCharacteristics?: boolean;
  includeTalents?: boolean;
  wrapCharacteristics?: boolean;
  includeEquipment?: boolean;
  includeFlies?: boolean;
  includeBonusMaluses?: boolean;
  profileRetrievedAt?: string | null;
  emptyTalentMessage?: string;
}>) {
  const visibleCharacteristics = characteristicLabels.filter(([key]) =>
    includeHealthCharacteristics || key !== "maximumHealth",
  );

  return (
    <>
      {includeCharacteristics && (
        wrapCharacteristics ? (
          <details className="profile-section profile-section-details">
            <summary className="profile-section-summary">
              <span className="eyebrow">PROFIL · CARACTÉRISTIQUE</span>
              <span className="muted profile-section-description">Valeurs de combat, défense, régénération, vue et autres attributs.</span>
              {profileRetrievedAt && (
                <div className="profile-section-meta">
                  <span className="profile-updated">Dernière mise à jour : {formatProfileRetrievedAt(profileRetrievedAt)}</span>
                </div>
              )}
            </summary>
            <dl className="characteristics-grid">
              {visibleCharacteristics.map(([key, label]) => (
                <div className="characteristic" key={key}>
                  <dt>{label}</dt>
                  <dd>{formatCharacteristic(key, characteristics[key], characteristics)}</dd>
                </div>
              ))}
            </dl>
          </details>
        ) : (
          <dl className={`characteristics-grid${wrapCharacteristics ? "" : " characteristics-grid--separated"}`}>
            {visibleCharacteristics.map(([key, label]) => (
              <div className="characteristic" key={key}>
                <dt>{label}</dt>
                <dd>{formatCharacteristic(key, characteristics[key], characteristics)}</dd>
              </div>
            ))}
          </dl>
        )
      )}

      {includeFlies && (
        <details className="profile-section profile-section-details">
          <summary className="profile-section-summary">
            <span className="eyebrow">PROFIL · MOUCHES</span>
            <span className="muted profile-section-description">Mouches du troll et effets associés à leur type.</span>
            <div
              className="profile-section-meta"
              onClick={(event) => event.stopPropagation()}
              onKeyDown={(event) => event.stopPropagation()}
            >
              <RefreshFliesButton
              trollId={fliesTrollId}
              onRefreshed={onFliesRefreshed}
              />
              <span className="profile-updated">
                Dernière mise à jour : {formatProfileRetrievedAt(fliesRetrievedAt ?? undefined)}
              </span>
            </div>
          </summary>
          <FlyList flies={flies ?? []} />
        </details>
      )}

      {includeTalents && (
        <details className="profile-section profile-section-details">
          <summary className="profile-section-summary">
            <span className="eyebrow">PROFIL · TALENTS</span>
            <span className="muted profile-section-description">Maîtrises actuelles des compétences et sortilèges du troll.</span>
            {profileRetrievedAt && (
              <div className="profile-section-meta">
                <span className="profile-updated">Dernière mise à jour : {formatProfileRetrievedAt(profileRetrievedAt)}</span>
              </div>
            )}
          </summary>
          <h3 className="characteristics-heading">Compétences</h3>
          <TalentGrid talents={skills ?? []} emptyMessage={emptyTalentMessage} />

          <h3 className="characteristics-heading">Sortilèges</h3>
          <TalentGrid talents={spells ?? []} emptyMessage={emptyTalentMessage} />
        </details>
      )}

      {includeEquipment && (
        <details className="profile-section profile-section-details">
          <summary className="profile-section-summary">
            <span className="eyebrow">PROFIL · INVENTAIRE</span>
            <span className="muted profile-section-description">Objets portés, inventaire et informations d’équipement.</span>
            <div
              className="profile-section-meta"
              onClick={(event) => event.stopPropagation()}
              onKeyDown={(event) => event.stopPropagation()}
            >
              <RefreshEquipmentButton
                trollId={equipmentTrollId}
                onRefreshed={onEquipmentRefreshed}
              />
              <span className="profile-updated">
                Dernière mise à jour : {formatProfileRetrievedAt(equipmentRetrievedAt ?? undefined)}
              </span>
            </div>
          </summary>
          <EquipmentList equipment={equipment ?? []} />
        </details>
      )}

      {includeBonusMaluses && (
        <details className="profile-section profile-section-details">
          <summary className="profile-section-summary">
            <span className="eyebrow">PROFIL · EFFETS</span>
            <span className="muted profile-section-description">Effets temporaires actuellement appliqués au troll.</span>
            <div
              className="profile-section-meta"
              onClick={(event) => event.stopPropagation()}
              onKeyDown={(event) => event.stopPropagation()}
            >
              <RefreshBonusMalusesButton
                trollId={bonusMalusTrollId}
                onRefreshed={onBonusMalusesRefreshed}
              />
              {profileRetrievedAt && (
                <span className="profile-updated">
                  Dernière mise à jour : {formatProfileRetrievedAt(profileRetrievedAt)}
                </span>
              )}
            </div>
          </summary>
          <BonusMalusList bonusMaluses={bonusMaluses ?? []} />
        </details>
      )}
    </>
  );
}
