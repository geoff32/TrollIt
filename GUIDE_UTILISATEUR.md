# Guide utilisateur de TrollIt

TrollIt rassemble les informations autorisées de votre troll MountyHall dans un
espace personnel. Il permet également de consulter et partager certains
profils avec d'autres utilisateurs.

TrollIt est indépendant de MountyHall : il ne remplace pas le jeu ni
l'administration des guildes.

## Créer un compte

Depuis la page d'inscription, renseignez :

- le numéro de votre troll ;
- le mot de passe restreint MountyHall utilisé pour autoriser les scripts
  publics ;
- un mot de passe TrollIt d'au moins 12 caractères.

Utilisez un mot de passe restreint dédié aux scripts publics, jamais votre mot
de passe principal MountyHall. TrollIt vérifie les informations à l'inscription
avec le profil public du troll.

## Se connecter et se déconnecter

La connexion utilise le numéro du troll et le mot de passe TrollIt. Une fois
connecté, utilisez `Quitter` dans la barre supérieure pour fermer la session.

## Tableau de bord

La page d'accueil affiche :

- le nom, le numéro, la race, le niveau et la position du troll ;
- les points de vie, la fatigue et la date de dernière actualisation ; la durée
  du tour tient compte des bonus/malus physiques et magiques, du poids et du
  malus de blessure (250 minutes multipliées par la proportion de PV manquants) ;
- les caractéristiques, bonus et malus actifs, talents, compétences et sorts du profil ;
- l'équipement du troll, avec les objets portés ou transportés, leur magie, leur
  description, leur poids et leur solidité ;
- les appels aux scripts publics MountyHall des dernières 24 heures, répartis
  entre scripts dynamiques, statiques et compteur d'appels ;
- une vue tactique autour du troll.

Le bouton d'actualisation du profil récupère les données depuis les scripts
publics MountyHall. L'ancien profil reste disponible si la récupération échoue.
Dans la section « Bonus et malus actifs », utilisez « Actualiser les bonus/malus »
pour récupérer séparément cette liste via `SP_Bonusmalus.php`. Cette action ne
rafraîchit pas les autres données du profil et le bouton d'actualisation du profil
ne modifie pas les bonus/malus enregistrés.

Dans la section « Équipement », le bouton « Actualiser l’équipement » récupère
uniquement les objets via `SP_Equipement.php` : cette action ne rafraîchit ni le
profil ni les bonus/malus. La date de récupération de l'équipement est affichée
séparément. Les objets portés sont mis en évidence et présentés par emplacement ;
les autres objets sont regroupés par type dans des sections repliées par défaut.
Chaque fiche affiche la magie, la description, le poids (en minutes) et la solidité.

Depuis `Profil`, consultez ces compteurs pour votre troll et définissez, si vous le
souhaitez, des limites inférieures aux maxima MountyHall par période glissante de
24 heures : 24 appels dynamiques, 10 statiques et 4 appels au compteur `SP_Appels`.
La page indique la consommation sous la forme « appels effectués / limite appliquée ».
Vous pouvez réduire chaque limite jusqu'à zéro, mais pas la relever au-dessus du
maximum officiel. Les limites s'appliquent aux appels de tous les scripts de la
même catégorie, cumulés pour ce troll. Lorsqu'une limite est atteinte, les nouveaux
appels de cette catégorie sont refusés jusqu'à ce que des appels sortent de la
fenêtre des dernières 24 heures.

Le détail d'un troll partagé affiche également ses compteurs. Vous pouvez les
consulter si le troll partage son profil avec l'un de vos groupes ; seul le
propriétaire du compte peut modifier les limites.

