using System.Security.Claims;
using ArtNails.Web.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ArtNails.Web.Services;

/// <summary>Agrega el nombre de pila a la sesión para mostrarlo en la interfaz.</summary>
public class ClaimsFactory(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(userManager, roleManager, options)
{
    public const string Nombre = "nombre";

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identidad = await base.GenerateClaimsAsync(user);
        if (!string.IsNullOrWhiteSpace(user.Nombre))
            identidad.AddClaim(new Claim(Nombre, user.Nombre));
        return identidad;
    }
}

public static class ClaimsExtensiones
{
    public static string NombreVisible(this ClaimsPrincipal user) =>
        user.FindFirst(ClaimsFactory.Nombre)?.Value ?? user.Identity?.Name ?? "";
}
