# TrollIt

TrollIt est une application communautaire indépendante pour les joueurs de
[MountyHall](https://www.mountyhall.com/).

Elle utilise les scripts publics MountyHall autorisés pour récupérer les
profils, les vues tactiques et les données de diplomatie d'un troll, puis les
présente dans une interface Next.js. TrollIt permet aussi de partager certaines
informations avec des groupes d'utilisateurs et de gérer des relations
diplomatiques personnelles.

TrollIt est un projet indépendant : il n'est ni développé ni approuvé par
l'équipe de MountyHall.

## Fonctionnalités

- **Compte lié à un troll** : création avec le numéro du troll, son mot de
  passe restreint MountyHall et un mot de passe TrollIt distinct.
- **Profil MountyHall** : caractéristiques, points de vie, fatigue, compétences,
  sorts, bonus/malus actifs, équipement, position, DLA et date de dernière
  récupération.
- **État du troll** : affichage des situations actives (camouflage, invisibilité,
  intangibilité, glue, position à terre, course ou lévitation) et des actions
  programmées (contre-attaques, parades et retraites).
- **Actualisation du profil** : récupération à la demande depuis les scripts
  publics ; les données sont conservées dans les tables relationnelles.
- **Actualisation indépendante des bonus/malus** : le script `SP_Bonusmalus.php`
  met à jour uniquement les bonus/malus actifs, sans rafraîchir le profil.
- **Équipement** : récupération indépendante via `SP_Equipement.php`, avec les objets
  portés ou transportés, leur magie, leur description, leur poids et leur solidité.
  Les équipements sont conservés sous forme relationnelle.
- **Compteurs des scripts publics** : consommation par catégorie sur les
  dernières 24 heures, affichée dans le profil personnel et les profils partagés.
  Chaque utilisateur peut réduire les limites de son troll sous les plafonds
  MountyHall (24 dynamiques, 10 statiques et 4 appels à `SP_Appels`) ; les appels
  sont refusés lorsque la limite de la catégorie est atteinte.
- **Vue tactique** : carte des trolls, monstres, trésors, lieux et champignons
  autour du troll, avec filtres, recherche et affichage des relations
  diplomatiques.
- **Partage entre membres** : groupes avec code d'invitation, rôles membre,
  administrateur et propriétaire, invitations de 24 heures, favoris et profils
  partagés. Les administrateurs et propriétaires peuvent créer, consulter,
  partager ou révoquer les invitations ; elles restent utilisables par plusieurs
  personnes jusqu'à expiration ou révocation.
- **Groupes de chasse** : groupes privés ou associés à un groupe de partage,
  avec gestion des trolls inclus. Les groupes partagés sont liés à un groupe
  d'accès et visibles par ses membres ; leur gestion est réservée aux
  administrateurs et propriétaires. Les groupes privés sont visibles et
  modifiables uniquement par leur créateur. Ils servent de filtres dans les
  profils partagés et n'accordent aucun accès supplémentaire.
- **Diplomatie** : lecture de la diplomatie publique des guildes et ajout de
  relations privées allié/ennemi pour des trolls ou des guildes. Une relation
  personnalisée prévaut sur celle de la guilde pour sa cible.
- **Gestion de session** : authentification par cookie sécurisé, avec expiration
  glissante.
- **Mot de passe oublié** : réinitialisation du mot de passe TrollIt après
  vérification du numéro de troll et de son mot de passe restreint MountyHall,
  qui est également mis à jour dans TrollIt après validation.
- **Sécurité du compte** : depuis le profil, modification du mot de passe
  TrollIt (mot de passe actuel requis) ou remplacement du mot de passe
  restreint MountyHall, vérifié auprès de MountyHall avant enregistrement.

## Architecture

Le dépôt contient quatre projets .NET/Aspire et une application Next.js :

```text
src/
├── TrollIt.AppHost/       # Orchestration .NET Aspire
├── TrollIt.ServiceDefaults/ # Résilience, télémétrie et découverte des services
├── TrollIt.Infrastructure/ # Accès SQL, profils, vues et intégration MountyHall
├── TrollIt.WebApi/        # API ASP.NET Core et authentification par cookie
└── TrollIt.Web/           # Interface Next.js 16 / React 19
database/
└── sqlserver/scripts/
    ├── schema/            # Création et évolution des tables
    └── procedures/        # Procédures stockées utilisées par l'application
```

L'AppHost lance SQL Server, l'API ASP.NET Core et l'application Next.js. Il
initialise aussi la base `trollit` à partir des scripts SQL présents dans
`database/sqlserver/scripts/`.

## Prérequis

- .NET SDK 11
- Node.js compatible avec Next.js 16
- Docker, nécessaire pour SQL Server
- .NET Aspire CLI ou l'environnement de développement adapté pour démarrer
  l'AppHost

## Démarrage en développement

Depuis la racine du dépôt :

```bash
dotnet run --project src/TrollIt.AppHost
```

Aspire démarre SQL Server avec un volume persistant, crée ou met à jour la base
`trollit`, lance l'API et ouvre l'interface Next.js avec son certificat HTTPS de
développement.

Pour ouvrir directement les services indépendants :

```bash
cd src/TrollIt.WebApi
dotnet run
```

```bash
cd src/TrollIt.Web
npm install
npm run dev
```

L'interface Next.js utilise `TROLLIT_API_URL` pour joindre l'API (localhost
sur le port configuré par défaut).

## Compilation

API, infrastructure et AppHost :

```bash
dotnet build TrollIt.slnx
```

Interface web :

```bash
cd src/TrollIt.Web
npm run typecheck
npm run build
```

## CI/CD

GitHub Actions compile et publie les images
`ghcr.io/geoff32/trollit/webapi` et `ghcr.io/geoff32/trollit/web`.
Les mises à jour de `main` sont ensuite déployées par SSH sur l'hôte Docker ;
les autres brancheFs ne déclenchent pas le déploiement. L'interface web écoute
sur le port 3000 et utilise l'API publiée sur le port 8083.

Configurez les secrets du dépôt GitHub suivants :

- `DEPLOY_HOST` : nom d'hôte ou adresse IP du serveur ;
- `DEPLOY_USER` : utilisateur SSH autorisé à exécuter Docker ;
- `DEPLOY_SSH_KEY` : clé privée SSH ;
- `TROLLIT_CONNECTION_STRING` : chaîne de connexion SQL Server ;
- `DEPLOY_PORT` : port SSH, facultatif (22 par défaut).

Le serveur doit avoir Docker installé et pouvoir accéder aux ports 8083 (API)
et 3000 (interface web). L'API reçoit la chaîne de connexion via
`ConnectionStrings__trollit` et conserve les clés Data Protection dans le volume
Docker `trollit-data-protection`.
Le package GHCR doit autoriser l'accès `GITHUB_TOKEN` du dépôt.

## Configuration

### Connexion et scripts MountyHall

Les scripts sont configurés dans `src/TrollIt.WebApi/appsettings.json` :

```json
{
  "Mountyhall": {
    "PublicScriptBaseUrl": "https://sp.mountyhall.com/"
  }
}
```

La chaîne de connexion SQL Server est fournie par Aspire avec le nom
`trollit`. Pour lancer l'API séparément, configurez `ConnectionStrings:trollit`
dans la configuration ASP.NET Core.

### Protection des données

Le mot de passe restreint MountyHall est chiffré via ASP.NET Core Data
Protection avant son stockage.

En développement, l'AppHost conserve les clés dans
`src/TrollIt.AppHost/.aspire/data-protection-keys`.

En production, configurez `DataProtection:KeysPath` vers un emplacement
persistant accessible uniquement au compte d'exécution de l'API. L'image Docker
utilise `/var/lib/trollit/data-protection-keys` et déclare ce chemin comme
volume.

```bash
docker build -f src/TrollIt.WebApi/Dockerfile -t trollit-api .
docker run \
  --mount type=volume,source=trollit-data-protection,target=/var/lib/trollit/data-protection-keys \
  -p 8080:8080 \
  trollit-api
```

Ne supprimez pas le volume contenant les clés et ne partagez pas son contenu :
il permet de déchiffrer les secrets enregistrés en base.

## Base de données

L'AppHost crée automatiquement la base `trollit` puis exécute les scripts dans
l'ordre lexicographique des dossiers `schema` puis `procedures`. SQL Server
utilise un volume Docker persistant.

La base conserve notamment :

- les comptes et mots de passe TrollIt ;
- les mots de passe restreints chiffrés ;
- les profils et leurs données structurées ;
- les équipements et leur date de récupération, dans des tables relationnelles ;
- les vues tactiques ;
- les événements d'appels aux scripts publics horodatés et les limites configurées
  par troll ;
- les groupes, invitations, membres, favoris et groupes de chasse ;
- les relations diplomatiques personnelles.

## Sécurité et confidentialité

- N'utilisez jamais votre mot de passe principal MountyHall dans TrollIt.
- Utilisez uniquement le mot de passe restreint configuré pour autoriser les
  scripts publics.
- Les positions des trolls partagés sont visibles uniquement dans les groupes
  auxquels leur propriétaire les a rendus accessibles.
- Les relations diplomatiques personnalisées sont privées.
- Les données accessibles dépendent des scripts publics configurés et des
  autorisations accordées par MountyHall.