Les limites par défaut suivent la [documentation des scripts publics MountyHall](https://sp.mountyhall.com/).
Les compteurs antérieurs à l'activation du suivi horodaté ne permettent pas de
reconstituer une fenêtre glissante : les appels affichés sont comptabilisés depuis
la mise en service de cette fonction.

## Vue tactique

La vue tactique présente les trolls, monstres, trésors, lieux et champignons
du voisinage.

Vous pouvez :

- déplacer la carte et modifier son niveau de zoom ;
- ajuster le rayon horizontal et la profondeur affichée ;
- filtrer les monstres par nom, famille, numéro ou niveau ;
- rechercher les trolls par numéro, nom ou guilde ;
- afficher une case pour consulter les éléments qui s'y trouvent ;
- épingler les détails d'une case.
- consulter les relations diplomatiques alliées ou ennemies associées aux
  éléments affichés.

Un bouton permet de récupérer une nouvelle vue depuis MountyHall. Le contenu
affiché peut donc dépendre des autorisations accordées au mot de passe restreint
et du moment de la récupération.

## Groupes d'accès

Depuis `Groupes`, vous pouvez créer un groupe ou rejoindre un groupe existant
avec son code d'invitation.

Les rôles sont :

- **Membre** : consultation des profils partagés du groupe ;
- **Administrateur** : gestion des invitations, des membres et des groupes de
  chasse partagés ;
- **Propriétaire** : tous les droits d'administration, renommage ou suppression
  du groupe, changement de rôle des membres et transfert de propriété.

Les administrateurs peuvent générer une invitation valable 24 heures. Le code
est affiché une fois à sa création ; il peut ensuite être révoqué depuis la
liste des invitations en cours.

Le propriétaire peut également renommer ou supprimer un groupe. L'accès aux
profils partagés cesse pour les membres retirés ou pour les membres d'un groupe
supprimé.

## Profils partagés

Depuis `Partages`, la liste rassemble les trolls qui partagent leur profil avec
l'un de vos groupes.

Vous pouvez filtrer les résultats par :

- groupe d'accès ou groupe de chasse ;
- numéro de troll ;
- race ;
- disponibilité estimée selon les points d'action et la DLA.

Chaque résultat indique le troll, sa race, son niveau, ses points de vie,
sa position lorsqu'elle est disponible, sa DLA, sa prochaine DLA estimée et sa
date de mise à jour.

Cliquez sur le nom du troll pour consulter son profil partagé. Ce détail
présente les caractéristiques, bonus et malus actifs, talents, compétences,
sorts, équipements et la vue tactique correspondante. Le bouton « Actualiser les
bonus/malus » dans cette section récupère uniquement les bonus/malus du troll partagé.
Le bouton « Actualiser l’équipement » actualise séparément son équipement.

L'action « Actualiser le profil » met à jour séparément les autres informations du
troll concerné. Ces actualisations sont soumises aux limites d'appels des scripts
publics et aux droits de l'application sur les données du troll.

## Groupes de chasse

Les groupes de chasse permettent de filtrer rapidement une liste de trolls.
Ils n'accordent aucun nouvel accès aux profils.

### Groupe de chasse partagé

Un administrateur ou un propriétaire peut créer un groupe de chasse associé à
un groupe d'accès. Les membres disponibles sont les trolls membres de ce groupe
qui partagent leur profil.

### Groupe de chasse privé

Chaque utilisateur peut créer ses propres groupes de chasse à partir des
profils déjà partagés avec lui. Ces groupes ne sont visibles que par leur
créateur.

Dans chaque groupe de chasse, vous pouvez modifier le nom, sélectionner les
trolls inclus, définir le groupe comme favori ou supprimer le groupe.

### Favori

La notion de favori regroupe les groupes d'accès et les groupes de chasse.
Chaque utilisateur peut choisir un seul groupe d'accès, groupe de chasse partagé
ou groupe de chasse privé comme favori.

Le favori sert de filtre par défaut dans les pages de profils partagés. Il permet
de retrouver rapidement les profils associés au groupe sélectionné.

## Diplomatie

La page `Diplomatie` présente :

- les relations publiques des guildes auxquelles appartient le troll ;
- vos relations personnelles allié ou ennemi.

Pour ajouter une relation personnalisée, choisissez Troll ou Guilde, saisissez
son numéro et indiquez Allié ou Ennemi. Un troll ou une guilde déjà configuré
peut être retiré ou avoir sa relation modifiée.

Les relations personnalisées sont privées : elles sont utilisées dans TrollIt
et prévalent sur une relation publique de guilde pour la même cible. Elles ne
modifient pas la diplomatie officielle dans MountyHall.

## Confidentialité

- Ne communiquez ni votre mot de passe principal MountyHall ni votre mot de
  passe TrollIt.
- Ne partagez les codes d'invitation qu'avec les utilisateurs autorisés.
- Les informations visibles dépendent des profils récupérés et des groupes
  auxquels vous appartenez.
- Les caractéristiques strictement publiques ou autorisées par les scripts
  MountyHall peuvent évoluer sans action directe de TrollIt.
