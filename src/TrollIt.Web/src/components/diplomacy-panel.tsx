"use client";

import { useCallback, useEffect, useState, type SubmitEvent } from "react";
import { readJson } from "@/lib/read-json";
import type {
  PublicGuildDiplomacyRelation,
  TrollDiplomacy,
  TrollDiplomacyRelation,
} from "@/lib/current-user";

async function responseError(response: Response) {
  const result = await response.json().catch(() => null);
  return result?.message ?? "Une erreur est survenue. Veuillez réessayer.";
}

function relationLabel(relation: "ally" | "enemy") {
  return relation === "ally" ? "Allié" : "Ennemi";
}

function targetLabel(relation: TrollDiplomacyRelation) {
  const name = relation.targetName?.trim();
  const prefix = name ? `${name} · ` : "";
  const kind = relation.targetType === "T" ? "Troll" : "Guilde";
  return `${prefix}${kind} #${relation.targetId}`;
}

export default function DiplomacyPanel() {
  const [guildRelations, setGuildRelations] = useState<PublicGuildDiplomacyRelation[]>([]);
  const [customRelations, setCustomRelations] = useState<TrollDiplomacyRelation[]>([]);
  const [targetType, setTargetType] = useState<"T" | "G">("T");
  const [targetId, setTargetId] = useState("");
  const [relation, setRelation] = useState<"ally" | "enemy">("ally");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);
  const [working, setWorking] = useState(false);

  const loadDiplomacy = useCallback(async () => {
    const response = await fetch("/api/trolls/diplomacy", { cache: "no-store" });
    if (!response.ok) throw new Error(await responseError(response));
    const diplomacy = await readJson<TrollDiplomacy>(response, { guildRelations: [], customRelations: [] } as unknown as TrollDiplomacy);
    setGuildRelations(diplomacy.guildRelations);
    setCustomRelations(diplomacy.customRelations);
  }, []);

  useEffect(() => {
    void loadDiplomacy()
      .catch((loadError: unknown) => {
        setError(loadError instanceof Error ? loadError.message : "Impossible de charger la diplomatie.");
      })
      .finally(() => setLoading(false));
  }, [loadDiplomacy]);

  async function saveRelations(relations: TrollDiplomacyRelation[]) {
    setWorking(true);
    setError("");
    try {
      const response = await fetch("/api/trolls/diplomacy", {
        method: "PUT",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({ relations }),
      });
      if (!response.ok) throw new Error(await responseError(response));
      await loadDiplomacy();
    } catch (saveError) {
      setError(saveError instanceof Error ? saveError.message : "La sauvegarde a échoué.");
    } finally {
      setWorking(false);
    }
  }

  function addRelation(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    const parsedId = Number(targetId);
    if (!Number.isSafeInteger(parsedId) || parsedId <= 0) {
      setError("Saisissez un numéro de troll ou de guilde valide.");
      return;
    }

    const updatedRelations = customRelations
      .filter((entry) => entry.targetType !== targetType || entry.targetId !== parsedId)
      .concat({ targetType, targetId: parsedId, relation })
      .sort((left, right) => left.targetType.localeCompare(right.targetType) || left.targetId - right.targetId);
    void saveRelations(updatedRelations);
    setTargetId("");
  }

  function removeRelation(target: TrollDiplomacyRelation) {
    void saveRelations(customRelations.filter((entry) =>
      entry.targetType !== target.targetType || entry.targetId !== target.targetId,
    ));
  }

  function changeRelation(target: TrollDiplomacyRelation, newRelation: "ally" | "enemy") {
    void saveRelations(customRelations.map((entry) =>
      entry.targetType === target.targetType && entry.targetId === target.targetId
        ? { ...entry, relation: newRelation }
        : entry,
    ));
  }

  return (
    <section className="diplomacy-layout" aria-label="Gestion de la diplomatie">
      {error && <p className="form-error" role="alert">{error}</p>}
      {loading ? (
        <p className="muted">Chargement de la diplomatie…</p>
      ) : (
        <>
          <section className="diplomacy-section" aria-labelledby="custom-diplomacy-heading">
            <div className="diplomacy-section-heading">
              <div>
                <span className="eyebrow">ESPACE PERSONNEL</span>
                <h2 id="custom-diplomacy-heading">Ma diplomatie personnalisée</h2>
              </div>
              <span className="diplomacy-count">{customRelations.length}</span>
            </div>
            <p className="muted">
              Vos relations personnalisées sont privées. Elles prévalent sur la diplomatie de guilde pour les cibles
              qu’elles couvrent, sans modifier la diplomatie MountyHall.
            </p>
            <form className="diplomacy-form" onSubmit={addRelation}>
              <label>
                {"Type de cible"}
                <select value={targetType} onChange={(event) => setTargetType(event.target.value as "T" | "G")}>
                  <option value="T">Troll</option>
                  <option value="G">Guilde</option>
                </select>
              </label>
              <label>
                {"Numéro"}
                <input
                  type="number"
                  min="1"
                  step="1"
                  required
                  value={targetId}
                  onChange={(event) => setTargetId(event.target.value)}
                  placeholder={targetType === "T" ? "Numéro du troll" : "Numéro de la guilde"}
                />
              </label>
              <label>
                {"Relation"}
                <select value={relation} onChange={(event) => setRelation(event.target.value as "ally" | "enemy")}>
                  <option value="ally">Allié</option>
                  <option value="enemy">Ennemi</option>
                </select>
              </label>
              <button type="submit" disabled={working}>Ajouter</button>
            </form>

            {customRelations.length === 0 ? (
              <p className="diplomacy-empty">Aucune relation personnalisée. Ajoutez un troll ou une guilde ci-dessus.</p>
            ) : (
              <ul className="custom-diplomacy-list">
                {customRelations.map((entry) => (
                  <li key={`${entry.targetType}-${entry.targetId}`}>
                    <strong>{targetLabel(entry)}</strong>
                    <select
                      className={`diplomacy-relation-select diplomacy-relation-select--${entry.relation}`}
                      aria-label={`Relation avec ${targetLabel(entry)}`}
                      value={entry.relation}
                      disabled={working}
                      onChange={(event) => changeRelation(entry, event.target.value as "ally" | "enemy")}
                    >
                      <option value="ally">Allié</option>
                      <option value="enemy">Ennemi</option>
                    </select>
                    <button type="button" disabled={working} onClick={() => removeRelation(entry)}>Retirer</button>
                  </li>
                ))}
              </ul>
            )}
          </section>

          <section className="diplomacy-section" aria-labelledby="guild-diplomacy-heading">
            <div className="diplomacy-section-heading">
              <div>
                <span className="eyebrow">MOUNTYHALL · PUBLIC</span>
                <h2 id="guild-diplomacy-heading">Diplomatie de mes guildes</h2>
              </div>
              <span className="diplomacy-count">{guildRelations.length}</span>
            </div>
            <p className="muted">
              Ces relations proviennent de la diplomatie publique de vos guildes. Elles sont consultables ici, mais
              modifiables uniquement par la guilde dans MountyHall.
            </p>
            {guildRelations.length === 0 ? (
              <p className="diplomacy-empty">Aucune diplomatie de guilde disponible pour votre troll.</p>
            ) : (
              <div className="diplomacy-table-wrap">
                <table className="diplomacy-table">
                  <thead>
                    <tr><th>Guilde</th><th>Cible</th><th>Relation</th><th>Rang</th></tr>
                  </thead>
                  <tbody>
                    {guildRelations.map((entry, index) => (
                      <tr key={`${entry.guildId}-${entry.targetType}-${entry.targetId}-${index}`}>
                        <td>{entry.guildName ?? `Guilde #${entry.guildId}`}</td>
                        <td>
                          {entry.targetName?.trim() || `${entry.targetType === "T" ? "Troll" : "Guilde"} #${entry.targetId}`}
                          <small> · {entry.targetType === "T" ? "Troll" : "Guilde"} #{entry.targetId}</small>
                        </td>
                        <td>
                          <span className={`diplomacy-status diplomacy-status--${entry.relation}`}>
                            {relationLabel(entry.relation)}
                          </span>
                          <small className="diplomacy-relation-name">{entry.relationName}</small>
                        </td>
                        <td>{entry.level}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        </>
      )}
    </section>
  );
}
