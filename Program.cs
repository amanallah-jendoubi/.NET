using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using tp_git.Models;
using tp_git.Services;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var rentalConnectionString = builder.Configuration.GetConnectionString("RentalConnection");
var mongoConnectionString = builder.Configuration.GetConnectionString("Mongo");
var mongoDatabase = builder.Configuration["Mongo:Database"];

if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection manquante. Lancez l'application via ./run.sh");
if (string.IsNullOrWhiteSpace(rentalConnectionString))
    throw new InvalidOperationException(
        "ConnectionStrings:RentalConnection manquante. Lancez l'application via ./run.sh");
if (string.IsNullOrWhiteSpace(mongoConnectionString) || string.IsNullOrWhiteSpace(mongoDatabase))
    throw new InvalidOperationException(
        "La configuration MongoDB est manquante. Lancez l'application via ./run.sh");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlServer(rentalConnectionString));
builder.Services.AddScoped<RentalService>();
builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConnectionString));
builder.Services.AddSingleton<IReviewService>(services =>
    new MongoReviewService(
        services.GetRequiredService<IMongoClient>().GetDatabase(mongoDatabase)));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
