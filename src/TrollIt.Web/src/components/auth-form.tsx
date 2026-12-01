"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";

export default function AuthForm({
  mode,
  redirectTo = "/",
}: {
  mode: "login" | "register";
  redirectTo?: string;
}) {
  const router = useRouter();
  const [error, setError] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const isRegister = mode === "register";

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");
    setSubmitting(true);
    const formData = new FormData(event.currentTarget);
    const payload = Object.fromEntries(formData.entries());

    try {
      const response = await fetch(`/api/auth/${mode}`, {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify(payload),
        signal: AbortSignal.timeout(20_000),
      });
      if (!response.ok) {
        const result = await response.json().catch(() => null);
        setError(result?.message ?? "Une erreur est survenue. Veuillez réessayer.");
        return;
      }
      router.replace(redirectTo);
      router.refresh();
    } catch (error) {
      setError(
        error instanceof DOMException && error.name === "TimeoutError"
          ? "Le service met trop de temps à répondre. Veuillez réessayer."
          : "Le service est momentanément indisponible. Réessayez dans un instant.",
      );
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <form className="auth-form" onSubmit={handleSubmit}>
      <label>
        Numéro de troll
        <input name="trollNumber" type="text" inputMode="numeric" autoComplete="username" pattern="[1-9][0-9]{0,19}" maxLength={20} placeholder="Ex. 123456" required />
      </label>
      {isRegister && (
        <label>
          Mot de passe restreint MountyHall
          <input name="restrictedPassword" type="password" autoComplete="off" maxLength={128} placeholder="Mot de passe du script public" required />
          <span className="field-hint">Utilisé pour accéder au script public, pas pour vous connecter à TrollIt.</span>
        </label>
      )}
      <label>
        Mot de passe TrollIt
        <input name="password" type="password" autoComplete={isRegister ? "new-password" : "current-password"} minLength={isRegister ? 12 : undefined} maxLength={128} placeholder={isRegister ? "12 caractères minimum" : "Votre mot de passe TrollIt"} required />
        {isRegister && <span className="field-hint">12 caractères minimum</span>}
      </label>
      {error && <p className="form-error" role="alert">{error}</p>}
      <button className="primary-button" type="submit" disabled={submitting}>
        {submitting ? "Un instant…" : isRegister ? "Créer mon compte" : "Entrer dans le Hall"}
        <span aria-hidden="true">↗</span>
      </button>
    </form>
  );
}
