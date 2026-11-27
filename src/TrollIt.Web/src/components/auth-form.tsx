"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";

export default function AuthForm({ mode }: { mode: "login" | "register" }) {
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
      router.replace("/");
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
      {isRegister && (
        <label>
          Nom de troll
          <input name="displayName" type="text" autoComplete="nickname" minLength={3} maxLength={32} placeholder="Ex. Grumph le Hardi" required />
        </label>
      )}
      <label>
        Adresse e-mail
        <input name="email" type="email" autoComplete="email" maxLength={320} placeholder="vous@exemple.fr" required />
      </label>
      <label>
        Mot de passe
        <input name="password" type="password" autoComplete={isRegister ? "new-password" : "current-password"} minLength={isRegister ? 12 : undefined} maxLength={128} placeholder={isRegister ? "12 caractères minimum" : "Votre mot de passe"} required />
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
