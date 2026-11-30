# TrollIt

TrollIt est un outil communautaire indépendant destiné aux joueurs de
[MountyHall](https://www.mountyhall.com/). Il a pour objectif de récupérer des
informations sur les trolls à l’aide de scripts publics accessibles depuis
[sp.mountyhall.com](https://sp.mountyhall.com/), puis de faciliter leur
consultation et leur partage entre utilisateurs.

## Connexion

Le compte TrollIt est associé au troll du joueur. Lors de la création du
compte, l’utilisateur renseigne :

- **Identifiant :** le numéro du troll. Son nom est récupéré depuis le profil
  renvoyé par le script public.
- **Mot de passe restreint du troll :** le mot de passe configuré dans
  MountyHall pour autoriser l’accès au script public.
- **Mot de passe TrollIt :** un mot de passe distinct, choisi par l’utilisateur
  et utilisé pour se connecter à l’application.

Le mot de passe restreint sert à récupérer les informations via le script
public ; il n’est pas utilisé pour se connecter à TrollIt. Il est distinct du
mot de passe habituel du compte MountyHall : ne saisissez pas ce dernier dans
TrollIt. TrollIt chiffre ce secret avant de le stocker. En production, le
trousseau de clés ASP.NET Core Data Protection doit être conservé de façon
persistante et sécurisée pour permettre son déchiffrement après un redémarrage
ou un déploiement. L’image de l’API stocke ces clés dans
`/var/lib/trollit/data-protection-keys`. En production, montez toujours le même
volume Docker persistant à cet emplacement (par exemple
`--mount type=volume,source=trollit-data-protection,target=/var/lib/trollit/data-protection-keys`).
Ne supprimez pas ce volume lors d’un redéploiement et limitez son accès : il
contient les clés nécessaires au déchiffrement des secrets stockés.

## Fonctionnalités visées

- Récupérer les informations autorisées via les scripts publics de MountyHall.
- Rassembler ces informations dans un espace dédié au troll.
- Partager les informations récupérées avec la communauté TrollIt.
- Consulter la diplomatie publique des guildes et gérer sa propre diplomatie personnalisée.

La page **Diplomatie** affiche les relations publiques de la ou des guildes du troll, et permet
d'enregistrer des relations personnelles envers des trolls ou des guildes. Ces relations
personnelles sont privées et priment sur la diplomatie de guilde pour les cibles correspondantes.
La règle de MountyHall est appliquée aux rangs publics : un niveau inférieur ou égal à 4 indique
un allié, un niveau supérieur indique un ennemi.

Les données accessibles dépendront des scripts publics configurés et des
autorisations accordées par MountyHall. TrollIt est un projet indépendant et
n’est ni développé ni approuvé par l’équipe de MountyHall.

## État du projet

Le dépôt contient une interface web avec création de compte par numéro de troll,
mot de passe restreint et mot de passe TrollIt, ainsi que connexion avec le
numéro de troll et le mot de passe TrollIt. À l’inscription, le script public
SP_Profil4 valide les identifiants et fournit le nom du troll. Le profil complet
est conservé en JSON et ses caractéristiques principales sont aussi stockées dans
des tables SQL structurées ; le tableau de bord les affiche au propriétaire du
compte. Les utilisateurs partagent ces informations en créant ou en rejoignant
des groupes avec un code d’invitation ; les membres voient les caractéristiques,
les PV et la fatigue des autres membres, sans exposer leur position. Le mot de
passe restreint est stocké chiffré.
