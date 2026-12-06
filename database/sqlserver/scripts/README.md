# Scripts SQL Server

Les scripts versionnés de création et d'évolution de la base SQL Server sont conservés
dans ce répertoire. Dapper appelle les procédures stockées définies ici ; le code .NET
ne doit pas être la source cachée de création du schéma.

Organisation des scripts :

```text
scripts/
  schema/       Tables, contraintes et index
  procedures/   Procédures stockées appelées par l'application
  seed/         Données de référence ou de développement uniquement
```

L'AppHost Aspire charge les scripts `schema/` puis `procedures/`, par ordre alphabétique dans
chaque répertoire, et les applique via `WithCreationScript` lors de la création de la ressource
de base de données SQL Server. Les scripts sont séparés en lots avec `GO`. Les scripts `seed/`
sont réservés aux données de référence ou de développement et ne sont pas appliqués automatiquement.
Le profil MountyHall récupéré à l'inscription est stocké dans les tables relationnelles
`dbo.TrollProfiles`, `dbo.TrollProfileCharacteristics`, `dbo.TrollProfileTalents` et
`dbo.TrollProfileTalentLevels`, dans la même transaction que le compte. Les bonus et malus actifs
sont récupérés indépendamment via `SP_Bonusmalus.php` et conservés dans
`dbo.TrollProfileBonusMaluses` pour le profil partagé.
Les données de situation du troll — position, DLA, fatigue, camouflage, invisibilité,
intangibilité, actions programmées, glue, position à terre, course, lévitation et retraites —
sont stockées dans les colonnes relationnelles de `dbo.TrollProfiles`.
L'équipement est récupéré séparément via `SP_Equipement.php` et stocké sous forme relationnelle
dans `dbo.TrollProfileEquipment`, avec sa date de récupération dans
`dbo.TrollProfileEquipmentSnapshots`. Le schéma initial est défini directement dans
`schema/015-create-troll-profile-equipment.sql` ; aucun script de migration ou de conversion
des anciennes données d'équipement n'est conservé. Ce script initialise une base neuve et ne
modifie pas une table d'équipement déjà présente ; une base locale créée avec un ancien schéma
doit être recréée pour utiliser le schéma actuel.
Les mouches sont récupérées via le script MountyHall `SP_Mouche.php` uniquement
lors de leur actualisation dédiée, et non à l'inscription, à la réinitialisation
du mot de passe ou à l'actualisation du profil. Dans le code et la base, elles sont nommées en anglais : le modèle
`TrollFly`, la collection `Flies` et les tables `dbo.TrollProfileFlies` et
`dbo.TrollProfileFlySnapshots`. La première table contient les mouches ; la seconde conserve
leur date de récupération. Les scripts `schema/016-create-troll-profile-flies.sql` et
`schema/017-create-troll-profile-fly-snapshots.sql` renomment les anciennes tables/colonnes en
français si elles existent, sans supprimer les données, puis initialisent les profils existants.
Le nom français de `SP_Mouche.php` est conservé car il s'agit du nom officiel du script MountyHall ;
les libellés de l'interface restent également en français. L'effet affiché est déterminé à partir
du type de chaque mouche.
Les appels aux scripts
MountyHall sont comptabilisés par troll et par nom de script dans `dbo.TrollScriptCalls`.
Chaque appel est également horodaté dans `dbo.TrollScriptCallEvents` pour appliquer et
afficher les limites officielles glissantes sur 24 heures : 24 appels dynamiques, 10 statiques
et 4 appels à `SP_Appels` par troll. Les plafonds personnalisés sont conservés dans
`dbo.TrollScriptCallLimits` et ne peuvent pas dépasser ces valeurs. Les compteurs historiques
de `TrollScriptCalls` n'ayant pas d'horodatage, le suivi des fenêtres de 24 heures commence à
la création de `TrollScriptCallEvents`.
Une actualisation met à jour le profil et ses caractéristiques/talents, sans modifier les bonus/malus ni les mouches,
dans une transaction via `dbo.TrollProfiles_Refresh`. La date de dernière récupération est conservée dans
`dbo.TrollProfiles.RetrievedAt` et migrée par `schema/008-add-troll-profile-retrieved-at.sql`.
Le malus de blessure utilisé pour estimer la durée du tour n'est pas stocké comme une donnée
séparée : il est calculé à partir des PV maximums et actuels conservés dans les caractéristiques.
L’actualisation dédiée des bonus/malus appelle uniquement `SP_Bonusmalus.php` et remplace
leurs lignes via `dbo.TrollProfileBonusMaluses_Refresh`.
La vue `SP_Vue2.php` est récupérée uniquement sur demande explicite, puis stockée en JSON par
utilisateur dans `dbo.TrollViews` via `dbo.TrollViews_Save`. Sa lecture ne provoque aucun appel
MountyHall ; un compte sans vue enregistrée reçoit une valeur vide jusqu'à sa première actualisation.
Le script `schema/007-normalize-troll-profiles.sql` migre les profils JSON historiques vers
ces tables puis supprime la colonne JSON.
Les utilisateurs partagent leurs profils au sein de groupes : l'accès aux profils des
membres est limité par l'appartenance au groupe et les profils partagés incluent leur position. Les coordonnées MountyHall X, Y et N
sont conservées dans `dbo.TrollProfiles`. Les groupes ont un propriétaire, des administrateurs et des membres ;
les rôles sont contrôlés par les procédures SQL. Les membres peuvent quitter un groupe ;
le propriétaire doit transférer la propriété ou supprimer le groupe. Les codes d'invitation sont stockés sous
forme de condensat pour validation et chiffrés pour permettre aux administrateurs et propriétaires de retrouver
le lien tant qu'il est valide. Ils expirent après 24 heures. Chaque code reste
valide pour plusieurs adhésions jusqu'à expiration ou révocation ; une nouvelle
adhésion est ignorée si l'utilisateur appartient déjà au groupe. Seuls les
administrateurs et propriétaires peuvent créer, lister ou révoquer une invitation.
Les groupes d’accès définissent les droits de partage des profils. Les groupes de chasse partagés sont associés à
un seul groupe d’accès. Ils contiennent uniquement les membres de ce groupe qui partagent actuellement leur
profil ; tous les membres du groupe d’accès peuvent les voir, mais seuls ses propriétaires et administrateurs
peuvent les modifier ou les supprimer. Les groupes de chasse privés sont propres à leur créateur, sont invisibles
aux autres utilisateurs et contiennent les trolls dont le créateur voit déjà le profil, sans inclure son propre troll.
Les groupes de chasse sont des filtres enregistrés sur les profils partagés et ne créent pas de nouvelles relations d’accès.
Un favori unique par utilisateur peut désigner un groupe d’accès, un groupe de chasse partagé ou un groupe de chasse privé.
La diplomatie personnalisée est stockée par utilisateur dans `dbo.TrollDiplomacy` et remplace
atomiquement ses relations via `dbo.TrollDiplomacy_ReplaceForUser`. La diplomatie publique des
guildes est importée à la demande depuis MountyHall et n'est pas enregistrée dans la base.

