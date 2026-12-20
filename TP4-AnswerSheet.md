# TP4 — Architecture en couches, LINQ et Identity

Ce compte rendu décrit la solution de ce dépôt. J’ai conservé les bases de données existantes pour le catalogue, les locations et les avis MongoDB, puis ajouté un contexte Identity dédié. Le projet compile, les trois migrations EF ont été appliquées et les routes publiques et protégées ont été vérifiées localement. Les captures d’écran restent à ajouter lors de la session finale avec les identifiants administrateur choisis.

## Ce que j’ai réalisé

- Les contrôleurs appellent maintenant des services, qui utilisent des repositories au lieu de dépendre directement des DbContexts.
- Le repository EF générique est utilisé par des repositories spécialisés selon le contexte. Les avis MongoDB ont leur propre repository.
- Les services Movie et Rental contiennent les requêtes LINQ demandées : recherche, pagination, comptages, statistiques de locations et historique réparti entre plusieurs contextes.
- ASP.NET Core Identity utilise une base SQL dédiée. L’inscription demande la ville et crée un client associé. Les rôles `Admin` et `Customer` sont créés.
- La consultation du catalogue est publique ; sa modification est réservée à l’administrateur. La location et l’historique nécessitent une connexion. Un client ne peut consulter que ses propres locations.
- La disponibilité des films est protégée par la colonne SQL Server `rowversion` déjà présente. Si l’enregistrement de la location échoue, le service tente une compensation conditionnelle.

## Réponses aux questions

### Q1 — Pourquoi la résolution d’un repository générique peut-elle échouer avec deux DbContexts ?

Le repository générique a besoin d’un DbContext pour être construit. L’application possède un contexte pour le catalogue et un autre pour les locations ; TP4 ajoute aussi un contexte Identity. Une inscription non spécialisée de `IGenericRepository<T>` n’indique pas à l’injection de dépendances quel contexte doit être utilisé pour chaque entité. Si le repository demande le type de base `DbContext`, ce type n’est pas enregistré par les appels habituels à `AddDbContext<ApplicationDbContext>()`. Enregistrer le type de base pourrait également rendre le choix ambigu ou le lier à une seule base.

J’ai conservé `IGenericRepository<T>` comme contrat commun, mais l’implémentation EF est `GenericRepository<T,TContext>`. Les repositories concrets associent chaque entité à son contexte : les films et les genres au contexte du catalogue, les clients et les locations au contexte des locations. DI associe ensuite les interfaces à ces repositories spécialisés. Le contexte est ainsi choisi explicitement, ce qui évite d’interroger la mauvaise base. Un second paramètre générique pour le contexte est également possible, mais il propage ce choix dans davantage d’appels.

### Q2 — Où faut-il appeler `SaveChangesAsync()` ?

Le repository expose `SaveChangesAsync()`, mais ses méthodes d’ajout, de modification et de suppression ne font que modifier l’ensemble suivi par EF. C’est le service qui décide du moment où enregistrer, puisqu’il connaît le cas d’utilisation et peut regrouper les changements d’un même contexte. Pour une transaction plus importante dans une seule base, une Unit of Work rendrait cette limite plus claire. Elle ne permet toutefois pas de rendre atomiques les écritures dans les bases du catalogue et des locations : le service enregistre donc séparément la disponibilité et la location, puis tente une compensation protégée si la seconde écriture échoue.

### Q3 — Pourquoi le repository MongoDB des avis n’hérite-t-il pas du repository EF générique ?

Le repository générique repose sur des concepts propres à EF, comme `DbContext`, `DbSet<T>`, le suivi des entités et `SaveChangesAsync()`. MongoDB utilise des collections et des opérations sur des documents. Leur imposer le même contrat masquerait ces différences et donnerait des méthodes trompeuses. Le repository des avis a donc une interface adaptée à MongoDB.

### Q4 — Pourquoi l’historique des locations ne peut-il pas être obtenu par une seule jointure LINQ ?

Les locations et les films se trouvent dans des DbContexts et des bases différents. EF Core traduit une requête à l’aide d’un seul fournisseur et d’une seule connexion ; il ne peut pas transformer une requête qui traverse ces contextes en une seule instruction SQL.

Le service utilise deux requêtes maîtrisées : il charge les locations du client depuis la base des locations, puis récupère tous les identifiants de films concernés en une seule requête dans la base du catalogue et associe les titres en mémoire. Cela évite le problème N+1, où une requête supplémentaire serait envoyée pour chaque location.

### Q5 — Que se passerait-il si `MovieService` était un singleton ?

`MovieService` dépend de repositories qui utilisent des DbContexts scoped. Un singleton capturerait ces dépendances scoped et les utiliserait au-delà de la durée de vie de la requête. Selon la validation des scopes, l’application pourrait échouer lors de la résolution du service ou réutiliser un contexte qui devait rester de courte durée. C’est une dépendance captive. Les services et repositories sont donc enregistrés en scoped, comme les DbContexts.

### Q6 — Pourquoi utiliser un troisième contexte pour Identity ?

