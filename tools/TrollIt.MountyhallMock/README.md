# TrollIt.MountyhallMock

Mock local des scripts publics Mountyhall (`SP_*.php`) et des flux FTP (`Public_*.json`).
Les données sont fictives mais cohérentes entre les endpoints (mêmes ids, noms, niveaux, positions et guildes).

## Lancer le mock

```bash
dotnet run --project tools/TrollIt.MountyhallMock --urls http://localhost:5199
```

Mot de passe commun : `mock`. Trolls simulés : `1001` à `1005`.

## Endpoints

| Endpoint | Contenu |
| --- | --- |
| `SP_Profil4.php?Numero=&Motdepasse=` | Profil JSON |
| `SP_Bonusmalus.php?Numero=&Motdepasse=` | Bonus/malus |
| `SP_Equipement.php?Numero=&Motdepasse=&withSolidite=1` | Équipement |
| `SP_Mouche.php?Numero=&Motdepasse=` | Mouches |
| `SP_Vue2.php?Numero=&Motdepasse=&Tresors=1&Lieux=1&Champignons=1` | Vue sectionnée |
| `Public_Trolls3.json`, `Public_Guildes.json`, `Public_Diplomatie.json` | Flux publics |

Un mot de passe incorrect ou un troll inconnu renvoie un corps commençant par `Erreur`.

## Brancher l'API sur le mock

Avec l'AppHost Aspire, le mock est démarré automatiquement (`trollit-mountyhall-mock`) et l'API est configurée pour l'utiliser via `Mountyhall__PublicScriptBaseUrl` et `Mountyhall__PublicFtpBaseUrl`.

Hors Aspire, dans `src/TrollIt.WebApi/appsettings.Development.json` (ou via variables d'environnement) :

```json
{
  "Mountyhall": {
    "PublicScriptBaseUrl": "http://localhost:5199/",
    "PublicFtpBaseUrl": "http://localhost:5199/"
  }
}
```

`PublicFtpBaseUrl` vaut `https://ftp.mountyhall.com/` par défaut si absent.
