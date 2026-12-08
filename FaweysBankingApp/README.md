# Faweys Banking

## Integrantes

| Integrante                       | Matrícula |
| -------------------------------- | --------- |
| Welinton De Jesus Corporan Fabal | 2025-1073 |
| Yerlin Rojas Gálvez              | 2021-0540 |
| Angel Farrell Mosquea Rosa       | 2025-1091 |

## Descripción

Faweys Banking es un sistema bancario desarrollado con .NET, compuesto por una aplicación web MVC y una API REST. Su arquitectura está organizada por capas y utiliza Entity Framework Core para la persistencia de datos y ASP.NET Core Identity para la gestión de usuarios.

El proyecto también contempla Azure Functions para la ejecución de tareas programadas relacionadas con las cuotas de los préstamos.

## Estructura del proyecto

La solución principal contiene los siguientes proyectos:

| Proyecto                                      | Descripción                             |
| --------------------------------------------- | --------------------------------------- |
| `FaweysBankingApp`                            | Aplicación web MVC.                     |
| `FaweysBankingApi`                            | API REST.                               |
| `FaweysBankingApp.Core.Application`           | Lógica de aplicación.                   |
| `FaweysBankingApp.Core.Domain`                | Entidades y reglas del dominio.         |
| `FaweysBankingApp.Infrastructure.Identity`    | Gestión de identidad y autenticación.   |
| `FaweysBankingApp.Infrastructure.Persistence` | Persistencia y acceso a datos.          |
| `FaweysBankingApp.Infrastructure.Shared`      | Servicios e infraestructura compartida. |
| `FaweysBankingApp.Unit.Tests`                 | Pruebas unitarias.                      |
| `FaweysBankingApp.Integration.Tests`          | Pruebas de integración.                 |

### Azure Functions

El proyecto complementario `Functions` contiene `MarkOverdueInstallmentsFunction`, encargado de ejecutar diariamente el proceso de identificación y actualización de cuotas vencidas.

## Requisitos

- .NET SDK compatible con los proyectos de la solución.
- Visual Studio 2022 o compatible.
- SQL Server.
- Entity Framework Core Tools.
- Azure Functions Core Tools v4 y Azurite para la ejecución local de Functions.

## Configuración

### Base de datos

Configurar las cadenas de conexión en los archivos `appsettings.Development.json` de WebApp y WebAPI.

Ambos proyectos deben utilizar la misma instancia de SQL Server y la base de datos `FaweysBankingDB`.

Se utilizan dos contextos de Entity Framework Core:

- `FaweysBankingAppContext`
- `IdentityContext`

### Correo electrónico (Mailtrap)

El sistema utiliza Mailtrap Sandbox como servidor SMTP para las pruebas de envío de correos electrónicos.

Las credenciales se obtienen desde [Mailtrap Sandbox Settings](https://mailtrap.io/sandboxes/5061107/settings), en la sección **SMTP Settings**, seleccionando la integración SMTP.

Configurar los siguientes valores en `appsettings.Development.json`:

```json
"MailSettings": {
  "SmtpHost": "sandbox.smtp.mailtrap.io",
  "SmtpPort": 587,
  "EmailFrom": "no-reply@faweysbanking.com",
  "DisplayName": "Faweys Banking",
  "SmtpUser": "TU_USUARIO_MAILTRAP",
  "SmtpPass": "TU_PASSWORD_MAILTRAP",
  "UseSsl": false
}
```

### Autenticación

La API utiliza JWT para la autenticación de solicitudes. La clave secreta debe configurarse mediante `JwtSettings:SecretKey` en la configuración local de desarrollo.

### Azure Functions

El proyecto utiliza `local.settings.json` para su configuración local. Entre sus valores se encuentran:

- `AzureWebJobsStorage`
- `FUNCTIONS_WORKER_RUNTIME`
- `UseInMemoryDatabase`
- `ConnectionStrings:DefaultConnection`

El runtime configurado es `dotnet-isolated`.

Las credenciales, claves secretas y cadenas de conexión privadas deben mantenerse fuera del repositorio.

## Migraciones

La base de datos utiliza dos contextos independientes. Las migraciones se aplican desde la Consola del Administrador de paquetes de Visual Studio, seleccionando el proyecto de migraciones correspondiente:

```powershell
Update-Database -Context FaweysBankingAppContext
Update-Database -Context IdentityContext
```

## Ejecución

La aplicación web y la API utilizan las siguientes direcciones en el entorno de desarrollo:

| Aplicación | Dirección                                                        |
| ---------- | ---------------------------------------------------------------- |
| WebApp     | [https://localhost:7296](https://localhost:7296)                 |
| WebAPI     | [https://localhost:7002](https://localhost:7002)                 |
| Swagger    | [https://localhost:7002/swagger](https://localhost:7002/swagger) |

La WebApp ejecuta automáticamente los procesos de inicialización de datos (*seeds*) al iniciar.

## Usuarios iniciales

Las siguientes cuentas se crean mediante los seeds del sistema:

| Usuario      | Contraseña     |
| ------------ | -------------- |
| `admin`      | `123P@$$word!` |
| `cajero`     | `123P@$$word!` |
| `cliente`    | `123P@$$word!` |
| `commerce01` | `123P@$$word!` |

Estas credenciales corresponden al entorno de desarrollo y pruebas.

## Pruebas

Las pruebas unitarias y de integración se ejecutan desde el directorio raíz de la solución mediante:

```powershell
dotnet test
```
