using BlazorWindowsAuthDemo;
using BlazorWindowsAuthDemo.Components;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Server.IISIntegration;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

var adGroupOptions = builder.Configuration
    .GetSection(AdGroupOptions.SectionName)
    .Get<AdGroupOptions>() ?? new AdGroupOptions();
var roles = adGroupOptions.Groups
    .Select(group => group.Role)
    .Where(role => !string.IsNullOrWhiteSpace(role))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (adGroupOptions.Groups.Count == 0 ||
    adGroupOptions.Groups.Any(group =>
        string.IsNullOrWhiteSpace(group.Name) || string.IsNullOrWhiteSpace(group.Role)))
{
    throw new InvalidOperationException(
        "Configure at least one AD group with a group name and role in the AdGroups section.");
}

builder.Services
    .AddAuthentication(IISDefaults.AuthenticationScheme);
builder.Services.Configure<AdGroupOptions>(
    builder.Configuration.GetSection(AdGroupOptions.SectionName));
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.AddPolicy("AdGroupAccess", policy => policy.RequireRole(roles));
});
builder.Services.AddTransient<IClaimsTransformation, AdGroupClaimsTransformation>();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddHttpClient<BackendApiClient>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
