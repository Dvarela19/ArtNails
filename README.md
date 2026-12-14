# Art Nails — Sistema de reservas para salón de uñas

Reescritura moderna de ArtNails2 (ASP.NET MVC 5 / .NET Framework 4.8), hecha con:

- **.NET 10 (LTS, con soporte hasta noviembre de 2028)**, ASP.NET Core y **Blazor** (interactividad en el servidor)
- **Entity Framework Core 10** + **SQL Server** (Express sirve)
- **ASP.NET Core Identity**: contraseñas con hash, roles y bloqueo tras 5 intentos fallidos
- Bootstrap 5 + Bootstrap Icons, incluidos en el proyecto (funciona sin internet)
- Pruebas automáticas con xUnit

## Qué hace

**Sitio público**
- Portada, servicios con precios y duraciones, equipo, horario, galería y contacto (todo sale de la base de datos)
- Reserva en 4 pasos: servicio → especialista (o "sin preferencia") → día y hora libres → confirmar
- Registro e inicio de sesión de clientes; "Mis citas" con próximas citas, historial y cancelación

**Panel (`/admin`)**
| Página | Admin | Empleada |
|---|---|---|
| Resumen (citas de hoy, próximos 7 días, ingresos, más pedidos) | ✔ | solo lo suyo |
| Agenda del día por especialista, cambio de estado y nueva cita (por teléfono o sin cita) | ✔ | solo su columna |
| Citas: lista con filtros y paginación | ✔ | solo las suyas |
| Servicios y categorías (precio, duración, quién lo realiza) | ✔ | |
| Empleadas: datos, foto, horario semanal por turnos, bloqueos/vacaciones, acceso al panel | ✔ | |
| Galería (subir y ordenar fotos) | ✔ | |
| Clientes (búsqueda, editar datos, restablecer contraseña) | ✔ | |
| Accesos (administradores) | ✔ | |
| Configuración del negocio (nombre, contacto, moneda, reglas de reserva) | ✔ | |

**Reglas de reserva** (configurables): intervalo entre horas, anticipación mínima, días máximos hacia adelante y horas mínimas para cancelar. Las reservas usan una transacción `Serializable`, así que dos personas no pueden reservar la misma hora al mismo tiempo.

## Cómo ejecutarlo (desarrollo)

Requisitos: SDK de .NET 10 o superior y SQL Server (por defecto `.\SQLEXPRESS`).

```powershell
cd "D:\USB PC\ProyectoFinalArtNails\ArtNails"
dotnet run --project src/ArtNails.Web --launch-profile http
```

Abre http://localhost:5065. La primera vez se crea sola la base **ArtNailsDb**, con los roles, un administrador inicial y el catálogo de servicios con Irene y Valeria.

- Las credenciales del admin de desarrollo están en `src/ArtNails.Web/appsettings.Development.json` (`AdminInicial`). Este archivo no se sube a git; hay una copia de ejemplo en `appsettings.Development.example.json`.
- Los precios iniciales son **de ejemplo**: ajústalos en Admin → Servicios.

Pruebas:

```powershell
dotnet test
```

## Configuración (`appsettings.json`)

| Clave | Para qué sirve |
|---|---|
| `ConnectionStrings:DefaultConnection` | Servidor y base de datos de SQL Server |
| `Cultura` | Formato de fechas y números (`es-ES`, `es-CR`, `es-MX`…) |
| `AdminInicial:Email` / `Clave` | Crea el primer administrador si todavía no hay ninguno |
| `Almacenamiento:Ruta` | Carpeta donde se guardan las fotos subidas (fuera de `wwwroot`) |
| `Correo:*` | SMTP para "olvidé mi contraseña". Sin configurar, el admin puede restablecer claves desde Clientes |

En producción no guardes contraseñas en `appsettings.json`: usa variables de entorno (por ejemplo `Correo__Clave`, `AdminInicial__Clave`).

## Instalarlo para un salón (sin publicarlo en internet)

1. Publicar: `dotnet publish src/ArtNails.Web -c Release -o publicar`
2. En el PC o servidor del salón: instalar el **ASP.NET Core Runtime 10 Hosting Bundle** y SQL Server Express.
3. Copiar la carpeta `publicar`, ajustar `appsettings.json` (conexión, `AdminInicial`, `Cultura`) y crear un sitio en **IIS** apuntando a esa carpeta. También se puede ejecutar directamente con `ArtNails.Web.exe --urls http://0.0.0.0:5000` para usarlo en la red local.
4. Entrar con el admin inicial, cambiar su contraseña y completar **Configuración**, **Servicios** y **Empleadas**.
5. Respaldar la base `ArtNailsDb` y la carpeta `datos/uploads`.

## Estructura

```
src/ArtNails.Web/
  Data/         Entidades, DbContext, migraciones y carga inicial (DbSeeder)
  Services/     Disponibilidad (cálculo puro), ReservasService, correo, archivos, sesión del personal
  Components/
    Pages/      Sitio público (Home, Servicios, Galería, Reservar, MisCitas)
    Pages/Admin Panel de gestión
    Account/    Login, registro, recuperar contraseña, mi cuenta (Identity)
    Layout/     MainLayout (público) y AdminLayout (panel)
tests/ArtNails.Tests/  Pruebas de disponibilidad y reservas (SQLite en memoria)
```

Crear una migración después de cambiar el modelo:

```powershell
dotnet tool restore
dotnet tool run dotnet-ef migrations add NombreDelCambio -p src/ArtNails.Web -o Data/Migrations
```
