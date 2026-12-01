using System.Security.Claims;
using System.Security.Principal;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace BlazorWindowsAuthDemo;

public sealed class AdGroupClaimsTransformation(
    IOptions<AdGroupOptions> options) : IClaimsTransformation
{
    public const string GroupClaimType = "ad_group";
    private const string AdClaimsAuthenticationType = "AD group claims";

    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (!OperatingSystem.IsWindows() ||
            principal.Identities.OfType<WindowsIdentity>().FirstOrDefault() is not
                { IsAuthenticated: true } windowsIdentity ||
            principal.Identities.Any(identity =>
                identity.AuthenticationType == AdClaimsAuthenticationType))
        {
            return Task.FromResult(principal);
        }

        var claims = new List<Claim>();

        foreach (var groupSid in windowsIdentity.Groups ?? new IdentityReferenceCollection())
        {
            string groupName;
            try
            {
                groupName = groupSid.Translate(typeof(NTAccount)).Value;
            }
            catch (IdentityNotMappedException)
            {
                continue;
            }

            claims.Add(new Claim(GroupClaimType, groupName));

            foreach (var mapping in options.Value.Groups.Where(group =>
                         string.Equals(group.Name, groupName, StringComparison.OrdinalIgnoreCase)))
            {
                claims.Add(new Claim(ClaimTypes.Role, mapping.Role));
            }
        }

        principal.AddIdentity(new ClaimsIdentity(
            claims,
            AdClaimsAuthenticationType,
            ClaimTypes.Name,
            ClaimTypes.Role));

        return Task.FromResult(principal);
    }
}
