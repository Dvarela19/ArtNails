using System.Security.Claims;
using ArtNails.Web.Data;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace ArtNails.Web.Services;

/// <summary>Quién está usando el panel: un admin ve todo; una empleada solo lo suyo.</summary>
public record SesionPersonal(string UsuarioId, bool EsAdmin, int? EmpleadaId)
{
    /// <summary>Filtro a aplicar: null = sin restricción (admin). -1 = empleada sin ficha vinculada (no ve nada).</summary>
    public int? FiltroEmpleada => EsAdmin ? null : EmpleadaId ?? -1;

    public static async Task<SesionPersonal> ObtenerAsync(Task<AuthenticationState> authState, IDbContextFactory<ApplicationDbContext> dbFactory)
    {
        var user = (await authState).User;
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var esAdmin = user.IsInRole(Roles.Admin);
        await using var db = await dbFactory.CreateDbContextAsync();
        var empleadaId = await db.Empleadas.Where(e => e.UsuarioId == id).Select(e => (int?)e.Id).FirstOrDefaultAsync();
        return new SesionPersonal(id, esAdmin, empleadaId);
    }
}
