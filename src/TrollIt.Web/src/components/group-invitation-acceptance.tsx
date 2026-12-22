"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import DashboardHeader from "@/components/dashboard-header";

type AcceptanceState =
  | { status: "joining" }
  | { status: "accepted" }
  | { status: "error"; message: string };

async function acceptInvitation(code: string): Promise<AcceptanceState> {
  try {
    const response = await fetch("/api/groups/join", {
      method: "POST",
      headers: { "content-type": "application/json" },
      body: JSON.stringify({ inviteCode: code }),
    });
    if (response.ok) return { status: "accepted" };

    const result = await response.json().catch(() => null);
    return {
      status: "error",
      message: result?.message ?? "Cette invitation est invalide ou expirée.",
    };
  } catch {
    return {
      status: "error",
      message: "Le service est momentanément indisponible. Réessayez dans un instant.",
    };
  }
}

export default function GroupInvitationAcceptance({
  code,
  displayName,
}: Readonly<{
  code: string;
  displayName: string;
}>) {
  const [state, setState] = useState<AcceptanceState>({ status: "joining" });

  useEffect(() => {
    let active = true;
    void acceptInvitation(code).then((result) => {
      if (active) setState(result);
    });
    return () => {
      active = false;
    };
  }, [code]);

  let content: React.ReactNode;
  if (state.status === "joining") {
    content = (
      <>
        <h1>Acceptation de l’invitation<span className="welcome-mark">…</span></h1>
        <p className="muted">Votre accès au groupe est en cours d’activation.</p>
      </>
    );
  } else if (state.status === "accepted") {
    content = (
      <>
        <h1>Invitation acceptée<span className="welcome-mark">.</span></h1>
        <p className="muted">Vous avez rejoint le groupe et pouvez maintenant consulter les profils partagés.</p>
        <Link className="shared-troll-detail-link" href="/groups">Voir mes groupes</Link>
      </>
    );
  } else {
    content = (
      <>
        <h1>Impossible d’accepter l’invitation<span className="welcome-mark">.</span></h1>
        <p className="form-error" role="alert">{state.message}</p>
        <Link className="shared-troll-detail-link" href="/groups">Retour aux groupes</Link>
      </>
    );
  }

  return (
    <div className="dashboard-shell">
      <DashboardHeader displayName={displayName} activePage="groups" />
      <main className="dashboard-content groups-page-content">
        <section className="diplomacy-section" aria-live="polite">
          <span className="eyebrow">COMMUNAUTÉ · GROUPE D’ACCÈS</span>
          {content}
        </section>
      </main>
    </div>
  );
}
