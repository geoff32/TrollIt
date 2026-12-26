"use client";

import { useCallback, useEffect, useState, type SubmitEvent } from "react";
import { readJson } from "@/lib/read-json";
import type {
  SharedGroupProfile,
  TrollGroupFavorite,
  TrollHuntingGroup,
  TrollGroup,
  TrollGroupInvitation,
  TrollGroupMember,
} from "@/lib/current-user";

type ProfilesByGroup = Record<string, SharedGroupProfile[]>;
type MembersByGroup = Record<string, TrollGroupMember[]>;
type InvitationsByGroup = Record<string, TrollGroupInvitation[]>;

async function responseError(response: Response) {
  const result = await response.json().catch(() => null);
  return result?.message ?? "Une erreur est survenue. Veuillez réessayer.";
}

function roleLabel(role: TrollGroup["role"]) {
  if (role === "owner") return "Propriétaire";
  if (role === "administrator") return "Administrateur";
  return "Membre";
}

function getUniqueProfiles(
  type: TrollHuntingGroup["type"],
  selectedGroupId: string,
  profiles: ProfilesByGroup,
  userId: string,
) {
  const availableProfiles = type === "shared"
    ? profiles[selectedGroupId] ?? []
    : Object.values(profiles).flat();
  const filteredAvailableProfiles = availableProfiles
    .filter((profile) => type === "shared" || profile.userId.toLowerCase() !== userId.toLowerCase());
  return [...new Map(
    filteredAvailableProfiles.map((profile) => [profile.userId, profile]),
  ).values()];
}

