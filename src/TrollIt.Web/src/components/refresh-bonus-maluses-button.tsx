"use client";

import { useState } from "react";
import type { TrollBonusMalus } from "@/lib/current-user";
import { readJson } from "@/lib/read-json";

async function responseError(response: Response) {
  const result = await response.json().catch(() => null);
  return result?.message ?? "Une erreur est survenue. Veuillez réessayer.";
}

export default function RefreshBonusMalusesButton({
  trollId,
  onRefreshed,
}: {
  trollId?: number;
  onRefreshed?: (bonusMaluses: TrollBonusMalus[]) => void | Promise<void>;
}) {
  const [working, setWorking] = useState(false);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");

  async function refreshBonusMaluses() {
    setWorking(true);
    setError("");
    setMessage("");
    try {
      const response = await fetch("/api/trolls/profile/bonus-maluses/refresh", {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify(trollId === undefined ? {} : { trollId }),
      });
      if (!response.ok) throw new Error(await responseError(response));
      const bonusMaluses = await readJson<TrollBonusMalus[]>(response, []);
      await onRefreshed?.(bonusMaluses);
      setMessage("Bonus et malus actualisés.");
    } catch (refreshError) {
      setError(refreshError instanceof Error
        ? refreshError.message
        : "Impossible d’actualiser les bonus et malus.");
    } finally {
      setWorking(false);
    }
  }

  return (
    <div className="profile-refresh">
      <button type="button" className="profile-refresh-button" onClick={refreshBonusMaluses} disabled={working}>
        {working ? "↻ Actualisation…" : "↻ Actualiser les bonus/malus"}
      </button>
      {message && <span className="profile-refresh-message" role="status">{message}</span>}
      {error && <span className="profile-refresh-error" role="alert">{error}</span>}
    </div>
  );
}
