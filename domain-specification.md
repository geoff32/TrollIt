# TrollIt – Domain Model Specification

Status: Reverse-engineered from existing code (WebApi, Infrastructure, SQL Server scripts).
Language: Domain terms follow the code (French business terms such as *troll*, *guilde*, *mouche* are kept as-is in the ubiquitous language).

---

## 1. Context and Bounded Contexts

The system is a companion web API for the *MountyHall* game. It gives a player (a *troll*) a private, authenticated view of their game data, lets them share that data with other players through groups, and organises their hunting targets.

| Bounded Context | Responsibility | Main code locations |
|---|---|---|
| **Identity & Access** | Account registration, login, password and restricted-password management | `Infrastructure/Auth`, `WebApi/Auth` |
| **Troll Profile** | Snapshot of a troll's stats, situation, talents, equipment, flies and bonus/maluses | `Infrastructure/Profiles`, `WebApi/Auth` (profile endpoints) |
| **Troll Groups (Sharing)** | Groups, memberships, roles, invitations and ownership | `Infrastructure/Groups`, `WebApi/Groups` |
| **Hunting Groups** | Named sets of trolls to hunt, optionally linked to one sharing group | `Infrastructure/Groups`, `WebApi/Groups` |
| **Map View & Diplomacy** | Snapshot of what a troll sees on the map; ally/enemy relations | `Infrastructure/Views`, `Infrastructure/Diplomacy`, `WebApi/Views`, `WebApi/Diplomacy` |
| **Script Quota** | Per-troll budget of calls to MountyHall public scripts | `Infrastructure/ScriptCalls/ITrollScriptCallCounter.cs` |
| **Monster Reference** | Level, family and base name of monsters (static reference data) | `Domain/Monsters/MonsterLevelCalculator.cs` (JSON catalogues embedded) |

Context relationships:
- Identity & Access is upstream of every other context: all protected operations are scoped to the authenticated user and their `troll_number` claim.
- Troll Groups → Hunting Groups: a hunting group references sharing groups by identifier (`TrollHuntingGroupGroups`) and trolls by user identifier.
- Troll Profile, Map View and Diplomacy consume MountyHall through the *Script Quota* context; every external script call is counted.
- Troll Profile data is exposed to groups via `GET /api/groups/{groupId}/profiles` (cross-context read, authorised by group membership).

### Context map

| Upstream → Downstream | Pattern | Evidence in code |
|---|---|---|
| MountyHall (external) → Troll Profile, Map View | **Anticorruption Layer** | `Infrastructure/Profiles/TrollProfileAssembler.cs`, `Infrastructure/Views/MountyhallViewService.cs` translate raw feed strings into domain types (`MapPosition`, `TrollViewEntity`). |
| MountyHall (external) → Diplomacy | **Anticorruption Layer** | `DiplomacyRules.ParseTargetType` and `ParseRelation` convert the raw `"T"`/`"G"` codes into enums. |
| Identity & Access → all other contexts | **Open Host Service** | Authenticated user and `troll_number` claim are the shared contract for every protected endpoint. |
| Troll Groups → Hunting Groups | **Customer–Supplier by identifier** | `HuntingGroup` holds `Guid? SharingGroupId` and user identifiers, never the group object. |
| Troll Profile → Troll Groups (shared profiles) | **Customer–Supplier** | `WebApi/Groups/TrollGroupsController.cs` reads profile snapshots via the Profile repository, authorised by group membership. |
| Map View & Diplomacy → Troll Profile | **Partnership (shared map)** | Diplomacy classifies entities from the view, using the same troll identifiers. |
| Script Quota → Troll Profile, Map View, Diplomacy | **Shared Kernel** (infrastructure only) | Every external script call goes through the quota counter before MountyHall is called. |
| Monster Reference → Map View | **Published Language** | Static catalogues (`monstres.json`, `templates.json`) read through `MonsterLevelCalculator`. |

Frontend (`src/TrollIt.Web`) is a conformist consumer of the WebApi JSON contract. Its field names are preserved as-is.

---

## 2. Ubiquitous Language (Glossary)

