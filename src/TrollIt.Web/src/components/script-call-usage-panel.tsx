"use client";

import { useEffect, useState, type SubmitEvent } from "react";
import type { TrollScriptCallUsage } from "@/lib/current-user";
import { readJson } from "@/lib/read-json";

type LimitField = keyof TrollScriptCallUsage["limits"];

const categories = [
  { key: "dynamic", label: "Scripts dynamiques", limitField: "dynamicLimit", defaultLimit: 24 },
  { key: "static", label: "Scripts statiques", limitField: "staticLimit", defaultLimit: 10 },
  { key: "counters", label: "Compteurs d’appels", limitField: "counterLimit", defaultLimit: 4 },
] as const;

async function responseError(response: Response) {
  const result = await response.json().catch(() => null);
  return result?.message ?? "Une erreur est survenue. Veuillez réessayer.";
}

export default function ScriptCallUsagePanel({
  editable = false,
  trollId,
}: Readonly<{
  editable?: boolean;
  trollId?: number;
}>) {
  const [usage, setUsage] = useState<TrollScriptCallUsage | null>(null);
  const [limits, setLimits] = useState<TrollScriptCallUsage["limits"]>({
    dynamicLimit: 24,
    staticLimit: 10,
    counterLimit: 4,
  });
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const Container = editable ? "section" : "details";
  const Heading = editable ? "div" : "summary";

  useEffect(() => {
    let active = true;
    const url = trollId === undefined
      ? "/api/trolls/scripts"
      : `/api/trolls/scripts/${trollId}`;
    void fetch(url, { cache: "no-store" })
      .then(async (response) => {
        if (!response.ok) throw new Error(await responseError(response));
        return readJson<TrollScriptCallUsage | null>(response, null);
      })
      .then((result) => {
        if (!active || !result) return;
        setUsage(result);
        setLimits(result.limits);
      })
      .catch((loadError: unknown) => {
        if (active) {
          setError(loadError instanceof Error ? loadError.message : "Impossible de charger les compteurs.");
        }
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
    };
  }, [trollId]);

  async function saveLimits(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    setSaving(true);
    setError("");
    setMessage("");
    try {
      const response = await fetch("/api/trolls/scripts", {
        method: "PUT",
        headers: { "content-type": "application/json" },
        body: JSON.stringify(limits),
      });
      if (!response.ok) throw new Error(await responseError(response));
      const result = await readJson<TrollScriptCallUsage | null>(response, null);
      if (!result) throw new Error("Réponse vide du serveur.");
      setUsage(result);
      setLimits(result.limits);
      setMessage("Les limites de votre profil ont été enregistrées.");
    } catch (saveError) {
      setError(saveError instanceof Error ? saveError.message : "Impossible d’enregistrer les limites.");
    } finally {
      setSaving(false);
    }
  }

  return (
    <Container className="script-call-usage profile-section profile-section-details">
      <Heading className={editable ? "script-call-usage-heading" : "profile-section-summary"}>
        {editable ? (
          <>
            <h3>COMPTEURS · SCRIPTS</h3>
            <p className="muted">Appels effectués au cours des dernières 24 heures glissantes.</p>
          </>
        ) : (
          <>
            <span className="eyebrow">COMPTEURS · SCRIPTS</span>
            <span className="muted profile-section-description">Appels effectués au cours des dernières 24 heures glissantes.</span>
          </>
        )}
      </Heading>
      {loading ? <p className="muted"><output>Chargement des compteurs…</output></p> : null}
      {error ? <p className="form-error" role="alert">{error}</p> : null}

      {usage ? (
        <div className="script-call-usage-grid">
          {categories.map(({ key, label }) => (
            <article className="script-call-usage-card" key={key}>
              <span>{label}</span>
              <strong>{usage[key].callsLast24Hours} <small>/ {usage[key].limit}</small></strong>
            </article>
          ))}
        </div>
      ) : null}

      {editable ? (
        <form className="script-call-limits-form" onSubmit={saveLimits}>
          <p className="muted">
            Les limites par défaut suivent la documentation MountyHall : 24 appels dynamiques,
            10 statiques et 4 compteurs par 24 heures. Vous pouvez les réduire.
          </p>
          <div className="script-call-limit-fields">
            {categories.map(({ key, label, limitField, defaultLimit }) => (
              <label key={key}>
                {label} (maximum {defaultLimit})
                <input
                  type="number"
                  min={0}
                  max={defaultLimit}
                  step={1}
                  required
                  value={limits[limitField]}
                  onChange={(event) => {
                    const value = Number(event.currentTarget.value);
                    setLimits((current) => ({ ...current, [limitField]: value }));
                  }}
                />
              </label>
            ))}
          </div>
          <button className="profile-refresh-button" type="submit" disabled={saving || loading || !usage}>
            {saving ? "Enregistrement…" : "Enregistrer les limites"}
          </button>
          {message ? <p className="profile-refresh-message"><output>{message}</output></p> : null}
        </form>
      ) : null}
    </Container>
  );
}
