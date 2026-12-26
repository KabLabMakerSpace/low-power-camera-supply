using System.Globalization;
using Microsoft.Extensions.Options;
using PoleSurroundV1.Core.Configuration;
using PoleSurroundV1.Web.Services;

// Numbers on the Calibrate page always use a dot for decimals.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services
    .AddOptions<PoleRigOptions>()
    .Bind(builder.Configuration.GetSection(PoleRigOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<PoleRigOptions>, PoleRigOptionsValidator>();

builder.Services.AddSingleton<RigState>();
builder.Services.AddSingleton<FeedHub>();
builder.Services.AddSingleton<CameraStatusBoard>();
builder.Services.AddSingleton<StitchStats>();
builder.Services.AddSingleton<JpegEncoder>();
builder.Services.AddSingleton<StitchService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<StitchService>());
builder.Services.AddHostedService<CaptureService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

/// <summary>Stops the app at start-up with a clear message if appsettings.json has a bad rig.</summary>
internal sealed class PoleRigOptionsValidator : IValidateOptions<PoleRigOptions>
{
    public ValidateOptionsResult Validate(string? name, PoleRigOptions options)
    {
        var errors = RigValidator.Validate(options);
        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}

public partial class Program
{
}
