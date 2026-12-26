"use client";

import { useState, type SubmitEvent } from "react";
import { readJson } from "@/lib/read-json";

async function responseError(response: Response) {
  const result = await response.json().catch(() => null);
  return result?.message ?? "Une erreur est survenue. Veuillez réessayer.";
}

async function postJson(url: string, body: unknown) {
  const response = await fetch(url, {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: JSON.stringify(body),
  });
  if (!response.ok) throw new Error(await responseError(response));
  return readJson<{ message: string }>(response, { message: "" });
}

export default function AccountSecurityPanel() {
  const [passwordSaving, setPasswordSaving] = useState(false);
  const [passwordError, setPasswordError] = useState("");
  const [passwordMessage, setPasswordMessage] = useState("");
  const [restrictedSaving, setRestrictedSaving] = useState(false);
  const [restrictedError, setRestrictedError] = useState("");
  const [restrictedMessage, setRestrictedMessage] = useState("");

  async function changePassword(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const formData = new FormData(form);
    setPasswordError("");
    setPasswordMessage("");
    if (formData.get("newPassword") !== formData.get("passwordConfirmation")) {
      setPasswordError("Les mots de passe ne correspondent pas.");
      return;
    }
    setPasswordSaving(true);
    try {
      const result = await postJson("/api/users/password", {
        currentPassword: formData.get("currentPassword"),
        newPassword: formData.get("newPassword"),
        passwordConfirmation: formData.get("passwordConfirmation"),
      });
      setPasswordMessage(result.message);
      form.reset();
    } catch (error) {
      setPasswordError(error instanceof Error ? error.message : "Impossible de modifier le mot de passe.");
    } finally {
      setPasswordSaving(false);
    }
  }

  async function updateRestrictedPassword(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const formData = new FormData(form);
    setRestrictedError("");
    setRestrictedMessage("");
    setRestrictedSaving(true);
    try {
      const result = await postJson("/api/users/restricted-password", {
        restrictedPassword: formData.get("restrictedPassword"),
      });
      setRestrictedMessage(result.message);
      form.reset();
    } catch (error) {
      setRestrictedError(error instanceof Error ? error.message : "Impossible de mettre à jour le mot de passe restreint.");
    } finally {
      setRestrictedSaving(false);
    }
  }

  return (
    <section className="account-security profile-section">
      <div className="script-call-usage-heading">
        <h3>SÉCURITÉ · ACCÈS</h3>
        <p className="muted">Mettez à jour le mot de passe TrollIt de connexion ou le mot de passe restreint MountyHall.</p>
      </div>

      <form className="script-call-limits-form" onSubmit={changePassword}>
        <h4>Mot de passe TrollIt</h4>
        <div className="script-call-limit-fields">
          <label>
            {"Mot de passe TrollIt actuel"}
            <input name="currentPassword" type="password" autoComplete="current-password" maxLength={128} required />
          </label>
          <label>
            {"Nouveau mot de passe TrollIt"}
            <input name="newPassword" type="password" autoComplete="new-password" minLength={12} maxLength={128} placeholder="12 caractères minimum" required />
          </label>
          <label>
            {"Confirmer le nouveau mot de passe"}
            <input name="passwordConfirmation" type="password" autoComplete="new-password" maxLength={128} required />
          </label>
        </div>
        <button className="profile-refresh-button" type="submit" disabled={passwordSaving}>
          {passwordSaving ? "Enregistrement…" : "Modifier le mot de passe TrollIt"}
        </button>
        {passwordError ? <p className="form-error" role="alert">{passwordError}</p> : null}
        {passwordMessage ? <p className="profile-refresh-message"><output>{passwordMessage}</output></p> : null}
      </form>

      <form className="script-call-limits-form" onSubmit={updateRestrictedPassword}>
        <h4>Mot de passe restreint MountyHall</h4>
        <p className="muted">
          Générez un nouveau code dans MountyHall (Options → Options Trõll), puis saisissez-le ici. Il est vérifié auprès de MountyHall avant d’être enregistré.
        </p>
        <div className="script-call-limit-fields">
          <label>
            {"Nouveau mot de passe restreint"}
            <input name="restrictedPassword" type="password" autoComplete="off" maxLength={128} placeholder="Mot de passe du script public" required />
          </label>
        </div>
        <button className="profile-refresh-button" type="submit" disabled={restrictedSaving}>
          {restrictedSaving ? "Vérification…" : "Mettre à jour le mot de passe restreint"}
        </button>
        {restrictedError ? <p className="form-error" role="alert">{restrictedError}</p> : null}
        {restrictedMessage ? <p className="profile-refresh-message"><output>{restrictedMessage}</output></p> : null}
      </form>
    </section>
  );
}
