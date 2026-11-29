"use client";

import { useCallback, useEffect, useState, type FormEvent } from "react";
import type {
  SharedGroupProfile,
  TrollGroup,
  TrollGroupInvitation,
  TrollGroupMember,
} from "@/lib/current-user";

type ProfilesByGroup = Record<string, SharedGroupProfile[]>;
type MembersByGroup = Record<string, TrollGroupMember[]>;
type InvitationsByGroup = Record<string, TrollGroupInvitation[]>;
type IssuedInvitation = { id: string; code: string; expiresAt: string };
type CreatedInvitationResponse = { id: string; inviteCode: string; expiresAt: string };

async function responseError(response: Response) {
  const result = await response.json().catch(() => null);
  return result?.message ?? "Une erreur est survenue. Veuillez réessayer.";
}

function roleLabel(role: TrollGroup["role"]) {
  return role === "owner" ? "Propriétaire" : role === "administrator" ? "Administrateur" : "Membre";
}

export default function GroupSharingPanel() {
  const [groups, setGroups] = useState<TrollGroup[]>([]);
  const [profiles, setProfiles] = useState<ProfilesByGroup>({});
  const [members, setMembers] = useState<MembersByGroup>({});
  const [invitations, setInvitations] = useState<InvitationsByGroup>({});
  const [issuedInvitations, setIssuedInvitations] = useState<Record<string, IssuedInvitation>>({});
  const [groupName, setGroupName] = useState("");
  const [inviteCode, setInviteCode] = useState("");
  const [error, setError] = useState("");
  const [working, setWorking] = useState(false);

  const loadGroups = useCallback(async () => {
    const response = await fetch("/api/groups", { cache: "no-store" });
    if (!response.ok) throw new Error(await responseError(response));
    const memberships = (await response.json()) as TrollGroup[];
    setGroups(memberships);

    const loadedProfiles: ProfilesByGroup = {};
    const loadedMembers: MembersByGroup = {};
    const loadedInvitations: InvitationsByGroup = {};
    await Promise.all(memberships.map(async (group) => {
      const [profileResponse, memberResponse] = await Promise.all([
        fetch(`/api/groups/${group.id}/profiles`, { cache: "no-store" }),
        fetch(`/api/groups/${group.id}/members`, { cache: "no-store" }),
      ]);
      if (!profileResponse.ok) throw new Error(await responseError(profileResponse));
      if (!memberResponse.ok) throw new Error(await responseError(memberResponse));
      loadedProfiles[group.id] = (await profileResponse.json()) as SharedGroupProfile[];
      loadedMembers[group.id] = (await memberResponse.json()) as TrollGroupMember[];

      if (group.role !== "member") {
        const invitationResponse = await fetch(`/api/groups/${group.id}/invitations`, { cache: "no-store" });
        if (!invitationResponse.ok) throw new Error(await responseError(invitationResponse));
        loadedInvitations[group.id] = (await invitationResponse.json()) as TrollGroupInvitation[];
      }
    }));
    setProfiles(loadedProfiles);
    setMembers(loadedMembers);
    setInvitations(loadedInvitations);
  }, []);

  useEffect(() => {
    void loadGroups().catch((loadError: unknown) => {
      setError(loadError instanceof Error ? loadError.message : "Impossible de charger les groupes.");
    });
  }, [loadGroups]);

  async function runAction(action: () => Promise<void>) {
    setWorking(true);
    setError("");
    try {
      await action();
    } catch (actionError) {
      setError(actionError instanceof Error ? actionError.message : "L’opération a échoué.");
    } finally {
      setWorking(false);
    }
  }

  async function request(
    path: string,
    method: string,
    body?: Record<string, string>,
  ): Promise<Response> {
    const response = await fetch(path, {
      method,
      ...(body ? {
        headers: { "content-type": "application/json" },
        body: JSON.stringify(body),
      } : {}),
    });
    if (!response.ok) throw new Error(await responseError(response));
    return response;
  }

  async function createGroup(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    await runAction(async () => {
      await request("/api/groups", "POST", { name: groupName });
      setGroupName("");
      await loadGroups();
    });
  }

  async function joinGroup(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    await runAction(async () => {
      await request("/api/groups/join", "POST", { inviteCode });
      setInviteCode("");
      await loadGroups();
    });
  }

  async function generateInvitation(groupId: string) {
    await runAction(async () => {
      const response = await request(`/api/groups/${groupId}/invitations`, "POST");
      const invitation = (await response.json()) as CreatedInvitationResponse;
      setIssuedInvitations((previous) => ({
        ...previous,
        [groupId]: { id: invitation.id, code: invitation.inviteCode, expiresAt: invitation.expiresAt },
      }));
      await loadGroups();
    });
  }

  async function revokeInvitation(groupId: string, invitationId: string) {
    await runAction(async () => {
      await request(`/api/groups/${groupId}/invitations/${invitationId}`, "DELETE");
      setIssuedInvitations((previous) => {
        if (previous[groupId]?.id !== invitationId) return previous;
        const remaining = { ...previous };
        delete remaining[groupId];
        return remaining;
      });
      await loadGroups();
    });
  }

  async function removeMember(groupId: string, member: TrollGroupMember) {
    if (!window.confirm(`Retirer ${member.displayName} de ce groupe ?`)) return;
    await runAction(async () => {
      await request(`/api/groups/${groupId}/members/${member.userId}`, "DELETE");
      await loadGroups();
    });
  }

  async function changeMemberRole(groupId: string, memberUserId: string, role: "member" | "administrator") {
    await runAction(async () => {
      await request(`/api/groups/${groupId}/members/${memberUserId}/role`, "PATCH", { role });
      await loadGroups();
    });
  }

  async function renameGroup(group: TrollGroup) {
    const name = window.prompt("Nouveau nom du groupe", group.name)?.trim();
    if (!name || name === group.name) return;
    await runAction(async () => {
      await request(`/api/groups/${group.id}`, "PATCH", { name });
      await loadGroups();
    });
  }

  async function deleteGroup(group: TrollGroup) {
    if (!window.confirm(`Supprimer définitivement le groupe « ${group.name} » ?`)) return;
    await runAction(async () => {
      await request(`/api/groups/${group.id}`, "DELETE");
      await loadGroups();
    });
  }

  async function transferOwnership(event: FormEvent<HTMLFormElement>, groupId: string) {
    event.preventDefault();
    const formData = new FormData(event.currentTarget);
    const newOwnerUserId = formData.get("newOwnerUserId");
    if (typeof newOwnerUserId !== "string" || !newOwnerUserId) return;
    if (!window.confirm("Transférer la propriété du groupe à ce membre ?")) return;
    await runAction(async () => {
      await request(`/api/groups/${groupId}/transfer-ownership`, "POST", { newOwnerUserId });
      await loadGroups();
    });
  }

  return (
    <section className="groups-section" aria-labelledby="groups-heading">
      <div className="groups-title">
        <div>
          <span className="eyebrow">PARTAGE ENTRE MEMBRES</span>
          <h2 id="groups-heading">Mes groupes</h2>
        </div>
        <p className="muted">Votre profil est partagé uniquement avec les membres des groupes que vous rejoignez.</p>
      </div>
      <div className="group-actions">
        <form className="group-form" onSubmit={createGroup}>
          <label htmlFor="group-name">Créer un groupe</label>
          <div className="group-form-row">
            <input id="group-name" value={groupName} onChange={(event) => setGroupName(event.target.value)} minLength={2} maxLength={64} required placeholder="Nom du groupe" />
            <button type="submit" disabled={working}>Créer</button>
          </div>
        </form>
        <form className="group-form" onSubmit={joinGroup}>
          <label htmlFor="group-invite">Rejoindre un groupe</label>
          <div className="group-form-row">
            <input id="group-invite" value={inviteCode} onChange={(event) => setInviteCode(event.target.value)} minLength={16} maxLength={64} required placeholder="Code d’invitation" />
            <button type="submit" disabled={working}>Rejoindre</button>
          </div>
        </form>
      </div>
      {error && <p className="form-error" role="alert">{error}</p>}
      {groups.length === 0 ? (
        <p className="muted">Vous n’appartenez encore à aucun groupe.</p>
      ) : (
        <div className="groups-list">
          {groups.map((group) => {
            const isOwner = group.role === "owner";
            const isAdministrator = group.role !== "member";
            const groupMembers = members[group.id] ?? [];
            return (
              <article className="group-card" key={group.id}>
                <div className="group-card-heading">
                  <div>
                    <h3>{group.name}</h3>
                    <p className="group-member-count">{roleLabel(group.role)} · {profiles[group.id]?.length ?? 0} profil(s) partagé(s)</p>
                  </div>
                  {isOwner && (
                    <div className="group-owner-actions">
                      <button type="button" className="quiet-button" disabled={working} onClick={() => void renameGroup(group)}>Renommer</button>
                      <button type="button" className="quiet-button" disabled={working} onClick={() => void deleteGroup(group)}>Supprimer</button>
                    </div>
                  )}
                </div>
                {isAdministrator && (
                  <div className="group-management">
                    <button type="button" disabled={working} onClick={() => void generateInvitation(group.id)}>Générer un lien d’invitation (24 h)</button>
                    {issuedInvitations[group.id] && (
                      <p className="invite-notice" role="status">
                        Code à partager : <code>{issuedInvitations[group.id].code}</code>
                        <span>Valide jusqu’au {new Date(issuedInvitations[group.id].expiresAt).toLocaleString("fr-FR")}. Il ne sera affiché qu’une fois.</span>
                      </p>
                    )}
                    {(invitations[group.id] ?? []).length > 0 && (
                      <div className="active-invitations">
                        <strong>Invitations en cours</strong>
                        {(invitations[group.id] ?? []).map((invitation) => (
                          <div className="group-member-row" key={invitation.id}>
                            <span>Expire le {new Date(invitation.expiresAt).toLocaleString("fr-FR")}</span>
                            <button type="button" className="quiet-button" disabled={working} onClick={() => void revokeInvitation(group.id, invitation.id)}>Révoquer</button>
                          </div>
                        ))}
                      </div>
                    )}
                  </div>
                )}
                <div className="group-members">
                  <strong>Membres ({groupMembers.length})</strong>
                  {groupMembers.map((member) => (
                    <div className="group-member-row" key={member.userId}>
                      <span>{member.displayName} <small>{roleLabel(member.role)}</small></span>
                      {isOwner && member.role !== "owner" && (
                        <select
                          aria-label={`Rôle de ${member.displayName}`}
                          value={member.role}
                          disabled={working}
                          onChange={(event) => {
                            const role = event.target.value;
                            if (role === "member" || role === "administrator") {
                              void changeMemberRole(group.id, member.userId, role);
                            }
                          }}
                        >
                          <option value="member">Membre</option>
                          <option value="administrator">Administrateur</option>
                        </select>
                      )}
                      {isAdministrator && member.role !== "owner" && (
                        <button type="button" className="quiet-button" disabled={working} onClick={() => void removeMember(group.id, member)}>Retirer</button>
                      )}
                    </div>
                  ))}
                </div>
                {isOwner && groupMembers.filter((member) => member.role !== "owner").length > 0 && (
                  <form className="transfer-ownership-form" onSubmit={(event) => void transferOwnership(event, group.id)}>
                    <label htmlFor={`new-owner-${group.id}`}>Transférer la propriété</label>
                    <div className="group-form-row">
                      <select id={`new-owner-${group.id}`} name="newOwnerUserId" required defaultValue="">
                        <option value="" disabled>Choisir un membre</option>
                        {groupMembers.filter((member) => member.role !== "owner").map((member) => (
                          <option key={member.userId} value={member.userId}>{member.displayName}</option>
                        ))}
                      </select>
                      <button type="submit" disabled={working}>Transférer</button>
                    </div>
                  </form>
                )}
                <div className="shared-profiles">
                  {(profiles[group.id] ?? []).map((profile) => (
                    <div className="shared-profile" key={profile.trollId}>
                      <div className="shared-profile-title">
                        <strong>{profile.name}</strong>
                        <span>{profile.race} · Niv. {profile.level}</span>
                      </div>
                      <div className="shared-profile-vitals">
                        <span>PV {profile.characteristics.currentHealth.value}/{profile.characteristics.maximumHealth.value}</span>
                        <span>Fatigue {profile.exhaustion.value} ({profile.exhaustion.bonusMalus >= 0 ? "+" : ""}{profile.exhaustion.bonusMalus} BM)</span>
                        <span>Attaque {profile.characteristics.attack.value}</span>
                        <span>Esquive {profile.characteristics.dodge.value}</span>
                        <span>Dégâts {profile.characteristics.damage.value}</span>
                      </div>
                    </div>
                  ))}
                </div>
              </article>
            );
          })}
        </div>
      )}
    </section>
  );
}
