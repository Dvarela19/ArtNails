using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ArtNails.Web.Data;

/// <summary>Cuenta de acceso (clientes, empleadas y administradores).</summary>
public class ApplicationUser : IdentityUser
{
    [MaxLength(80)]
    public string Nombre { get; set; } = "";

    [MaxLength(120)]
    public string Apellidos { get; set; } = "";

    public DateTime CreadoEn { get; set; } = DateTime.Now;

    public string NombreCompleto => $"{Nombre} {Apellidos}".Trim();
}
