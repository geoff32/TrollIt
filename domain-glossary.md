# TrollIt – Glossaire du domaine

Termes du langage omniprésent. Les termes métier français (*troll*, *guilde*, *mouche*) sont conservés tels quels. Voir aussi [domain-specification.md](domain-specification.md).

## Identité et accès

| Terme | Définition | Code |
|---|---|---|
| **Compte (UserAccount)** | Agrégat racine d'un joueur authentifié : identifiant, numéro de troll, nom d'affichage, hash du mot de passe. | `Domain/Auth/UserAccount.cs` |
| **Numéro de troll (TrollNumber)** | Identifiant MountyHall du troll, sans espaces en bordure, jamais vide. Clé de connexion. | `Domain/Auth/TrollNumber.cs` |
| **Nom d'affichage** | Nom affiché du compte. Vaut le nom du profil MountyHall, ou « Troll {numéro} » à défaut. | `Domain/Auth/UserAccount.cs` |
| **Mot de passe restreint** | Mot de passe MountyHall du troll, conservé protégé (chiffré) pour interroger MountyHall. Hors agrégat. | `IRestrictedPasswordStore` |
| **Import de migration** | Création d'un compte pour un troll existant, uniquement si le mot de passe restreint est valide. | `ImportMigrationAccountUseCase` |
| **Réinitialisation de mot de passe** | Remplace le mot de passe ; le nom d'affichage est remplacé par le nom du profil MountyHall s'il est fourni. | `UserAccount.ResetPassword` |

## Profils

| Terme | Définition | Code |
|---|---|---|
| **Profil (TrollProfile)** | Instantané des données d'un troll : caractéristiques, situation, sorts, compétences, équipement, mouches. | `Domain/Profiles` |
| **Situation** | État courant du troll : position, DLA, PA, épuisement, parades, contre-attaques, etc. | `TrollSituation` |
| **Mouche (Fly)** | Mouche posée sur un troll, récupérée à la demande. | `Profiles/Ports` |
| **Propriétaire de profil** | Troll dont le profil est consulté : soit le viewer lui-même, soit un troll partageant un groupe avec lui. | `TrollProfileOwnerResolver` |

## Groupes et partage

| Terme | Définition | Code |
|---|---|---|
| **Groupe (TrollGroup)** | Ensemble de trolls partageant leurs données (profil, vue). Possède des membres et des invitations. | `Domain/Groups/TrollGroup.cs` |
| **Membre** | Troll appartenant à un groupe, avec un rôle. | `TrollGroup` |
| **Rôle** | Droits d'un membre dans son groupe. | `TrollGroupRole` (`Domain/Groups/TrollGroupRole.cs`) |
| **Invitation** | Demande d'un troll à rejoindre un groupe, à accepter ou refuser. | `TrollGroup` |
| **Groupe de chasse (HuntingGroup)** | Ensemble nommé de trolls cibles, éventuellement lié à des groupes de partage. Agrégat chargé et persisté via `IHuntingGroupWriter` dans une transaction. | `Domain/Groups`, `Application/Groups/Ports` |

## Vues et diplomatie

| Terme | Définition | Code |
|---|---|---|
| **Vue (TrollView)** | Instantané de ce qu'un troll voit sur la carte. | `Domain/Views` |
| **Carte (Map)** | Représentation spatiale utilisée par la vue. | `Domain/Map` |
| **Diplomatie (TrollDiplomacy)** | Relations alliés et ennemis entre trolls. | `Domain/Diplomacy` |

## Quota et monstres

| Terme | Définition | Code |
|---|---|---|
| **Appel de script** | Appel à un script public MountyHall, compté par troll. | `ScriptCalls` |
| **Quota** | Budget d'appels de scripts alloué à un troll. | `GetScriptCallUsageUseCase` |
| **Monstre** | Donnée de référence : niveau, famille, nom de base. | `Domain/Monsters` |

## Événements de domaine

| Terme | Définition | Code |
|---|---|---|
| **Événement de domaine** | Fait métier survenu après un changement d'état, publié après commit. | `Domain/DomainEvent.cs` |

## Ambiguïtés connues

- « Groupe » désigne un groupe de partage (`TrollGroup`) dans le code de partage, et un groupe de chasse (`HuntingGroup`) dans le code de chasse. Préférer le nom complet.
- « Vue » et « profil » sont deux instantanés distincts ; ne pas les confondre.
