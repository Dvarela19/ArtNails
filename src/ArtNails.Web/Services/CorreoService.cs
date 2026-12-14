using System.Net;
using System.Net.Mail;
using ArtNails.Web.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ArtNails.Web.Services;

public class OpcionesCorreo
{
    public string? Host { get; set; }
    public int Puerto { get; set; } = 587;
    public string? Usuario { get; set; }
    public string? Clave { get; set; }
    public string? Remitente { get; set; }
    public string NombreRemitente { get; set; } = "Art Nails";
    public bool UsarSsl { get; set; } = true;

    public bool Configurado => !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(Remitente);
}

/// <summary>
/// Envía los correos de Identity (recuperar contraseña, confirmar correo) por SMTP.
/// Si la sección "Correo" no está configurada, en desarrollo escribe el enlace en el log y en producción solo avisa.
/// </summary>
public class CorreoService(IOptions<OpcionesCorreo> opciones, IWebHostEnvironment entorno, ILogger<CorreoService> log)
    : IEmailSender<ApplicationUser>
{
    private readonly OpcionesCorreo cfg = opciones.Value;

    public Task SendConfirmationLinkAsync(ApplicationUser user, string email, string confirmationLink) =>
        EnviarAsync(email, "Confirma tu correo",
            $"<p>Hola {WebUtility.HtmlEncode(user.Nombre)},</p><p>Confirma tu cuenta haciendo clic <a href='{confirmationLink}'>aquí</a>.</p>",
            confirmationLink);

    public Task SendPasswordResetLinkAsync(ApplicationUser user, string email, string resetLink) =>
        EnviarAsync(email, "Restablecer contraseña",
            $"<p>Hola {WebUtility.HtmlEncode(user.Nombre)},</p><p>Para crear una nueva contraseña haz clic <a href='{resetLink}'>aquí</a>.</p><p>Si no lo solicitaste, ignora este correo.</p>",
            resetLink);

    public Task SendPasswordResetCodeAsync(ApplicationUser user, string email, string resetCode) =>
        EnviarAsync(email, "Código para restablecer contraseña",
            $"<p>Tu código es: <strong>{WebUtility.HtmlEncode(resetCode)}</strong></p>", resetCode);

    private async Task EnviarAsync(string destino, string asunto, string html, string enlace)
    {
        if (!cfg.Configurado)
        {
            if (entorno.IsDevelopment())
                log.LogWarning("Correo no configurado. Mensaje para {Destino} - {Asunto}: {Enlace}", destino, asunto, enlace);
            else
                log.LogWarning("Correo no configurado: no se pudo enviar '{Asunto}'. Configura la sección 'Correo' en appsettings.", asunto);
            return;
        }

        using var cliente = new SmtpClient(cfg.Host, cfg.Puerto) { EnableSsl = cfg.UsarSsl };
        if (!string.IsNullOrEmpty(cfg.Usuario))
            cliente.Credentials = new NetworkCredential(cfg.Usuario, cfg.Clave);

        using var mensaje = new MailMessage
        {
            From = new MailAddress(cfg.Remitente!, cfg.NombreRemitente),
            Subject = asunto,
            Body = html,
            IsBodyHtml = true,
        };
        mensaje.To.Add(destino);

        try
        {
            await cliente.SendMailAsync(mensaje);
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Error enviando correo '{Asunto}'", asunto);
        }
    }
}
