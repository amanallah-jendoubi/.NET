using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using tp_git.Data;
using tp_git.Models;
using tp_git.Repositories;
using tp_git.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var catalogConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var rentalConnectionString = builder.Configuration.GetConnectionString("RentalConnection");
var identityConnectionString = builder.Configuration.GetConnectionString("IdentityConnection");
var mongoConnectionString = builder.Configuration.GetConnectionString("Mongo");
var mongoDatabase = builder.Configuration["Mongo:Database"];

if (string.IsNullOrWhiteSpace(catalogConnectionString))
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection manquante. Lancez l'application via ./run.sh");
if (string.IsNullOrWhiteSpace(rentalConnectionString))
    throw new InvalidOperationException(
        "ConnectionStrings:RentalConnection manquante. Lancez l'application via ./run.sh");
if (string.IsNullOrWhiteSpace(identityConnectionString))
    throw new InvalidOperationException(
        "ConnectionStrings:IdentityConnection manquante. Lancez l'application via ./run.sh");
if (string.IsNullOrWhiteSpace(mongoConnectionString) || string.IsNullOrWhiteSpace(mongoDatabase))
    throw new InvalidOperationException(
        "La configuration MongoDB est manquante. Lancez l'application via ./run.sh");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(catalogConnectionString));
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlServer(rentalConnectionString));
builder.Services.AddDbContext<AppIdentityDbContext>(options =>
    options.UseSqlServer(identityConnectionString));

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppIdentityDbContext>();
builder.Services.Configure<IdentityOptions>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
});
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped<IGenreRepository, GenreRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IMembershipTypeRepository, MembershipTypeRepository>();
builder.Services.AddScoped<IRentalRepository, RentalRepository>();
builder.Services.AddScoped<IReviewRepository>(services =>
    new MongoReviewRepository(
        services.GetRequiredService<IMongoClient>().GetDatabase(mongoDatabase)));
builder.Services.AddScoped<IGenericRepository<Movie>>(services =>
    services.GetRequiredService<IMovieRepository>());
builder.Services.AddScoped<IGenericRepository<Genre>>(services =>
    services.GetRequiredService<IGenreRepository>());
builder.Services.AddScoped<IGenericRepository<Customer>>(services =>
    services.GetRequiredService<ICustomerRepository>());
builder.Services.AddScoped<IGenericRepository<Rental>>(services =>
    services.GetRequiredService<IRentalRepository>());

builder.Services.AddScoped<IMovieService, MovieService>();
builder.Services.AddScoped<IGenreService, GenreService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IRentalService, RentalService>();
builder.Services.AddScoped<IReviewService, MongoReviewService>();
builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConnectionString));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
app.MapRazorPages();

await IdentitySeed.SeedAsync(app.Services, app.Configuration);

app.Run();
