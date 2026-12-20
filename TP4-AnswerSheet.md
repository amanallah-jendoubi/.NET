# TP4 — Layered Architecture, LINQ and Identity

This report follows the implementation in this repository. I kept the existing catalog, rental and MongoDB review stores, and added a separate Identity context. The app builds, the three EF migrations apply, and the public/protected routes were smoke-tested locally. Screenshots are intentionally left for the final run with the chosen administrator credentials.

## What I implemented

- Controllers now call services; services use repositories rather than depending on DbContexts.
- A generic EF repository is shared through context-specific repositories. MongoDB reviews use their own repository.
- Movie and rental services contain the requested LINQ operations, including search, pagination, counts, rental statistics and cross-context history.
- ASP.NET Core Identity uses a dedicated SQL database. Registration collects a city and creates a linked customer. Roles are `Admin` and `Customer`.
- Catalog reads are public; catalog changes require `Admin`; rentals and rental history require a signed-in user. A customer can only see their own rental details.
- Movie availability is protected with the existing SQL Server `rowversion` column. A failed rental write attempts a guarded compensation.

## Answers

### Q1 — Why can generic repository resolution fail with two DbContexts?

The generic repository needs a DbContext to construct itself. This app has a catalog context and a rental context (and TP4 adds an Identity context). Registering an unqualified `IGenericRepository<T>` does not tell dependency injection which context should back a particular entity. If the repository constructor asks for the base `DbContext`, that type is not registered by the normal `AddDbContext<ApplicationDbContext>()` calls; registering the base type would also make the choice ambiguous or couple it to one database.

I kept `IGenericRepository<T>` as the shared contract, but made the EF implementation `GenericRepository<T,TContext>`. Concrete repositories bind each entity to its owning context—for example, movies and genres to the catalog context, and customers and rentals to the rental context. DI maps the interfaces to those concrete repositories. This makes the context choice explicit and avoids accidentally querying the wrong database. A second generic context parameter can also work, but it leaks context selection into more call sites.

### Q2 — Where should `SaveChangesAsync()` live?

The repository exposes `SaveChangesAsync()` but its add/update/remove methods only change the tracked set. The service decides when to save, because it owns the use case and can group changes to one context together. For a larger single-database transaction, a Unit of Work would make that boundary clearer. It cannot create an atomic transaction across the catalog and rental databases, so the rental service saves the availability change, saves the rental separately, and uses a guarded compensation if the second write fails.

### Q3 — Why does the MongoDB review repository not inherit the generic EF repository?

The generic repository is based on EF concepts such as `DbContext`, `DbSet<T>`, tracked entities and `SaveChangesAsync()`. MongoDB uses collections and document operations instead. Pretending those operations have the same generic contract would hide important differences and lead to misleading methods. The review repository therefore has a small Mongo-specific interface.

### Q4 — Why can’t rental history be one LINQ join?

The rentals and movies live in different DbContexts and databases. EF Core translates a query using one provider and connection; it cannot turn a query spanning these contexts into one SQL statement.

The service uses two bounded queries: load the customer’s rentals from the rental database, then fetch all distinct movie IDs in one catalog query and map titles in memory. That avoids the N+1 pattern, where the service would issue one extra movie query for every rental.

### Q5 — What if `MovieService` is a singleton?

`MovieService` depends on repositories that use scoped DbContexts. A singleton would capture those scoped dependencies and keep using them beyond their request scope. Depending on scope validation, the app may fail when resolving the service, or it may reuse a context that was meant to be short-lived. This is a captive dependency. The services and repositories are registered as scoped, matching the DbContext lifetime.

### Q6 — Why use a third Identity context?

The catalog context owns movies and genres; the rental context owns customers, memberships and rentals. Identity tables serve a different responsibility: authentication, password hashes, claims and roles. I put them in `AppIdentityDbContext` and a separate database so Identity migrations and changes do not mix with either business schema.

`ApplicationUser.CustomerId` is a nullable integer, not a foreign key. The customer row and Identity user row are in separate databases, so SQL Server cannot enforce a normal cross-database foreign key between them. The application links and checks the IDs.

### Q7 — Why must authentication run before authorization?

`UseAuthentication()` reads the sign-in cookie and populates `HttpContext.User`. `UseAuthorization()` then evaluates endpoint policies against that principal. If authorization runs first, a protected request is treated as anonymous before the cookie is read; the authorization middleware can challenge/redirect and stop the request before authentication gets a chance to run.

The pipeline in `Program.cs` therefore calls authentication before authorization.

### Q8 — What if creating the second record fails during registration?

Identity and the customer are saved in separate databases, so there is no shared transaction. A failure between the writes can leave an orphaned record.

I create the customer first and then the Identity user with that `CustomerId`. If Identity account creation or role assignment fails, registration removes the customer; if role assignment fails after the user was created, it also removes the user. If compensation itself fails, the application logs it as a critical error rather than hiding the orphan. For a larger distributed system, an outbox/saga with retryable cleanup would be more durable.

