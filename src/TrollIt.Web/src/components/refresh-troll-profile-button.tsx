"use client";

import { useState } from "react";

async function responseError(response: Response) {
  const result = await response.json().catch(() => null);
  return result?.message ?? "Une erreur est survenue. Veuillez réessayer.";
}

export default function RefreshTrollProfileButton({
  trollId,
  onRefreshed,
}: {
  trollId?: number;
  onRefreshed?: () => void | Promise<void>;
}) {
  const [working, setWorking] = useState(false);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");

  async function refreshProfile() {
    setWorking(true);
    setError("");
    setMessage("");
    try {
      const response = await fetch("/api/trolls/profile/refresh", {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify(trollId === undefined ? {} : { trollId }),
      });
      if (!response.ok) throw new Error(await responseError(response));
      await onRefreshed?.();
      setMessage("Profil actualisé.");
    } catch (refreshError) {
      setError(refreshError instanceof Error ? refreshError.message : "Impossible d’actualiser le profil.");
    } finally {
      setWorking(false);
    }
  }

  return (
    <div className="profile-refresh">
      <button type="button" className="profile-refresh-button" onClick={refreshProfile} disabled={working}>
        {working ? "↻ Actualisation…" : "↻ Actualiser le profil"}
      </button>
      {message && <span className="profile-refresh-message" role="status">{message}</span>}
      {error && <span className="profile-refresh-error" role="alert">{error}</span>}
    </div>
  );
}
