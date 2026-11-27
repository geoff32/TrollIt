---
name: sqlserver-dotnet
description: >-
  Guide les changements d'accès aux données SQL Server dans les applications .NET,
  avec Dapper et des procédures stockées comme approche par défaut.
  À UTILISER POUR : ajouter ou modifier l'accès SQL Server depuis C#, concevoir des
  procédures stockées, créer ou faire évoluer le schéma, préparer des scripts SQL
  (tables, index, données de référence ou de développement) et configurer les connexions.
  NE PAS UTILISER POUR : les bases non SQL Server, les changements d'API sans impact
  sur la persistance, ou les opérations d'administration sur une base distante.
license: MIT
---

# SQL Server avec .NET

Implémente un accès aux données explicite et testable, en privilégiant Dapper et les
procédures stockées. Les scripts SQL versionnés sont la source de vérité pour le schéma
et les objets SQL ; ne cache pas leur création dans l'initialisation de l'application.

## Conventions du projet

- Inspecte d'abord le projet .NET, ses dépendances, son injection de dépendances, sa
  configuration, ses repositories et ses tests. Réutilise les conventions déjà en place.
- Range les scripts SQL Server sous `database/sqlserver/scripts/`. Organise-les si besoin
  en `schema/`, `procedures/` et `seed/` ; utilise des noms ordonnés et explicites pour
  rendre l'ordre d'exécution évident.
- Place les créations et évolutions de tables, contraintes et index dans `schema/`,
  les définitions de procédures dans `procedures/` et les données de référence ou de
  développement dans `seed/`. Ne mélange pas les données de démonstration avec les
  scripts de schéma.
- Maintiens `database/sqlserver/scripts/README.md` à jour si l'ordre, les prérequis ou
  la méthode d'exécution des scripts changent. Si le dépôt a déjà un outil de migration,
  utilise-le plutôt que d'introduire un système concurrent.
- Ne déplace pas ou ne remplace pas un mécanisme existant de création/migration sans
  comprendre son usage et sans que le changement demandé le justifie.

## Accès aux données avec Dapper

- Utilise Dapper avec `Microsoft.Data.SqlClient` et des commandes paramétrées. Préfère
  `CommandType.StoredProcedure` pour les opérations applicatives ; évite d'embarquer du
  SQL métier dans les repositories.
- Centralise la création des connexions/configuration selon le style du projet. Lis la
  chaîne via `IConfiguration.GetConnectionString(...)` ou le mécanisme de configuration
  existant ; ne code jamais de secret dans le dépôt et ne journalise pas les chaînes.
- Crée et dispose une connexion par opération (ou selon le pattern existant). N'ouvre
  pas de connexion globale et ne conserve pas les connexions entre requêtes.
- Utilise `CommandDefinition` pour transmettre les paramètres, `CancellationToken` et,
  si nécessaire, la transaction. Choisis l'API Dapper adaptée au résultat :
  `QuerySingleOrDefaultAsync<T>`, `QueryAsync<T>`, `ExecuteAsync` ou
  `QueryMultipleAsync`.
- Garde des paramètres et types SQL explicites lorsque l'inférence peut être ambiguë.
  Ne construis jamais une commande par concaténation de valeurs utilisateur. Les noms
  d'identifiants SQL ne sont pas paramétrables : ils doivent être fixes ou validés par
  une liste d'autorisation.
- Passe les transactions explicitement aux commandes qui en font partie. N'ajoute pas
  une transaction applicative autour d'une procédure qui gère déjà sa transaction sans
  avoir vérifié le contrat de cette procédure.
- Respecte les contrats de résultat SQL et .NET : colonnes sélectionnées et noms de
  propriétés, cardinalité, nullabilité, valeurs de retour et paramètres `OUTPUT`.
  Évite `SELECT *`.
- Propague les erreurs et annulations selon les conventions de l'application. Ne
  transforme pas une erreur SQL en résultat vide ou en succès apparent.

Exemple de forme attendue, à adapter aux types et conventions du projet :

```csharp
await using var connection = CreateConnection();

return await connection.QuerySingleOrDefaultAsync<UserRecord>(
    new CommandDefinition(
        "dbo.Users_GetByNormalizedEmail",
        new { NormalizedEmail = normalizedEmail },
        commandType: CommandType.StoredProcedure,
        cancellationToken: cancellationToken));
```

## Procédures stockées et scripts

- Crée une procédure pour chaque opération applicative ajoutée ou modifiée, sauf
  justification liée au projet ou contrainte explicitement demandée.
- Utilise des schémas explicites (`dbo` si c'est la convention du projet), des noms
  décrivant l'action et l'entité, et des paramètres typés, bornés et cohérents avec les
  colonnes.
- Pour les procédures, garde une forme prévisible (`CREATE OR ALTER PROCEDURE`,
  `SET NOCOUNT ON`) compatible avec la version SQL Server ciblée. Utilise des
  transactions et `SET XACT_ABORT ON` pour les opérations multi-étapes qui doivent être
  atomiques ; n'ajoute pas de transaction inutile à une lecture simple.
- Définis explicitement les colonnes, clés, contraintes, index utiles et règles de
  suppression. Assure-toi que les index correspondent aux filtres et contraintes
  d'unicité attendus.
- Rends les scripts réexécutables quand c'est pertinent et sans effet destructeur
  inattendu. Signale clairement toute opération destructive ; n'inclus pas de données
  réelles, secrets ou identifiants personnels dans les jeux de données.
- Ne lance pas un script contre une base distante ou partagée sans autorisation
  explicite. Pour valider, utilise les tests ou une base locale éphémère/configurée pour
  le projet.

## Workflow

1. Identifie les opérations concernées, les modèles/DTOs, la configuration, les tests et
   le mode actuel de création ou migration de la base.
2. Mets à jour ensemble la procédure stockée et son appel Dapper ; conserve le contrat
   de paramètres et de résultats aligné.
3. Ajoute les changements SQL à `database/sqlserver/scripts/` dans la bonne catégorie,
   avec un ordre d'exécution clair et une mise à jour du README si nécessaire.
4. Ajoute ou adapte les tests : tests unitaires pour le comportement du repository selon
   les conventions du projet, et tests d'intégration SQL Server si l'environnement le
   permet.
5. Exécute les validations .NET et SQL pertinentes disponibles dans le dépôt. Si SQL
   Server n'est pas disponible, indique clairement que l'exécution des scripts et les
   tests d'intégration n'ont pas pu être vérifiés.

## À éviter

- Introduire Entity Framework ou un autre ORM pour une tâche qui demande Dapper.
- Répliquer les règles métier entre le C# et la procédure stockée.
- Ajouter des commandes SQL ad hoc dans le repository quand une procédure est la
  convention du projet.
- Générer ou exécuter des scripts destructifs pour « réinitialiser » une base sans
  confirmation explicite.
- Ajouter des données de production, secrets ou chaînes de connexion dans les scripts,
  les exemples ou les journaux.