Rends les scripts réexécutables quand c'est pertinent et nomme-les avec un préfixe
ordonné pour rendre les dépendances visibles. Vérifie les cibles et les effets avant
exécution ; ne lance pas de script destructif contre une base distante ou partagée sans
autorisation.

Pour la migration TacticalTool, `dbo.Users_ImportIfMissing` crée le compte sans exiger de
profil ou retourne le compte existant sans le modifier ; `dbo.TrollProfiles_Refresh` peut ensuite créer ce profil et
`dbo.Users_UpdatePassword` renseigne son nom après validation du code restreint.
Lors de la création par migration, les mouches ne sont pas récupérées et aucune
date de récupération fictive n'est créée.
L'inscription classique utilise `@ProfileFliesRetrieved = 0` dans `dbo.Users_Create`
et la réinitialisation d'un compte sans profil ne récupère pas non plus les mouches.
La procédure `dbo.TrollProfiles_Refresh` conserve les mouches et leur date de récupération ;
leur actualisation dédiée utilise `dbo.TrollProfileFlies_Refresh`.
Sur une base existante, appliquer aussi la procédure `002` mise à jour avant de
déployer l'API.
Sur une base existante, appliquer les procédures `018`, `033` et `035` avant la
migration : les scripts de création Aspire ne sont pas rejoués automatiquement.
Sur une base existante, appliquer aussi les procédures `037` à `047` : elles remplacent
les requêtes SQL inline des repositories de groupes et de groupes de chasse.