| Term | Meaning in the code |
|---|---|
| **Troll** | A player character, identified in MountyHall by a numeric `TrollId` and by a `TrollNumber` (login). |
| **User** | The TrollIt account linked to one troll number. Identified by `Guid Id`. Has a `DisplayName`. |
| **Restricted password** | A MountyHall password with limited rights, required to call MountyHall scripts. Stored protected (encrypted), never in clear. |
| **Profile snapshot** | The last retrieved state of a troll (situation, characteristics, talents, etc.) with a `RetrievedAt` timestamp. |
| **Situation** | Position (`X`, `Y`, `N`), DLA, action points, exhaustion, combat counters and status flags of a troll. |
| **Characteristic** | A numeric stat (attack, dodge, health, …) with a base `Value`, a `BonusMalus` and a `MagicalBonusMalus`. |
| **Talent** | A spell or skill, with levels and a bonus. |
| **Fly (mouche)** | A permanent-style item granting bonuses; has a type, age and presence. The French display `Effect` is derived in WebApi (`TrollProfileLabels.cs`), not in the domain. |
| **Equipment** | An item worn at a position, with identification state, magic, weight and solidity. The French position label is derived in WebApi, not in the domain. |
| **Bonus/Malus** | A temporary modifier with a name, type, effect and duration. |
| **Sharing group (Groupe)** | A named community of users. Members have a role. |
| **Invitation** | A time-limited code allowing a user to join a sharing group. |
| **Hunting group (Groupe de chasse)** | A named list of trolls to hunt. Type is `private` or `shared`. |
| **Diplomacy** | A relation (`ally` or `enemy`) towards a troll (`T`) or a guild (`G`). |
| **View (Vue)** | A snapshot of entities visible from a position on the map: trolls, monsters, treasures, places, mushrooms. |
| **Monster level** | Level computed from a monster base name, an optional template (e.g. *Archi-*) and an age. The level labels (*Larve*, *Adulte*, *Vétéran*, …) are MountyHall game terms and stay in French in `MonsterLevelCalculator.cs`. |
| **Script call quota** | Number of calls to a MountyHall script in the last 24 hours, per category, with a configurable limit. |

### Language rules

- Identifiers, types, and API field names are in English (`TrollProfile`, `HuntingGroup`, `DiplomacyRelationKind`).
- French is kept only where it is a MountyHall game term that players see: monster level labels, fly and equipment position names. These are never used as identifiers.
- Raw MountyHall codes are kept as-is at the boundary: `"T"` (troll) and `"G"` (guild) for diplomacy targets, and the numeric level threshold of 4 or below for allies. They are converted to enums in `DiplomacyRules.cs`.
- Display labels in French (fly effects, equipment position names) belong to the WebApi layer, never to the domain.

---

## 3. Entities

### 3.1 User (Identity & Access) – Aggregate root
- **Identity:** `Id` (Guid).
- **Attributes:** `TrollNumber` (unique login), `DisplayName`, `PasswordHash`, `CreatedAt`. The restricted password is stored separately, protected, by the persistence layer.
- **Implementation:** `TrollIt.Domain.Auth.UserAccount`. Hashing and verification stay in the application layer (`IAccountPasswordHasher`). The aggregate receives a verification delegate, so it decides when the check runs, and stores the resulting hashes.
- **Behaviour:** `Register`, `ChangePassword(Func<bool> currentPasswordMatches, string newPasswordHash)`, `ResetPassword`. Registration, password and restricted-password changes are orchestrated by `UserController` (`api/users`), migration by `MigrationController` (`api/migration`), and login, logout and reset by `AuthController` (`api/auth`).
- Owns no other domain collections directly.

### 3.2 TrollProfile (Troll Profile) – Aggregate root (snapshot)
- **Identity:** `TrollId` (int), linked to a `UserId` in persistence.
- **Owns (value objects, see §4):** `TrollSituation`, `TrollCharacteristics`, spells, skills, flies, bonus/maluses, equipment.
- **Timestamps:** `RetrievedAt` (profile), `FliesRetrievedAt`, `EquipmentRetrievedAt`. Each sub-collection has its own freshness.
- Snapshot is replaced as a whole by `dbo.TrollProfiles_Refresh`; flies and equipment are replaced separately.