Le contexte du catalogue gère les films et les genres ; celui des locations gère les clients, les abonnements et les locations. Les tables Identity ont une autre responsabilité : authentification, hachage des mots de passe, claims et rôles. Je les ai placées dans `AppIdentityDbContext` et dans une base distincte afin que leurs migrations et leurs évolutions restent séparées des deux schémas métier.

`ApplicationUser.CustomerId` est un entier nullable, pas une clé étrangère. Le client et l’utilisateur Identity se trouvent dans des bases différentes ; SQL Server ne peut donc pas appliquer une clé étrangère normale entre eux. C’est l’application qui associe et vérifie ces identifiants.

### Q7 — Pourquoi l’authentification doit-elle s’exécuter avant l’autorisation ?

`UseAuthentication()` lit le cookie de connexion et renseigne `HttpContext.User`. Ensuite, `UseAuthorization()` évalue les règles d’accès à partir de cet utilisateur. Si l’autorisation passe en premier, une requête protégée est considérée comme anonyme avant la lecture du cookie ; le middleware peut alors la refuser ou la rediriger sans laisser l’authentification s’exécuter.

Dans `Program.cs`, l’authentification est donc placée avant l’autorisation.

### Q8 — Que se passe-t-il si la deuxième création échoue pendant l’inscription ?

L’utilisateur Identity et le client sont enregistrés dans deux bases distinctes, sans transaction commune. Une panne entre les deux écritures peut laisser un enregistrement orphelin.

Je crée d’abord le client, puis l’utilisateur Identity avec le `CustomerId` correspondant. Si la création du compte ou l’attribution de son rôle échoue, l’inscription supprime le client ; si l’attribution du rôle échoue après la création de l’utilisateur, elle tente également de supprimer cet utilisateur. Si la compensation échoue elle aussi, l’application consigne une erreur critique au lieu de masquer le problème. Dans un système distribué plus important, une saga ou un outbox avec reprise serait plus robuste.

### Q9 — Que voit l’utilisateur lorsqu’il n’a pas les droits nécessaires ?

Pour les pages MVC de cette application, l’authentification par cookie transforme le challenge d’un utilisateur anonyme en redirection vers la page de connexion (HTTP 302). Un utilisateur déjà connecté mais sans le rôle requis reçoit un résultat de refus ; le gestionnaire de cookies le redirige normalement vers la page d’accès refusé (également HTTP 302). Les résultats sous-jacents sont un challenge/401 pour l’accès anonyme et un forbid/403 pour un utilisateur connecté sans le rôle. Une API configurée sans redirection exposerait directement ces codes HTTP.

### Q10 — Comment se produit la course à la location et comment est-elle évitée ?

Sans jeton de concurrence, deux requêtes peuvent lire `IsAvailable == true` avant qu’aucune ne modifie le film. Elles peuvent toutes deux le considérer disponible et ajouter chacune une location. Le film finit marqué indisponible, mais deux clients ont obtenu une location.

`Movie.RowVersion` est un jeton de concurrence SQL Server. Les deux requêtes peuvent lire la même version, mais seule la première mise à jour la trouvera encore. SQL Server change la version après cette mise à jour ; la seconde ne trouve alors aucune ligne correspondante et EF Core lève `DbUpdateConcurrencyException`. Le service renvoie un message indiquant qu’un autre client vient de louer le film, sans ajouter une deuxième location. Si l’écriture dans la base des locations échoue après la mise à jour du catalogue, la compensation ne rétablit la disponibilité que si la ligne porte toujours la version créée par cette requête ; elle n’écrase donc pas une modification plus récente.

### Q11 — Comment l’accès aux détails d’une location est-il contrôlé ?

Si une action recherche une location uniquement par son identifiant, un client peut changer cet identifiant dans l’URL et consulter la location d’un autre client. Il s’agit d’une référence directe non sécurisée à un objet (IDOR), également décrite comme un défaut d’autorisation au niveau de l’objet.

La requête du service vérifie maintenant à la fois l’identifiant de la location et l’identifiant du client authentifié. Une location appartenant à quelqu’un d’autre n’est pas renvoyée ; le contrôleur répond `404 Not Found`, sans révéler si la location d’un autre utilisateur existe.

## Requêtes LINQ et SQL généré

`MovieService` contient la projection vers `MovieListItemVm`, le comptage des films par genre y compris les genres vides, la recherche avec filtres optionnels insensibles à la casse, les vérifications `Any`/`All` pour la suppression d’un genre, le regroupement des locations, la recherche inter-contextes des films jamais loués et le calcul du nombre moyen de locations par client. `RentalService` renvoie les locations les plus récentes et associe l’historique aux titres avec deux requêtes.

La page des films disponibles par genre écrit dans les logs le SQL obtenu avec `ToQueryString()`. Voici le SQL généré lors de l’exécution locale sur SQL Server pour le genre 4, la page 1 et une taille de page de 5 :

