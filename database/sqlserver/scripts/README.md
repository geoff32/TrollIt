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
L'équipement est récupéré séparément via `SP_Equipement.php` et stocké sous forme relationnelle
dans `dbo.TrollProfileEquipment`, avec sa date de récupération dans
`dbo.TrollProfileEquipmentSnapshots`. Le schéma initial est défini directement dans
`schema/015-create-troll-profile-equipment.sql` ; aucun script de migration ou de conversion
des anciennes données d'équipement n'est conservé. Ce script initialise une base neuve et ne
modifie pas une table d'équipement déjà présente ; une base locale créée avec un ancien schéma
doit être recréée pour utiliser le schéma actuel.
Les appels aux scripts
MountyHall sont comptabilisés par troll et par nom de script dans `dbo.TrollScriptCalls`.
Chaque appel est également horodaté dans `dbo.TrollScriptCallEvents` pour appliquer et
afficher les limites officielles glissantes sur 24 heures : 24 appels dynamiques, 10 statiques
et 4 appels à `SP_Appels` par troll. Les plafonds personnalisés sont conservés dans
`dbo.TrollScriptCallLimits` et ne peuvent pas dépasser ces valeurs. Les compteurs historiques
de `TrollScriptCalls` n'ayant pas d'horodatage, le suivi des fenêtres de 24 heures commence à
la création de `TrollScriptCallEvents`.
Une actualisation met à jour le profil et ses caractéristiques/talents, sans modifier les bonus/malus,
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
le lien tant qu'il est valide. Ils expirent après 24 heures ; les invitations existantes sont révoquées lors de
la première mise à jour du schéma, car leur code ne peut pas être récupéré. Le script
`schema/006-upgrade-troll-groups.sql` migre les groupes existants vers ce modèle.
Les groupes d’accès définissent les droits de partage des profils. Les groupes de chasse partagés sont associés à
un seul groupe d’accès et ne contiennent que ses membres ; seuls ses propriétaires et administrateurs les gèrent.
Les groupes de chasse privés sont propres à leur créateur et contiennent les trolls dont il voit déjà le profil.
Un favori unique par utilisateur peut désigner un groupe d’accès, un groupe de chasse partagé ou un groupe de chasse privé.
La diplomatie personnalisée est stockée par utilisateur dans `dbo.TrollDiplomacy` et remplace
atomiquement ses relations via `dbo.TrollDiplomacy_ReplaceForUser`. La diplomatie publique des
guildes est importée à la demande depuis MountyHall et n'est pas enregistrée dans la base.

Rends les scripts réexécutables quand c'est pertinent et nomme-les avec un préfixe
ordonné pour rendre les dépendances visibles. Vérifie les cibles et les effets avant
exécution ; ne lance pas de script destructif contre une base distante ou partagée sans
autorisation.