### 3.3 TrollGroup (Troll Groups) – Entity of the Sharing aggregate
- **Identity:** `Id` (Guid).
- **Attributes:** `Name` (2–64 characters, trimmed), `CreatedAt`, `OwnerUserId`.
- **Members:** `TrollGroupMember` (`GroupId`, `UserId`, `JoinedAt`, `Role`).
- **Invitations:** `GroupInvitation` (`Id`, `InviteCodeHash`, `CreatedAt`, `ExpiresAt`) held by the aggregate. The persistence layer adds `GroupId` and `InviteCodeProtected`.
- Read model returned to a user: `TrollGroup(Id, Name, CreatedAt, Role)` where `Role` is the viewer's role.

### 3.4 TrollHuntingGroup (Hunting Groups) – Aggregate root
- **Identity:** `Id` (Guid).
- **Attributes:** `Name` (2–64 characters), `Type` (`private` | `shared`), `CreatedByUserId`, `CreatedAt`.
- **References:** zero or one sharing group (`TrollHuntingGroupGroups`), a set of trolls by `UserId` (`TrollHuntingGroupTrolls`).

### 3.5 TrollDiplomacyRelation (Map View & Diplomacy) – Entity
- **Identity:** (owner user, `TargetType`, `TargetId`).
- **Attributes:** `TargetType` (`T` | `G`), `TargetId` (int), `Relation` (`ally` | `enemy`), optional resolved `TargetName`.
- Replaced as a whole for a user (`ReplaceForUserAsync`).

### 3.6 TrollView (Map View) – Snapshot entity
- `TrollView` = list of `TrollViewEntity` + `TrollViewOrigin` + `RetrievedAt`.
- `TrollViewEntity` identified by `Id`, located at (`X`, `Y`, `N`), with `Category` (`troll`, `monstre`, `tresor`, `lieu`, `champignon`) and optional enrichment (race, level, family, guild, diplomatic relation).

### 3.7 TrollScriptCallCounter (Script Quota) – Entity per troll
- Per troll number: call counts for the last 24 h in three categories, and one limit per category.

---

## 4. Value Objects

All of the following are immutable `record` types.

| Value object | Attributes | Notes |
|---|---|---|
| `TrollSituation` | X, Y, N, Dla, ActionPoints, Exhaustion, DodgeAttempts, Camouflaged, Invisible, Intangible, CounterAttackCount, ParadeCount, Hits, Glue, Underground, Course, Levitation, RetreatDirections | Position + status. |
| `TrollExhaustion` | Value, BonusMalus | |
| `TrollCharacteristics` | Attack, Dodge, Damage, Regeneration, MaximumHealth, CurrentHealth, Sight, MagicResistance, MagicMastery, Armor, Delay, Weight, Concentration | All 13 must be present. Exposes `InjuryPenaltyMinutes` (derived). |
| `TrollCharacteristic` | Value, BonusMalus, MagicalBonusMalus | Effective value = sum of the three. |
| `TrollTalent` | Id, Name, Levels, Bonus | Spells and skills share the type. |
| `TrollFly` | Id, Name, Type, Age, Presence | `Effect` derived from `Type` (normalised, accent-insensitive). |
| `TrollBonusMalus` | Name, Type, Effect, Duration | |
| `TrollEquipment` | Id, EquipmentPosition, Type, IsIdentified, Name, Magic, Description, Weight, Solidity | `EquipmentPositionName` derived from a bit-flag position. |
| `TrollGroupMember` | UserId, DisplayName, TrollNumber, Role | Read model. |
| `TrollGroupInvitation` / `CreatedTrollGroupInvitation` | Id, CreatedAt, ExpiresAt, InviteCode | Code is shown once at creation; only its SHA-256 hash is stored. |
| `HuntingGroupSharingGroup` | Id, Name | |
| `TrollGroupFavorite` | Type, Id | Favourite group or hunting group per user. Règle (`GroupFavoriteRules`) : un groupe favori exige l'appartenance au groupe ; un groupe de chasse partagé exige qu'il soit lié à un groupe dont l'utilisateur est membre ; un groupe de chasse privé exige que l'utilisateur en soit le créateur. Types valides : `GroupFavoriteTypes`. |
| `TrollScriptCallLimits` | DynamicLimit, StaticLimit, CounterLimit | |
| `TrollScriptCallCategoryUsage` | CallsLast24Hours, Limit | |
| `TrollViewOrigin` | HorizontalSight, X, Y, N | |
| `MonsterDefinition` / `TemplateDefinition` | Name, Family, BaseLevel / LevelModifier | Reference data loaded from embedded JSON. |

