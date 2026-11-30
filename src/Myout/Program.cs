using Myout.Components;
using Myout.Infrastructure.Media;
using Myout.Media;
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

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
