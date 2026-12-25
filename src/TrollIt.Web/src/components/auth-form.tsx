"use client";

import { useState, type SubmitEvent } from "react";
import { useRouter } from "next/navigation";

function submitButtonLabel(mode: "login" | "register" | "reset", submitting: boolean) {
  if (submitting) return "Un instant…";
  if (mode === "register") return "Créer mon compte";
  if (mode === "reset") return "Réinitialiser le mot de passe";
  return "Entrer dans le Hall";
}

export default function AuthForm({
  mode,
  redirectTo = "/",
}: Readonly<{
  mode: "login" | "register" | "reset";
  redirectTo?: string;
}>) {
  const router = useRouter();
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const isRegister = mode === "register";
  const isReset = mode === "reset";

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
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
    let endpoint = "/api/auth/login";
    if (isReset) {
      endpoint = "/api/auth/reset-password";
    } else if (isRegister) {
      endpoint = "/api/users/register";
    }

    try {
      const response = await fetch(endpoint, {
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
        {"Numéro de troll"}
        <input name="trollNumber" type="text" inputMode="numeric" autoComplete="username" pattern="[1-9][0-9]{0,19}" maxLength={20} placeholder="Ex. 123456" required />
      </label>
      {isRegister && (
        <label>
          {"Mot de passe restreint MountyHall"}
          <input name="restrictedPassword" type="password" autoComplete="off" maxLength={128} placeholder="Mot de passe du script public" required />
          <span className="field-hint">Utilisé pour accéder au script public, pas pour vous connecter à TrollIt.</span>
        </label>
      )}
      {isReset && (
        <label>
          {"Mot de passe restreint MountyHall"}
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
          {"Confirmer le mot de passe TrollIt"}
          <input name="passwordConfirmation" type="password" autoComplete="new-password" maxLength={128} placeholder="Saisissez à nouveau le mot de passe" required />
        </label>
      )}
      {error && <p className="form-error" role="alert">{error}</p>}
      {success && <p className="form-success"><output>{success}</output></p>}
      <button className="primary-button" type="submit" disabled={submitting}>
        {submitButtonLabel(mode, submitting)}
        <span aria-hidden="true">↗</span>
      </button>
    </form>
  );
}