---

## 5. Aggregates and Invariants

### 5.1 Sharing aggregate (TrollGroup)
Aggregate root: `TrollGroup`. Members and invitations belong to it.

Roles (ordered by privilege): **owner** > **administrator** > **member**.

| Invariant | Enforced in |
|---|---|
| A group has exactly one owner. | Domain: `TrollGroup.TransferOwnership`, `SetMemberRole`, `RemoveMember`. |
| Only the owner can transfer ownership; the previous owner becomes administrator. | Domain: `TrollGroup.TransferOwnership`. |
| The new owner must already be a member. | Domain: `TrollGroup.TransferOwnership` (`GroupMemberNotFoundException`). |
| Only the owner can assign `member` or `administrator` roles. The owner role cannot be assigned through this path. | Domain: `TrollGroup.SetMemberRole` (role whitelist included). |
| Only owner or administrator can create or delete invitations. | Domain: `TrollGroup.EnsureCanManageInvitations`. |
| Only owner or administrator can remove another member; any member can leave. The owner cannot leave or be removed. | Domain: `TrollGroup.RemoveMember`, `Leave`. |
| An administrator may remove another administrator. Only the owner is protected. | Domain: `TrollGroup.RemoveMember`. |
| Removing a member also removes them from hunting groups that are linked only through this group. | SQL: `TrollGroups_RemoveMember` (data cleanup, no actor check). |
| An invitation code expires 24 hours after creation. Expired codes cannot be used. | Domain: `GroupInvitation.Lifetime` / `IsActive`, `TrollGroup.Join`, `TrollGroup.RevokeInvitation`. |
| Joining by an unknown code is rejected before any write. | Application: `JoinTrollGroupUseCase` (lookup, throws `GroupInvitationNotFoundException`); Domain: `TrollGroup.Join`. |
| Hunting group selections contain no empty or duplicate IDs. | Domain: `HuntingGroup.Create` / `Update` (`InvalidHuntingGroupSelectionException`). |
| Joining twice is idempotent (no duplicate membership). | `TrollGroups_Join`. |
| Group name: 2–64 characters after trimming. | Domain: `GroupName.Normalize` (`GroupName.MinLength` / `MaxLength`). WebApi request DataAnnotations use the same constants (`GroupRequests.cs`). |
| Group state is read and written in one transaction. `TrollGroups_Load` takes `UPDLOCK, HOLDLOCK` on the group, members and invitations before the Domain method runs. | SQL: `040-troll-groups-load.sql`; Infrastructure: `SqlTrollGroupRepository.ExecuteAggregateOperationAsync`. |
| Deleting a group removes hunting groups linked only to it. The procedure `TrollGroups_Delete` does this explicitly, in one transaction: it removes the troll and hunting group rows first, then the links to the group, then the group. The FK `FK_TrollHuntingGroupGroups_Groups` has no `ON DELETE CASCADE` (migration `018-remove-group-link-cascade.sql`), so no link is removed implicitly. | SQL: `014-troll-groups-delete.sql`, `018-remove-group-link-cascade.sql`; Domain: `TrollGroup.Delete` raises `GroupDeleted`. |

