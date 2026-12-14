using GameNewsAggregator.Configuration;
using GameNewsAggregator.Sources;
using GameNewsAggregator.Sources.YouTube;
using GameNewsAggregator.Sources.Reddit;
using GameNewsAggregator.Sources.Rss;
using GameNewsAggregator.Sources.X;
using GameNewsAggregator.Sources.GoogleNews;
using GameNewsAggregator.Services;
using GameNewsAggregator.Storage;
using GameNewsAggregator.Background;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Http.Resilience;
using Polly;

var builder = WebApplication.CreateBuilder(args);

// Configuration
builder.Services.Configure<SourceOptions>(builder.Configuration.GetSection("Sources"));
builder.Services.Configure<GamesOptions>(builder.Configuration.GetSection("Games"));
builder.Services.Configure<LlmOptions>(builder.Configuration.GetSection("Llm"));

// Database (SQLite)
var dbPath = Path.Combine(AppContext.BaseDirectory, "gamenews.db");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

// MediatR
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));

// Controllers
builder.Services.AddControllers();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddRazorPages();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Game News Aggregator", Version = "v1" });
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath);
});

// Core services
builder.Services.AddScoped<IContentRepository, EfContentRepository>();
builder.Services.AddSingleton<IDeduplicationService, DeduplicationService>();
builder.Services.AddSingleton<IRepostFilterService, RepostFilterService>();
builder.Services.AddSingleton<TopicMergeService>();
builder.Services.AddSingleton<GameLockService>();
builder.Services.AddSingleton<IContentCollector, ContentCollector>();
builder.Services.AddScoped<ICollectAndSummarizeService, CollectAndSummarizeService>();
builder.Services.AddSingleton<ISummaryService, LlmSummaryService>();

// HttpClient with retry policy
builder.Services.AddHttpClient("Default")
    .AddResilienceHandler("retry", builder =>
    {
        builder.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 3,
            Delay = TimeSpan.FromSeconds(1),
            BackoffType = Polly.DelayBackoffType.Exponential,
            UseJitter = true
        });
    });

builder.Services.AddSingleton<ISourceAdapter, YouTubeAdapter>();
builder.Services.AddSingleton<ISourceAdapter, RedditAdapter>();
builder.Services.AddSingleton<ISourceAdapter, RssBlogsAdapter>();
builder.Services.AddSingleton<ISourceAdapter, XAdapter>();
builder.Services.AddSingleton<ISourceAdapter, GoogleNewsAdapter>();

// Background collection
builder.Services.AddHostedService<DailyCollectionService>();

var app = builder.Build();

// Ensure database is created
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// Swagger UI
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Game News Aggregator v1"));
}

app.UseCors();
app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "ok", time = DateTime.UtcNow }))
    .WithName("HealthCheck")
    .WithSummary("Проверка работоспособности сервиса");

app.Run();
