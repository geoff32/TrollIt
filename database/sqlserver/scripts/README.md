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

Rends les scripts réexécutables quand c'est pertinent et nomme-les avec un préfixe
ordonné pour rendre les dépendances visibles. Vérifie les cibles et les effets avant
exécution ; ne lance pas de script destructif contre une base distante ou partagée sans
autorisation.
