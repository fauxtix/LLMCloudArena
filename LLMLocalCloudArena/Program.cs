using LLMLocalCloudArena.Services.Helpers;
using LLMLocalCloudArena.Services.Implementations.Repositories;
using LLMLocalCloudArena.Services.Implementations.Services;
using LLMLocalCloudArena.Services.Interfaces.Repositories;
using LLMLocalCloudArena.Services.Interfaces.Services;
using LLMLocalCloudArena.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.FluentUI.AspNetCore.Components;
using Serilog;
using LLMLocalCloudArena.PromptTemplates;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    SqliteTypeHandlers.Register();

    var builder = WebApplication.CreateBuilder(args);

    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

    builder.Services.AddLocalization();

    string dbPath = Path.Combine(builder.Environment.ContentRootPath, "cloud_arena.db");
    builder.Configuration["ConnectionStrings:SqliteConnection"] = $"Data Source={dbPath}";

    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .WriteTo.Console()
        .WriteTo.SQLite(
            sqliteDbPath: dbPath,
            tableName: "Logs",
            batchSize: 100
        ));

    builder.Services.AddRazorComponents()
        .AddInteractiveServerComponents();

    builder.Services.AddControllers();
    builder.Services.AddFluentUIComponents();

    builder.Services.Configure<JudgeScoreWeights>(builder.Configuration.GetSection(JudgeScoreWeights.SectionName));

    builder.Services.AddTransient<IDapperContext, DapperContext>();
    builder.Services.AddTransient<PromptFilesService>();
    builder.Services.AddTransient<ChatComposerService>();
    builder.Services.AddTransient<EvaluatePromptTemplate>();

    builder.Services.AddSingleton<MarkdownRenderer>();

    builder.Services.AddHttpClient<IOpenRouterCatalogService, OpenRouterCatalogService>(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(15);
        client.DefaultRequestHeaders.Add("Accept", "application/json");
    });

    builder.Services.AddMemoryCache();

    builder.Services.AddHttpClient<IGeminiCatalogService, GeminiCatalogService>(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(15);
        client.DefaultRequestHeaders.Add("Accept", "application/json");
    });

    builder.Services.AddHttpClient<InternetConnectivityService>();

    builder.Services.AddHttpClient<ReadmeService>(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(15);
    });

    builder.Services.AddHttpClient("GeminiChat", client =>
    {
        client.Timeout = TimeSpan.FromMinutes(5);
    });

    builder.Services.AddHttpClient("OpenRouterChat", client =>
    {
        client.Timeout = TimeSpan.FromMinutes(5);
    });

    builder.Services.AddScoped<ICloudChatService, CloudChatServiceFactory>();
    builder.Services.AddScoped<IBenchmarkRepository, BenchmarkRepository>();
    builder.Services.AddScoped<ISettingsRepository, SettingsRepository>();
    builder.Services.AddScoped<ILogRepository, LogRepository>();
    builder.Services.AddScoped<IConversationRepository, ConversationRepository>();
    builder.Services.AddScoped<IJudgeNameService, JudgeNameService>();

    builder.Services.AddTransient<IAnalysisService, LocalAnalysisService>();
    builder.Services.AddTransient<ITopicInsightService, TopicInsightService>();
    builder.Services.AddScoped<EvaluationCockpitService>();

    builder.Services.AddHttpClient();

    var enableHttpsRedirection = builder.Configuration.GetValue<bool>("Security:EnableHttpsRedirection", true);

    var app = builder.Build();

    using (var scope = app.Services.CreateScope())
    {
        var context = scope.ServiceProvider.GetRequiredService<IDapperContext>();
        DatabaseSchemaInitializer.EnsureSchema(context);
    }

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/error", createScopeForErrors: true);
        if (enableHttpsRedirection) app.UseHsts();
    }

    string[] supportedCultures = ["pt", "en"];
    var localizationOptions = new RequestLocalizationOptions()
        .SetDefaultCulture("pt")
        .AddSupportedCultures(supportedCultures)
        .AddSupportedUICultures(supportedCultures);

    localizationOptions.RequestCultureProviders.Clear();
    localizationOptions.RequestCultureProviders.Add(new CookieRequestCultureProvider());

    app.UseRequestLocalization(localizationOptions);
    app.UseRouting();

    app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
    if (enableHttpsRedirection) app.UseHttpsRedirection();
    app.UseAntiforgery();
    app.MapStaticAssets();
    app.MapControllers();

    app.MapRazorComponents<LLMLocalCloudArena.Components.App>()
        .AddInteractiveServerRenderMode();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "A aplicação falhou inesperadamente durante o arranque.");
}
finally
{
    Log.CloseAndFlush();
}
