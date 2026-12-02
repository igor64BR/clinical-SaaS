using Microsoft.AspNetCore.Authorization;

namespace Clinical.Identity.Authorization;

internal sealed record PermissionRequirement(string Permission) : IAuthorizationRequirement;
