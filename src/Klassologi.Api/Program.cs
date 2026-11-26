using System.Diagnostics;
using Klassologi.Api;
using Klassologi.Api.Data;
using Klassologi.Api.Features.Classes;
using Klassologi.Api.Features.Identity;
using Klassologi.Api.Features.Posts;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Klassologi")
    ?? throw new InvalidOperationException("ConnectionStrings:Klassologi saknas i konfigurationen.");

builder.Services.AddSingleton(new Db(connectionString));

// Autentisering: session i cookie. Hur användare loggar in (egna konton eller SSO) är en
// öppen fråga (Q2) – inloggning är inte implementerad ännu. Claims-formatet i
// Auth/UserIdentity.cs är det interna kontraktet som inloggningen ska uppfylla.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "klassologi";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.LoginPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
    });
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();

// Alla tidsstämpelar lagras och returneras som UTC (Technology.md). DATETIME-värden
// från databasen bär inte på tidszon, så de serialiseras med UTC-markör.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new UtcDateTimeJsonConverter()));

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        if (exception is UnauthorizedAccessException)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "Du är inte inloggad." });
        }
        else
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new { error = "Ett oväntat fel inträffade." });
        }
    });
});

// Tillämpa versionerade databasmigreringar (Data/Migrations/Sql) vid start.
await using (var connection = app.Services.GetRequiredService<Db>().CreateConnection())
{
    await MigrationRunner.MigrateAsync(connection, app.Lifetime.ApplicationStopping);
}

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");

app.MapIdentity();
app.MapClasses();
app.MapPosts();
app.MapDevLogin();

app.Run();

// Exponeras för WebApplicationFactory i testerna.
public partial class Program;
