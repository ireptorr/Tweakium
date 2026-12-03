# Signer Tweakium.exe gratuitement (SignPath Foundation)

Sans signature, Windows SmartScreen affiche « Windows a protégé votre ordinateur » au premier lancement, et certains antivirus se méfient d'un exe inconnu. **SignPath Foundation** signe gratuitement les logiciels libres avec son propre certificat : l'exe affiche alors un éditeur vérifié.

## Ce qui est déjà prêt dans le dépôt

- `.github/workflows/construire.yml` : GitHub construit `Tweakium.exe` sur une machine Windows à chaque modification de `main` et à chaque pull request (ça vérifie aussi que tout compile). L'exe est gardé dans l'onglet **Actions** › l'exécution › **Artifacts**.
- Le job **signer** est déjà écrit. Il reste éteint tant que la variable `SIGNPATH_ORGANIZATION_ID` n'existe pas.
- L'exe porte déjà un nom de produit et une version (`AssemblyProduct`, `AssemblyVersion` dans `app/Programme.cs`), exigés par SignPath.
- Licence MIT (acceptée par SignPath), dépôt public.

## Ce qu'Abel doit faire (une seule fois)

1. **Activer la double authentification** sur le compte GitHub (Paramètres › Password and authentication). SignPath l'exige pour toute l'équipe.
2. **Faire la demande** sur [signpath.org/apply](https://signpath.org/apply) : nom du projet Tweakium, dépôt `github.com/ireptorr/tweakium`, licence MIT, page de téléchargement = les Releases GitHub.
3. Quand le projet est accepté, SignPath donne un identifiant d'organisation et un jeton. Dans GitHub › Settings › **Secrets and variables › Actions** :
   - secret `SIGNPATH_API_TOKEN` = le jeton,
   - variable `SIGNPATH_ORGANIZATION_ID` = l'identifiant.
   Si SignPath choisit d'autres noms que `tweakium` (projet) et `release-signing` (règle de signature), les changer dans `construire.yml`.
4. Ajouter la section ci-dessous au README (obligatoire pour SignPath), puis publier les versions avec l'exe du job **signer** (`Tweakium-signe`).

Chaque signature doit être **approuvée à la main** par Abel sur le site de SignPath : rien n'est signé sans lui.

## Section à ajouter au README une fois accepté

```markdown
## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

- Auteur, relecteur et approbateur : [ireptorr](https://github.com/ireptorr)
- Chaque version est construite par GitHub Actions à partir de ce dépôt, puis signée après approbation manuelle.
- Confidentialité : Tweakium n'envoie aucune donnée. Il ne se connecte qu'aux sites officiels dont il a besoin (Microsoft, GitHub, éditeurs des pilotes et des logiciels) quand tu le lui demandes.
```

Sources : [conditions de SignPath Foundation](https://signpath.org/terms), [intégration GitHub de SignPath](https://docs.signpath.io/trusted-build-systems/github).
