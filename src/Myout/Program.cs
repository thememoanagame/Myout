using Myout.Components;
using Myout.Infrastructure.Media;
using Myout.Media;
using Myout.Infrastructure.ArtifactLifecycle;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddMudServices();
builder.Services
    .AddOptions<MediaEngineOptions>()
    .Bind(builder.Configuration.GetSection(MediaEngineOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.YtDlpPath),
        "MediaEngine:YtDlpPath must be configured.")
    .Validate(options => options.ProcessTimeoutSeconds is > 0 and <= 7200,
        "MediaEngine:ProcessTimeoutSeconds must be between 1 and 7200.")
    .Validate(options => string.IsNullOrWhiteSpace(options.TemporaryDirectory)
                        || Path.IsPathFullyQualified(options.TemporaryDirectory),
        "MediaEngine:TemporaryDirectory must be an absolute path when configured.")
    .ValidateOnStart();
builder.Services.AddSingleton<IProcessRunner, ProcessRunner>();
builder.Services.AddSingleton<IYtDlpProcessAdapter, YtDlpProcessAdapter>();
builder.Services.AddScoped<IMediaExtractionService, MediaExtractionService>();
builder.Services
    .AddOptions<ArtifactStorageOptions>()
    .Bind(builder.Configuration.GetSection(ArtifactStorageOptions.SectionName))
    .Validate(options => Path.IsPathFullyQualified(options.Directory),
        "Artifacts:Directory must be an absolute path.")
    .Validate(options => options.Retention >= TimeSpan.FromMinutes(1)
                         && options.Retention <= TimeSpan.FromHours(12),
        "Artifacts:Retention must be between 1 minute and 12 hours.")
    .Validate(options => options.CleanupInterval >= TimeSpan.FromSeconds(5)
                         && options.CleanupInterval <= TimeSpan.FromHours(1),
        "Artifacts:CleanupInterval must be between 5 seconds and 1 hour.")
    .ValidateOnStart();
builder.Services.AddSingleton<ArtifactStore>();
builder.Services.AddSingleton<IArtifactJobService, ArtifactJobService>();
builder.Services.AddHostedService<ArtifactCleanupService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.MapGet("/download/{id}", async (string id, ArtifactStore artifacts, CancellationToken cancellationToken) =>
{
    var result = await artifacts.OpenDownloadAsync(id, cancellationToken);
    return result.Status switch
    {
        ArtifactDownloadStatus.Found => Results.Stream(
            result.Stream!, "audio/mpeg", result.FileName!, enableRangeProcessing: false),
        ArtifactDownloadStatus.Expired => Results.StatusCode(StatusCodes.Status410Gone),
        _ => Results.NotFound()
    };
}).AllowAnonymous();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