### 5.2 Hunting group aggregate (TrollHuntingGroup)
| Invariant | Enforced in |
|---|---|
| A hunting group is linked to at most one sharing group. | Domain: `HuntingGroup.Create`, `HuntingGroup.Update` (`InvalidHuntingGroupException`). |
| If linked to a sharing group, the creator must be owner or administrator of that group. | Domain: `HuntingGroup.Create`, `HuntingGroup.Update` (`GroupAccessDeniedException`). |
| A private hunting group (no sharing group) belongs to its creator; only the creator can update or delete it. | Domain: `HuntingGroup.Update`, `HuntingGroup.Delete`. |
| A private hunting group (no sharing group) cannot include the creator. | Domain: `HuntingGroup.Create`, `HuntingGroup.Update`. |
| Every selected troll must belong to the linked sharing group, or (for private groups) share a group with the creator. | Domain: `HuntingGroup.EnsureTrollsAllowed`. |
| A troll's profile and view are shared with a viewer when the owner belongs to a group the viewer belongs to. | Domain: `ProfileSharingRules.IsSharedWith`; Application: `SharedProfileOwnerLocator`. Repository only returns group member ids (`GetViewerGroupMembersAsync`). |
| Type is `shared` when linked to a group, otherwise `private`. | Domain: `HuntingGroup.Create`. |
| Name: 2–64 characters, trimmed. | Domain: `GroupName.Normalize`. |

Persistence note: `SqlTrollHuntingGroupRepository` runs the Domain checks for create, update and delete inside a transaction, with `UPDLOCK, HOLDLOCK` on the hunting group row. The former stored procedures `TrollHuntingGroups_Update`, `_Create` and `_Delete` were unused and have been removed.

### 5.3 User aggregate
| Invariant | Enforced in |
|---|---|
| One account per `TrollNumber` (`UserAlreadyExistsException`). | `IUserRepository`, `UserController` (register). |
| Troll number is trimmed and non-empty (`TrollNumber.Parse`). A MountyHall troll id converts to a troll number only through `TrollNumber.FromMountyHallTrollId`. A password change requires the current password, checked by the aggregate before any change (`UserAccount.ChangePassword`). | `TrollNumber`, `UserAccount`. |
| A troll's MountyHall credentials must be valid to register or change restricted password. | `UserController` (`InvalidTrollCredentialsException`). |
| Restricted password is stored only protected (data protection, purpose `TrollIt.MountyHallRestrictedPassword.v1`). | `UserController`. |

### 5.4 Profile snapshot
| Invariant | Enforced in |
|---|---|
| A profile must contain all 13 characteristics. | `TrollProfileAssembler.GetCharacteristic` (throws `InvalidOperationException`). |
| Talent levels are ordered by ordinal. | `TrollProfileAssembler`. |
| Profile data is only refreshed from MountyHall with valid restricted credentials. | `MountyhallProfileService`. |

### 5.5 Script call quota
| Invariant | Enforced in |
|---|---|
| Each MountyHall script belongs to exactly one category: Dynamic, Static or Counters. Unknown scripts are rejected. | `TrollScriptCallCategories.GetCategory`. |
| When a category limit is reached, further calls are refused. | `TrollScriptCallCategoryUsage.EnsureCanCall` (Domain), checked by `SqlTrollScriptCallCounter` from `TrollScriptCalls_GetUsage` before `TrollScriptCalls_Increment`. Race between check and record is accepted. |
| Limits are configurable per troll, within 0–24 (dynamic), 0–10 (static) and 0–4 (counters). | Domain: `TrollScriptCallLimits` (`TrollScriptCallLimitOutOfRangeException`); `TrollScriptCallLimits_Set` (lock only). |

---

## 6. Domain Events

Aggregates raise events; the repository dispatches them through `IDomainEventDispatcher` after the transaction commits, then clears them.

**Implemented (raised by the Domain):**
- `TrollGroup`: `GroupCreated`, `GroupRenamed`, `GroupDeleted`, `GroupInvitationIssued`, `GroupInvitationRevoked`, `GroupMemberJoined`, `GroupMemberRemoved`, `GroupMemberRoleChanged`, `GroupOwnershipTransferred`.
- `HuntingGroup`: `HuntingGroupCreated`, `HuntingGroupUpdated`, `HuntingGroupDeleted`.

**Current consumer:** `LoggingDomainEventDispatcher` only logs them. No subscriber reacts yet.

**Candidates (not raised yet, add only when a consumer exists):**

| Event | Trigger | Consumers (potential) |
|---|---|---|
| `TrollProfileRefreshed` | `TrollProfiles_Refresh` | Cache invalidation of group views. |
| `ScriptCallLimitReached` | Quota refused (51001) | Alerting. |
| `DiplomacyReplaced` | `ReplaceForUserAsync` | Map enrichment. |

