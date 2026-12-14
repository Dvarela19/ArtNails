using Microsoft.AspNetCore.Components.Forms;

namespace ArtNails.Web.Services;

/// <summary>
/// Guarda las imágenes subidas (galería, fotos de empleadas) fuera de wwwroot,
/// en la carpeta configurada en "Almacenamiento:Ruta". Se sirven bajo /uploads.
/// </summary>
public class ArchivosService(IConfiguration config, IWebHostEnvironment entorno)
{
    public const long TamanoMaximo = 5 * 1024 * 1024; // 5 MB
    private static readonly Dictionary<string, byte[][]> Firmas = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = [[0xFF, 0xD8, 0xFF]],
        [".jpeg"] = [[0xFF, 0xD8, 0xFF]],
        [".png"] = [[0x89, 0x50, 0x4E, 0x47]],
        [".webp"] = [[0x52, 0x49, 0x46, 0x46]],
    };

    public string RaizFisica { get; } = Path.GetFullPath(
        Path.Combine(entorno.ContentRootPath, config["Almacenamiento:Ruta"] ?? "datos/uploads"));

    /// <summary>Guarda la imagen y devuelve la URL relativa (ej. "uploads/galeria/abc.jpg").</summary>
    public async Task<string> GuardarImagenAsync(IBrowserFile archivo, string carpeta)
    {
        var extension = Path.GetExtension(archivo.Name);
        if (!Firmas.TryGetValue(extension, out var firmas))
            throw new InvalidOperationException("Formato no permitido. Usa JPG, PNG o WEBP.");
        if (archivo.Size > TamanoMaximo)
            throw new InvalidOperationException("La imagen supera los 5 MB.");

        using var memoria = new MemoryStream();
        await using (var entrada = archivo.OpenReadStream(TamanoMaximo))
            await entrada.CopyToAsync(memoria);
        var bytes = memoria.ToArray();

        if (!firmas.Any(f => bytes.AsSpan().StartsWith(f)))
            throw new InvalidOperationException("El archivo no parece ser una imagen válida.");

        var carpetaSegura = string.Concat(carpeta.Where(char.IsLetterOrDigit));
        var directorio = Path.Combine(RaizFisica, carpetaSegura);
        Directory.CreateDirectory(directorio);

        var nombre = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        await File.WriteAllBytesAsync(Path.Combine(directorio, nombre), bytes);
        return $"uploads/{carpetaSegura}/{nombre}";
    }

    public void Eliminar(string? urlRelativa)
    {
        if (string.IsNullOrWhiteSpace(urlRelativa) || !urlRelativa.StartsWith("uploads/")) return;
        var ruta = Path.GetFullPath(Path.Combine(RaizFisica, urlRelativa["uploads/".Length..]));
        if (ruta.StartsWith(RaizFisica + Path.DirectorySeparatorChar) && File.Exists(ruta))
            File.Delete(ruta);
    }
}
