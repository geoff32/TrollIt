"use client";

import { useState } from "react";
import type { TrollFly } from "@/lib/current-user";
import { readJson } from "@/lib/read-json";

async function responseError(response: Response) {
  const result = await response.json().catch(() => null);
  return result?.message ?? "Une erreur est survenue. Veuillez réessayer.";
}

export default function RefreshFliesButton({
  trollId,
  onRefreshed,
}: {
  trollId?: number;
  onRefreshed?: (flies: TrollFly[], retrievedAt: string) => void | Promise<void>;
}) {
  const [working, setWorking] = useState(false);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");

  async function refreshFlies() {
    setWorking(true);
    setError("");
    setMessage("");
    try {
      const response = await fetch("/api/trolls/profile/flies/refresh", {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify(trollId === undefined ? {} : { trollId }),
      });
      if (!response.ok) throw new Error(await responseError(response));
      const result = await readJson<{ flies: TrollFly[]; fliesRetrievedAt: string }>(
        response,
        { flies: [], fliesRetrievedAt: "" },
      );
      await onRefreshed?.(result.flies, result.fliesRetrievedAt);
      setMessage("Mouches actualisées.");
    } catch (refreshError) {
      setError(refreshError instanceof Error
        ? refreshError.message
        : "Impossible d’actualiser les mouches.");
    } finally {
      setWorking(false);
    }
  }

  return (
    <div className="profile-refresh">
      <button type="button" className="profile-refresh-button" onClick={refreshFlies} disabled={working}>
        {working ? "↻ Actualisation…" : "↻ Actualiser les mouches"}
      </button>
      {message && <span className="profile-refresh-message" role="status">{message}</span>}
      {error && <span className="profile-refresh-error" role="alert">{error}</span>}
    </div>
  );
}