---

## 7. Use Cases (application-level commands and queries)

| Area | Command / Query | Actor | Key rule |
|---|---|---|---|
| Identity | Register, Login, Logout, Reset password, Change password, Update restricted password | Anonymous / User | Valid MountyHall credentials required. |
| Profile | Get profile; Refresh profile, bonus/maluses, flies, equipment | User (own) or group member (shared) | Quota counted per script. |
| Groups | Create, Rename, Delete, Get mine | User | Creator becomes owner. Delete and rename: owner (see procedure rules). |
| Groups | Join by invitation code | User | Code must be unexpired. |
| Groups | Get members, invitations, profiles | Member | Viewer must be a member. |
| Groups | Create / delete invitation | Owner, Administrator | — |
| Groups | Remove member, Leave | Owner/Admin, or self | Owner cannot be removed or leave. |
| Groups | Set member role | Owner | Only `member` / `administrator`. |
| Groups | Transfer ownership | Owner | Target must be a member. |
| Groups | Favourite group | User | Favourite is per user. |
| Hunting | Get, Create, Update, Delete | User | See §5.2. |
| Map | Get view, refresh view, shared view | User or group member | Quota counted. |
| Diplomacy | Get, Replace | User | Relation `ally` or `enemy`; target `T` or `G`. |
| Quota | Get usage, Set limits | User | — |

---

## 8. Open Questions and Ambiguities

1. **Group deletion rules:** resolved in code. Only the owner may delete (`TrollGroup.Delete`). Hunting groups linked only to this group are deleted; those also linked to other groups keep their link. Confirm this is the intended product behaviour.
2. **Leave vs. remove for administrators:** resolved. An administrator may remove another administrator; only the owner is protected (`TrollGroup.RemoveMember`).
3. **Invitation reuse:** codes are multi-use until expiry. Confirm this is intended (no max-uses limit exists).
4. **Profile freshness:** `RetrievedAt` timestamps exist but no staleness threshold was found in the reviewed code. Confirm whether snapshots should expire.
5. **Script quota window:** the 24-hour rolling window is implied by `CallsLast24Hours`. Confirm the exact definition (rolling vs. calendar day).
6. **Diplomacy scope:** guild relations come from a public directory, custom relations from the user. Confirm precedence when both exist for the same target.
7. **Fly effects:** the French effect texts are business rules encoded in code; confirm they match the game version.
8. **Monster level:** computed from a bundled JSON catalogue. Confirm the catalogue is the source of truth and how unknown monsters are handled (currently `null`).
9. **Restricted password rotation:** `RestrictedPasswordProtected` is updated when the restricted password changes; confirm whether old protected values must be invalidated.
10. **Owner transfer without owner:** no path exists to recover a group whose owner account is deleted. Confirm whether this is out of scope.

---

## 9. Recommended Refactoring Direction

- Keep the **Troll Groups** and **Hunting Groups** aggregates as the main candidates for pure domain objects. The Domain is the single source of truth for actor authorization (name rules, role checks, delete, invitation management, member removal, role changes, ownership transfer). Stored procedures keep only data-integrity guards (existence, valid role value, target membership) and the `UPDLOCK, HOLDLOCK` locks taken inside the repository transaction.
- Test the domain rules with `tests/TrollIt.Domain.Tests` (xUnit v3, run with `dotnet test`; `global.json` selects the Microsoft.Testing.Platform runner).
- Keep **TrollProfile** as a read-model snapshot (immutable value objects already in place). Do not make it an aggregate with behaviour unless refresh rules need enforcement.
- Separate **MountyHall integration** (HTTP scripts, quota) from the domain: `TrollScriptCallCounter` is an infrastructure concern wrapped around external calls.
- Introduce further domain events (§6) only where a real consumer exists.
- Time: use cases obtain the current instant from the injected `TimeProvider`, never `DateTime.UtcNow`, so tests can control it.
- MountyHall troll ids (int) and TrollIt troll numbers (string login) are the same MountyHall identifier. Convert them only with `TrollNumber.FromMountyHallTrollId`.
- Do not model the **Monster Reference** as an aggregate; keep it a read-only reference service.