### Q9 — What does a user see when authorization fails?

For these browser MVC pages, cookie authentication turns an unauthenticated challenge into a redirect to the Identity login page (HTTP 302). A signed-in user without the required role receives a forbid result; the cookie handler redirects to the access-denied page (also normally HTTP 302). The underlying authorization results are a challenge/401 for anonymous access and a forbid/403 for an authenticated user without the role; an API configured not to redirect would expose those status codes directly.

### Q10 — How does the rental race happen, and how is it stopped?

Without a concurrency token, two requests can both read `IsAvailable == true`, both decide that the film is free, and both insert a rental. The final availability value is false, but two customers have rental rows.

`Movie.RowVersion` is a SQL Server rowversion concurrency token. Both requests may read the same version, but only the first update can match it. SQL Server changes the version after that update; the second update matches zero rows and EF Core raises `DbUpdateConcurrencyException`. The service returns a “just rented by another customer” result instead of inserting a second rental. If writing the rental database fails after the catalog update, compensation only restores availability when the row still has the version produced by this request, so it does not overwrite a later change.

### Q11 — How is rental-detail access controlled?

If a details action looks up a rental using only its ID, a customer can change the ID in the URL and read another customer’s record. That is an insecure direct object reference (IDOR), also described as broken object-level authorization.

The service query now includes both the rental ID and the authenticated customer’s ID. A record owned by someone else is not returned, and the controller responds with `404 Not Found`, avoiding disclosure of whether another user’s rental exists.

## LINQ deliverables and generated SQL

`MovieService` contains the projection to `MovieListItemVm`, genre counts including empty genres, optional case-insensitive search filters, `Any`/`All` genre-deletion checks, grouped rental counts, cross-context never-rented lookup, and the average rentals-per-customer calculation. `RentalService` returns the latest rentals and combines rental history with movie titles using two queries.

The available-films-by-genre page logs the SQL from `ToQueryString()`. This is the generated SQL from the local SQL Server run with genre 4, page 1 and page size 5:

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

`OFFSET` and `FETCH NEXT` are the database pagination produced by `Skip` and `Take`.

The mistake would be to materialize the query before paging:

```csharp
var allMatchingMovies = await query.ToListAsync();
var page = allMatchingMovies.Skip(skip).Take(pageSize).ToList();
```

`ToListAsync()` executes the SQL immediately. The later `Skip` and `Take` are LINQ-to-Objects operations, so they do not appear in the SQL and every matching row is transferred to the app. Keeping `Skip`/`Take` on the `IQueryable` produces the `OFFSET`/`FETCH NEXT` shown above.

## Local setup

The project already uses the local SQL Server Edge and MongoDB Docker images. Start them with:

```bash
docker compose up -d sqlserver mongo
```

Apply migrations separately to each database:

```bash
./run.sh dotnet ef database update --context ApplicationDbContext
./run.sh dotnet ef database update --context RentalDbContext
./run.sh dotnet ef database update --context AppIdentityDbContext
```

The admin password is deliberately not stored in source or `appsettings.json`. Set the bootstrap account in User Secrets, replacing the example values with your own:

```bash
dotnet user-secrets set "SeedAdmin:Email" "admin@example.com" --project tp_git.csproj
dotnet user-secrets set "SeedAdmin:Password" "Choose-a-strong-password1" --project tp_git.csproj
```

Restart the app after setting the secrets. It creates the `Admin` and `Customer` roles and adds the configured administrator to `Admin`. If no admin secrets are configured, it logs a warning and continues without creating an admin account.

## Screenshots to add after the final run

I have not attached screenshots; these need to be captured with the account and browser session used for the submission:

- [ ] Anonymous catalogue view, with no “Mes locations” link.
- [ ] Anonymous visit to `/Rental/MesLocations` redirected to Login.
- [ ] Registration form showing City, followed by the created user/customer.
- [ ] Customer rental succeeds once; trying the same unavailable movie is refused.
- [ ] Customer rental history and a blocked attempt to view another customer’s rental URL.
- [ ] Customer denied access to Genre/Create; admin successfully creates a genre.
- [ ] Admin user list showing email and city.
- [ ] SQL Server view of the `AspNet*` tables and `AspNetUsers.City`.
- [ ] Application log or page showing the generated paginated SQL above.

For the submission, place image files in a `screenshots/` folder and add them here with Markdown image links.

## What did not work at first

The initial Identity setup had no Identity schema, so its stores could not work until a third context and migration were added. I generated and applied `IdentityInitial` separately from the catalog and rental migrations.

The first browser check also showed the Identity registration page loading validation scripts before jQuery. I removed the duplicate Identity validation partial from that page; server-side validation remains in place, and the normal MVC forms still use the shared validation partial.
