"use client";

import { useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";

export default function AuthForm({
  mode,
  redirectTo = "/",
}: {
  mode: "login" | "register" | "reset";
  redirectTo?: string;
}) {
  const router = useRouter();
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const isRegister = mode === "register";
  const isReset = mode === "reset";

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");
    setSuccess("");
    const formData = new FormData(event.currentTarget);
    const payload = Object.fromEntries(formData.entries());
    if (
      (isRegister || isReset) &&
      formData.get("passwordConfirmation") !==
        formData.get(isReset ? "newPassword" : "password")
    ) {
      setError("Les mots de passe ne correspondent pas.");
      return;
    }

    setSubmitting(true);
    const action = isReset ? "reset-password" : mode;

    try {
      const response = await fetch(`/api/auth/${action}`, {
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
      if (isReset) {
        setSuccess("Votre mot de passe TrollIt a été réinitialisé. Vous pouvez maintenant vous connecter.");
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
      {isReset && (
        <label>
          Mot de passe restreint MountyHall
          <input name="restrictedPassword" type="password" autoComplete="off" maxLength={128} placeholder="Mot de passe du script public" required />
          <span className="field-hint">Il vérifie que vous êtes propriétaire du troll.</span>
        </label>
      )}
      <label>
        {isReset ? "Nouveau mot de passe TrollIt" : "Mot de passe TrollIt"}
        <input name={isReset ? "newPassword" : "password"} type="password" autoComplete={isRegister || isReset ? "new-password" : "current-password"} minLength={isRegister || isReset ? 12 : undefined} maxLength={128} placeholder={isRegister || isReset ? "12 caractères minimum" : "Votre mot de passe TrollIt"} required />
        {isRegister && <span className="field-hint">12 caractères minimum</span>}
        {isReset && <span className="field-hint">12 caractères minimum</span>}
      </label>
      {(isRegister || isReset) && (
        <label>
          Confirmer le mot de passe TrollIt
          <input name="passwordConfirmation" type="password" autoComplete="new-password" maxLength={128} placeholder="Saisissez à nouveau le mot de passe" required />
        </label>
      )}
      {error && <p className="form-error" role="alert">{error}</p>}
      {success && <p className="form-success" role="status">{success}</p>}
      <button className="primary-button" type="submit" disabled={submitting}>
        {submitting ? "Un instant…" : isRegister ? "Créer mon compte" : isReset ? "Réinitialiser le mot de passe" : "Entrer dans le Hall"}
        <span aria-hidden="true">↗</span>
      </button>
    </form>
  );
}
