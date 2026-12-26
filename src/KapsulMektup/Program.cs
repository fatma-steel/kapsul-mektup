using System.Text.Encodings.Web;
using System.Text.Unicode;
using KapsulMektup.Data;
using KapsulMektup.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.WebEncoders;

var builder = WebApplication.CreateBuilder(args);

var port = builder.Configuration["PORT"];
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Services.AddControllersWithViews();
builder.Services.Configure<WebEncoderOptions>(options =>
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

var databaseUrl = builder.Configuration["DATABASE_URL"];
var sqlitePath = builder.Configuration["SQLITE_PATH"];
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (!string.IsNullOrWhiteSpace(databaseUrl))
    {
        options.UseNpgsql(DatabaseUrl.ToNpgsqlConnectionString(databaseUrl));
    }
    else
    {
        options.UseSqlite($"Data Source={(string.IsNullOrWhiteSpace(sqlitePath) ? "kapsul.db" : sqlitePath)}");
    }
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<LetterService>();
builder.Services.AddScoped<DeliveryService>();

var smtpOptions = SmtpOptions.FromConfiguration(builder.Configuration);
builder.Services.AddSingleton(smtpOptions);
if (smtpOptions.IsConfigured)
{
    builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
}
else
{
    builder.Services.AddSingleton<IEmailSender, LoggingEmailSender>();
}

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    app.Logger.LogInformation(
        "Veritabanı hazır. Sağlayıcı: {Provider}, e-posta: {EmailMode}",
        db.Database.ProviderName,
        smtpOptions.IsConfigured ? "SMTP" : "yalnızca log");
}

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/hata");
}

app.UseStatusCodePagesWithReExecute("/hata/{0}");
app.UseStaticFiles();
app.UseRouting();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

public partial class Program;