```sql
DECLARE @genreId int = 4;
DECLARE @p int = 0;
DECLARE @p2 int = 5;

SELECT [m].[Id], [m].[Name], [g].[Name] AS [GenreName], [m].[IsAvailable]
FROM [Movies] AS [m]
INNER JOIN [Genres] AS [g] ON [m].[GenreId] = [g].[Id]
WHERE [m].[GenreId] = @genreId AND [m].[IsAvailable] = CAST(1 AS bit)
ORDER BY [m].[Name], [g].[Name]
OFFSET @p ROWS FETCH NEXT @p2 ROWS ONLY
```

`OFFSET` et `FETCH NEXT` correspondent à la pagination effectuée par `Skip` et `Take`.

L’erreur serait de matérialiser la requête avant la pagination :

```csharp
var allMatchingMovies = await query.ToListAsync();
var page = allMatchingMovies.Skip(skip).Take(pageSize).ToList();
```

`ToListAsync()` exécute immédiatement le SQL. Les appels suivants à `Skip` et `Take` sont alors des opérations LINQ-to-Objects : ils n’apparaissent pas dans le SQL et toutes les lignes correspondantes sont transférées dans l’application. En gardant `Skip` et `Take` sur `IQueryable`, EF génère les clauses `OFFSET` et `FETCH NEXT` affichées ci-dessus.

## Configuration locale

Le projet utilise les images Docker SQL Server Edge et MongoDB déjà disponibles localement. Pour démarrer les conteneurs :

```bash
docker compose up -d sqlserver mongo
```

Appliquer séparément les migrations des trois bases :

```bash
./run.sh dotnet ef database update --context ApplicationDbContext
./run.sh dotnet ef database update --context RentalDbContext
./run.sh dotnet ef database update --context AppIdentityDbContext
```

Le mot de passe administrateur n’est volontairement ni dans le code source ni dans `appsettings.json`. Il faut définir le compte initial dans User Secrets et remplacer les exemples par ses propres valeurs :

```bash
dotnet user-secrets set "SeedAdmin:Email" "admin@example.com" --project tp_git.csproj
dotnet user-secrets set "SeedAdmin:Password" "Choose-a-strong-password1" --project tp_git.csproj
```

Redémarrer ensuite l’application. Elle crée les rôles `Admin` et `Customer`, puis ajoute l’administrateur configuré au rôle `Admin`. Si les identifiants ne sont pas définis, elle affiche un avertissement et démarre sans créer de compte administrateur.

## Captures d’écran

Les captures de l’application ont été prises pendant l’exécution locale. Les deux images SQL sont des rendus de preuve : elles présentent les résultats réels, respectivement, de la requête `INFORMATION_SCHEMA` exécutée sur SQL Server et du journal `ToQueryString()` de l’application.

### Catalogue et inscription

![Catalogue consulté sans connexion : aucun lien Mes locations](./screenshots/01-catalogue-anonyme.png)

![Accès anonyme à Mes locations redirigé vers la connexion](./screenshots/02-anonyme-redirige-login.png)

![Formulaire d’inscription rempli, avec la ville](./screenshots/03-inscription-avec-ville.png)

![Détails d’un film disponible pour un client connecté](./screenshots/04-film-disponible-client.png)

### Locations et contrôle de propriété

![Location réussie](./screenshots/05-location-reussie.png)

![Nouvelle tentative refusée, car le film est déjà loué](./screenshots/06-location-deja-louee-refusee.png)

![Un deuxième client effectue une location](./screenshots/07-location-second-client.png)

![Un client ne peut pas consulter la location d’un autre : réponse 404](./screenshots/08-location-autre-client-refusee.png)

### Autorisations et administration

![Accès client refusé à la création d’un genre](./screenshots/09-client-refuse-genre-create.png)

![Liste des utilisateurs avec leurs e-mails et leurs villes](./screenshots/10-admin-liste-utilisateurs.png)

![Liste des clients créés](./screenshots/11-admin-liste-clients.png)

![Formulaire administrateur de création d’un genre](./screenshots/12-admin-formulaire-genre.png)

![Genre créé avec succès par l’administrateur](./screenshots/13-admin-genre-cree.png)

### LINQ et base Identity

![Films disponibles filtrés par genre avec pagination](./screenshots/14-films-disponibles-par-genre.png)

![SQL généré par EF Core avec OFFSET et FETCH NEXT](./screenshots/15-sql-genere-toquerystring.png)

![Tables AspNet et colonnes City et CustomerId dans la base CinemaIdentity](./screenshots/16-schema-identity-sqlserver.png)

## Ce qui n’a pas marché au début

Au départ, Identity n’avait pas de schéma en base. Il a donc fallu ajouter un troisième contexte et créer une migration dédiée avant de pouvoir utiliser ses stores. J’ai généré et appliqué `IdentityInitial` séparément des migrations du catalogue et des locations.

Lors du premier contrôle dans le navigateur, la page d’inscription Identity chargeait ses scripts de validation avant jQuery. J’ai retiré de cette page la partial de validation en double ; la validation côté serveur reste active et les formulaires MVC continuent d’utiliser la partial partagée.
