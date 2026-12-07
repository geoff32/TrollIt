"use client";

import { useState } from "react";
import type { TrollEquipment } from "@/lib/current-user";
import { readJson } from "@/lib/read-json";

async function responseError(response: Response) {
  const result = await response.json().catch(() => null);
  return result?.message ?? "Une erreur est survenue. Veuillez réessayer.";
}

export default function RefreshEquipmentButton({
  trollId,
  onRefreshed,
}: {
  trollId?: number;
  onRefreshed?: (equipment: TrollEquipment[], retrievedAt: string) => void | Promise<void>;
}) {
  const [working, setWorking] = useState(false);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");

  async function refreshEquipment() {
    setWorking(true);
    setError("");
    setMessage("");
    try {
      const response = await fetch("/api/trolls/profile/equipment/refresh", {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify(trollId === undefined ? {} : { trollId }),
      });
      if (!response.ok) throw new Error(await responseError(response));
      const result = await readJson<{ equipment: TrollEquipment[]; equipmentRetrievedAt: string }>(
        response,
        { equipment: [], equipmentRetrievedAt: "" },
      );
      await onRefreshed?.(result.equipment, result.equipmentRetrievedAt);
      setMessage("Équipement actualisé.");
    } catch (refreshError) {
      setError(refreshError instanceof Error
        ? refreshError.message
        : "Impossible d’actualiser l’équipement.");
    } finally {
      setWorking(false);
    }
  }

  return (
    <div className="profile-refresh">
      <button type="button" className="profile-refresh-button" onClick={refreshEquipment} disabled={working}>
        {working ? "↻ Actualisation…" : "↻ Actualiser l’équipement"}
      </button>
      {message && <span className="profile-refresh-message" role="status">{message}</span>}
      {error && <span className="profile-refresh-error" role="alert">{error}</span>}
    </div>
  );
}