async function request(
  path: string,
  method: string,
  body?: object,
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

export default function GroupSharingPanel({ userId }: Readonly<{ userId: string }>) {
  const [groups, setGroups] = useState<TrollGroup[]>([]);
  const [huntingGroups, setHuntingGroups] = useState<TrollHuntingGroup[]>([]);
  const [favorite, setFavorite] = useState<TrollGroupFavorite | null>(null);
  const [profiles, setProfiles] = useState<ProfilesByGroup>({});
  const [members, setMembers] = useState<MembersByGroup>({});
  const [invitations, setInvitations] = useState<InvitationsByGroup>({});
  const [groupName, setGroupName] = useState("");
  const [sharedHuntingGroupName, setSharedHuntingGroupName] = useState("");
  const [privateHuntingGroupName, setPrivateHuntingGroupName] = useState("");
  const [sharedHuntingGroupId, setSharedHuntingGroupId] = useState("");
  const [inviteCode, setInviteCode] = useState("");
  const [copiedInvitations, setCopiedInvitations] = useState<Record<string, "code" | "link">>({});
  const [error, setError] = useState("");
  const [working, setWorking] = useState(false);

  const loadGroups = useCallback(async () => {
    const [response, huntingResponse, favoriteResponse] = await Promise.all([
      fetch("/api/groups", { cache: "no-store" }),
      fetch("/api/groups/hunting", { cache: "no-store" }),
      fetch("/api/groups/favorite", { cache: "no-store" }),
    ]);
    if (!response.ok) throw new Error(await responseError(response));
    if (!huntingResponse.ok) throw new Error(await responseError(huntingResponse));
    if (!favoriteResponse.ok) throw new Error(await responseError(favoriteResponse));
    const memberships = await readJson<TrollGroup[]>(response, []);
    const huntingMemberships = await readJson<TrollHuntingGroup[]>(huntingResponse, []);
    const currentFavorite = await readJson<TrollGroupFavorite | null>(favoriteResponse, null);
    setGroups(memberships);
    setHuntingGroups(huntingMemberships);
    setFavorite(currentFavorite);
    setSharedHuntingGroupId((current) =>
      memberships.some((group) => group.id === current && group.role !== "member")
        ? current
        : memberships.find((group) => group.role !== "member")?.id ?? "",
    );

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
      loadedProfiles[group.id] = await readJson<SharedGroupProfile[]>(profileResponse, []);
      loadedMembers[group.id] = await readJson<TrollGroupMember[]>(memberResponse, []);

      if (group.role !== "member") {
        const invitationResponse = await fetch(`/api/groups/${group.id}/invitations`, { cache: "no-store" });
        if (!invitationResponse.ok) throw new Error(await responseError(invitationResponse));
        loadedInvitations[group.id] = await readJson<TrollGroupInvitation[]>(invitationResponse, []);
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

  useEffect(() => {
    const code = new URL(window.location.href).searchParams.get("inviteCode");
    if (code) setInviteCode(code);
  }, []);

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

  async function createGroup(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    await runAction(async () => {
      await request("/api/groups", "POST", { name: groupName });
      setGroupName("");
      await loadGroups();
    });
  }

  async function joinGroup(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    await runAction(async () => {
      await request("/api/groups/join", "POST", { inviteCode });
      setInviteCode("");
      await loadGroups();
    });
  }

  async function generateInvitation(groupId: string) {
    await runAction(async () => {
      await request(`/api/groups/${groupId}/invitations`, "POST");
      await loadGroups();
    });
  }

  async function revokeInvitation(groupId: string, invitationId: string) {
    await runAction(async () => {
      await request(`/api/groups/${groupId}/invitations/${invitationId}`, "DELETE");
      await loadGroups();
    });
  }

  async function copyInvitationValue(invitationId: string, kind: "code" | "link", value: string) {
    setError("");
    try {
      await navigator.clipboard.writeText(value);
      setCopiedInvitations((previous) => ({ ...previous, [invitationId]: kind }));
    } catch {
      setError("Impossible de copier dans le presse-papiers. Vérifiez les autorisations de votre navigateur.");
    }
  }

  async function removeMember(groupId: string, member: TrollGroupMember) {
    if (!window.confirm(`Retirer ${member.displayName} de ce groupe ?`)) return;
    await runAction(async () => {
      await request(`/api/groups/${groupId}/members/${member.userId}`, "DELETE");
      await loadGroups();
    });
  }

  async function leaveGroup(group: TrollGroup) {
    if (!window.confirm(`Quitter le groupe « ${group.name} » ? Vous perdrez l’accès aux profils partagés.`)) return;
    await runAction(async () => {
      await request(`/api/groups/${group.id}/leave`, "DELETE");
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

  async function createHuntingGroup(
    event: SubmitEvent<HTMLFormElement>,
    type: "shared" | "private",
  ) {
    event.preventDefault();
    await runAction(async () => {
      const name = type === "shared" ? sharedHuntingGroupName : privateHuntingGroupName;
      await request("/api/groups/hunting", "POST", {
        name,
        sharingGroupId: type === "shared" ? sharedHuntingGroupId : null,
        trollUserIds: [],
      });
      if (type === "shared") setSharedHuntingGroupName("");
      else setPrivateHuntingGroupName("");
      await loadGroups();
    });
  }

  async function saveHuntingGroup(
    huntingGroupId: string,
    name: string,
    groupIds: string[],
    trollUserIds: string[],
  ) {
    await runAction(async () => {
      await request(`/api/groups/hunting/${huntingGroupId}`, "PUT", {
        name,
        sharingGroupId: groupIds[0] ?? null,
        trollUserIds,
      });
      await loadGroups();
    });
  }

  async function deleteHuntingGroup(huntingGroup: TrollHuntingGroup) {
    if (!window.confirm(`Supprimer le groupe de chasse « ${huntingGroup.name} » ?`)) return;
    await runAction(async () => {
      await request(`/api/groups/hunting/${huntingGroup.id}`, "DELETE");
      await loadGroups();
    });
  }

  async function toggleFavorite(type: TrollGroupFavorite["type"], id: string) {
    await runAction(async () => {
      if (favorite?.type === type && favorite.id === id) {
        await request("/api/groups/favorite", "DELETE");
        setFavorite(null);
      } else {
        await request("/api/groups/favorite", "PUT", { type, id });
        setFavorite({ type, id });
      }
    });
  }

  async function transferOwnership(event: SubmitEvent<HTMLFormElement>, groupId: string) {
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
          <h2 id="groups-heading">Groupes d’accès</h2>
        </div>
        <p className="muted">Les groupes d’accès définissent qui peut consulter les profils partagés et administrer les groupes de chasse partagés.</p>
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
            const isFavorite = favorite?.type === "group" && favorite.id === group.id;
            const groupMembers = members[group.id] ?? [];
            return (
              <article className={`group-card${isFavorite ? " group-card--favorite" : ""}`} key={group.id}>
                <div className="group-card-heading">
                  <div>
                    <h3>{group.name}</h3>
                    <p className="group-member-count">{roleLabel(group.role)}</p>
                  </div>
                  <div className="group-owner-actions">
                    <button
                      type="button"
                      className={`favorite-button${isFavorite ? " favorite-button--active" : ""}`}
                      aria-pressed={isFavorite}
                      disabled={working}
                      onClick={() => void toggleFavorite("group", group.id)}
                    >
                      {isFavorite ? "★ Favori actuel" : "☆ Définir favori"}
                    </button>
                    {isOwner && (
                      <>
                        <button type="button" className="quiet-button" disabled={working} onClick={() => void renameGroup(group)}>Renommer</button>
                        <button type="button" className="quiet-button" disabled={working} onClick={() => void deleteGroup(group)}>Supprimer</button>
                      </>
                    )}
                  </div>
                </div>
                {isAdministrator && (
                  <div className="group-management">
                    <button type="button" disabled={working} onClick={() => void generateInvitation(group.id)}>Générer un lien d’invitation (24 h)</button>
                    {(invitations[group.id] ?? []).length > 0 && (
                      <div className="active-invitations">
                        <strong>Invitations en cours</strong>
                        {(invitations[group.id] ?? []).map((invitation) => (
                          <div className="group-member-row" key={invitation.id}>
                            <span className="invitation-code">
                              <code>{invitation.inviteCode}</code>
                              <small>Valide jusqu’au {new Date(invitation.expiresAt).toLocaleString("fr-FR")}</small>
                            </span>
                            <div className="invitation-actions">
                              <button
                                type="button"
                                className="quiet-button invite-copy-button"
                                disabled={working}
                                onClick={() => void copyInvitationValue(invitation.id, "code", invitation.inviteCode)}
                              >
                                {copiedInvitations[invitation.id] === "code" ? "Code copié" : "Copier le code"}
                              </button>
                              <button
                                type="button"
                                className="quiet-button invite-copy-button"
                                disabled={working}
                                onClick={() => void copyInvitationValue(
                                  invitation.id,
                                  "link",
                                  `${window.location.origin}/groups/invitation?code=${encodeURIComponent(invitation.inviteCode)}`,
                                )}
                              >
                                {copiedInvitations[invitation.id] === "link" ? "Lien copié" : "Copier le lien"}
                              </button>
                              <button type="button" className="quiet-button" disabled={working} onClick={() => void revokeInvitation(group.id, invitation.id)}>Révoquer</button>
                            </div>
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
                      <span>{member.displayName} <small>Troll n° {member.trollNumber} · {roleLabel(member.role)}</small></span>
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
                      {member.role !== "owner" && (member.userId === userId || isAdministrator) && (
                        <button
                          type="button"
                          className="quiet-button"
                          disabled={working}
                          onClick={() => void (member.userId === userId ? leaveGroup(group) : removeMember(group.id, member))}
                        >
                          {member.userId === userId ? "Quitter" : "Retirer"}
                        </button>
                      )}
                    </div>
                  ))}
                </div>
                {isOwner && groupMembers.some((member) => member.role !== "owner") && (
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
              </article>
            );
          })}
        </div>
      )}
      <div className="hunting-groups">
        <div>
          <span className="eyebrow">FILTRES PERSONNALISÉS</span>
          <h2>Groupes de chasse partagés</h2>
          <p className="muted">Les trolls sont membres du groupe de partage sélectionné. Les administrateurs gèrent ces groupes de chasse.</p>
        </div>
        {groups.some((group) => group.role !== "member") && (
          <form className="hunting-group-create" onSubmit={(event) => void createHuntingGroup(event, "shared")}>
            <label htmlFor="shared-hunting-group-name">Créer un groupe de chasse partagé</label>
            <div className="group-form-row">
              <input
                id="shared-hunting-group-name"
                value={sharedHuntingGroupName}
                onChange={(event) => setSharedHuntingGroupName(event.target.value)}
                minLength={2}
                maxLength={64}
                required
                placeholder="Nom du groupe"
              />
              <select
                aria-label="Groupe de partage"
                value={sharedHuntingGroupId}
                onChange={(event) => setSharedHuntingGroupId(event.target.value)}
                required
              >
                <option value="" disabled>Groupe de partage</option>
                {groups.filter((group) => group.role !== "member").map((group) => (
                  <option key={group.id} value={group.id}>{group.name}</option>
                ))}
              </select>
              <button type="submit" disabled={working}>Créer</button>
            </div>
          </form>
        )}
        {renderHuntingGroups("shared")}
      </div>
      <div className="hunting-groups">
        <div>
          <span className="eyebrow">FILTRES PERSONNELS</span>
          <h2>Groupes de chasse privés</h2>
          <p className="muted">Sélectionnez les trolls qui partagent leur profil avec vous ; seul vous pouvez utiliser ce groupe.</p>
        </div>
        <form className="hunting-group-create" onSubmit={(event) => void createHuntingGroup(event, "private")}>
          <label htmlFor="private-hunting-group-name">Créer un groupe de chasse privé</label>
          <div className="group-form-row">
            <input
              id="private-hunting-group-name"
              value={privateHuntingGroupName}
              onChange={(event) => setPrivateHuntingGroupName(event.target.value)}
              minLength={2}
              maxLength={64}
              required
              placeholder="Nom du groupe"
            />
            <button type="submit" disabled={working}>Créer</button>
          </div>
        </form>
        {renderHuntingGroups("private")}
      </div>
    </section>
  );

  function renderHuntingGroups(type: TrollHuntingGroup["type"]) {
    const filteredGroups = huntingGroups.filter((group) => group.type === type);
    if (filteredGroups.length === 0) return <p className="muted">Aucun groupe de chasse {type === "shared" ? "partagé" : "privé"}.</p>;
    return (
      <div className="hunting-group-list">
        {filteredGroups.map((huntingGroup) => (
          <HuntingGroupCard
            key={huntingGroup.id}
            huntingGroup={huntingGroup}
            userId={userId}
            groups={groups}
            profiles={profiles}
            favorite={favorite}
            working={working}
            onFavorite={() => void toggleFavorite(
              type === "shared" ? "sharedHuntingGroup" : "privateHuntingGroup",
              huntingGroup.id,
            )}
            onSave={(name, groupIds, trollUserIds) =>
              void saveHuntingGroup(huntingGroup.id, name, groupIds, trollUserIds)}
            onDelete={() => void deleteHuntingGroup(huntingGroup)}
          />
        ))}
      </div>
    );
  }
}

function HuntingGroupCard({
  huntingGroup,
  userId,
  groups,
  profiles,
  favorite,
  working,
  onFavorite,
  onSave,
  onDelete,
}: Readonly<{
  huntingGroup: TrollHuntingGroup;
  userId: string;
  groups: TrollGroup[];
  profiles: ProfilesByGroup;
  favorite: TrollGroupFavorite | null;
  working: boolean;
  onFavorite: () => void;
  onSave: (name: string, groupIds: string[], trollUserIds: string[]) => void;
  onDelete: () => void;
}>) {
  const [editing, setEditing] = useState(false);
  const [name, setName] = useState(huntingGroup.name);
  const [groupIds, setGroupIds] = useState(getInitialGroupIds(huntingGroup));
  const [trollUserIds, setTrollUserIds] = useState(huntingGroup.trollUserIds);
  const managerGroups = groups.filter((group) => group.role !== "member");
  const uniqueProfiles = getUniqueProfiles(huntingGroup.type, groupIds[0] ?? "", profiles, userId);
  const favoriteType = huntingGroup.type === "shared" ? "sharedHuntingGroup" : "privateHuntingGroup";
  const isFavorite = favorite?.type === favoriteType && favorite.id === huntingGroup.id;

  function startEditing() {
    setName(huntingGroup.name);
    setGroupIds(getInitialGroupIds(huntingGroup));
    setTrollUserIds(huntingGroup.trollUserIds);
    setEditing(true);
  }

  return (
    <article className={`hunting-group-card${isFavorite ? " hunting-group-card--favorite" : ""}`}>
      <div className="group-card-heading">
        <div>
          <h3>{huntingGroup.name}</h3>
          <p className="group-member-count">
            {huntingGroup.trollUserIds.length} troll(s)
            {huntingGroup.type === "shared" && huntingGroup.groups[0] ? ` · ${huntingGroup.groups[0].name}` : ""}
          </p>
        </div>
        <div className="group-owner-actions">
          <button
            type="button"
            className={`favorite-button${isFavorite ? " favorite-button--active" : ""}`}
            aria-pressed={isFavorite}
            disabled={working}
            onClick={onFavorite}
          >
            {isFavorite ? "★ Favori actuel" : "☆ Définir favori"}
          </button>
          {huntingGroup.canManage && !editing && (
            <button type="button" className="quiet-button" disabled={working} onClick={startEditing}>Modifier</button>
          )}
          {huntingGroup.canManage && (
            <button type="button" className="quiet-button" disabled={working} onClick={onDelete}>Supprimer</button>
          )}
        </div>
      </div>
      {editing ? (
        <div className="hunting-group-editor">
          <label>
            {"Nom"}
            <input value={name} onChange={(event) => setName(event.target.value)} minLength={2} maxLength={64} />
          </label>
          {huntingGroup.type === "shared" && (
            <label>
              {"Groupe de partage"}
              <select
                value={groupIds[0] ?? ""}
                onChange={(event) => setGroupIds(event.target.value ? [event.target.value] : [])}
              >
                <option value="" disabled>Choisir un groupe</option>
                {managerGroups.map((group) => <option key={group.id} value={group.id}>{group.name}</option>)}
              </select>
            </label>
          )}
          <fieldset>
            <legend>{huntingGroup.type === "shared" ? "Membres du groupe de partage" : "Trolls qui partagent leur profil avec vous"}</legend>
            <ProfileCheckboxes
              type={huntingGroup.type}
              profiles={uniqueProfiles}
              selectedUserIds={trollUserIds}
              onToggle={setTrollUserIds}
            />
          </fieldset>
          <div className="group-owner-actions">
            <button
              type="button"
              disabled={working || name.trim().length < 2 || (huntingGroup.type === "shared" && groupIds.length !== 1)}
              onClick={() => {
                onSave(name.trim(), huntingGroup.type === "shared" ? groupIds : [], trollUserIds);
                setEditing(false);
              }}
            >
              Enregistrer
            </button>
            <button type="button" className="quiet-button" disabled={working} onClick={() => setEditing(false)}>Annuler</button>
          </div>
        </div>
      ) : (
        <p className="hunting-group-trolls">
          <HuntingGroupTrollNames trollUserIds={huntingGroup.trollUserIds} profiles={uniqueProfiles} />
        </p>
      )}
    </article>
  );
}

function getInitialGroupIds(huntingGroup: TrollHuntingGroup) {
  return huntingGroup.groups[0] ? [huntingGroup.groups[0].id] : [];
}

function ProfileCheckboxes({
  type,
  profiles,
  selectedUserIds,
  onToggle,
}: Readonly<{
  type: TrollHuntingGroup["type"];
  profiles: SharedGroupProfile[];
  selectedUserIds: string[];
  onToggle: (update: (current: string[]) => string[]) => void;
}>) {
  if (profiles.length === 0) {
    return (
      <p className="muted">
        {type === "shared"
          ? "Aucun troll dans ce groupe de partage."
          : "Aucun troll ne partage son profil avec vous."}
      </p>
    );
  }
  return profiles.map((profile) => (
    <label key={profile.userId}>
      <input
        type="checkbox"
        checked={selectedUserIds.includes(profile.userId)}
        onChange={(event) => onToggle((current) =>
          event.target.checked
            ? [...current, profile.userId]
            : current.filter((id) => id !== profile.userId),
        )}
      />
      {profile.name} · {profile.trollId}
    </label>
  ));
}

function HuntingGroupTrollNames({
  trollUserIds,
  profiles,
}: Readonly<{ trollUserIds: string[]; profiles: SharedGroupProfile[] }>) {
  const names = trollUserIds.flatMap((userId) => {
    const profile = profiles.find((item) => item.userId === userId);
    return profile ? [`${profile.name} · ${profile.trollId}`] : [];
  });
  return names.length > 0 ? names.join(", ") : "Aucun troll sélectionné.";
}
