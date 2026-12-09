# Faweys Banking

## Integrantes

| Integrante | Matrícula |
|---|---|
| Welinton De Jesus Corporan Fabal | 2025-1073 |
| Yerlin Rojas Gálvez | 2021-0540 |
| Angel Farrell Mosquea Rosa | 2025-1091 |

## Descripción

Faweys Banking es un sistema bancario desarrollado con .NET, compuesto por una aplicación web MVC y una API REST. Su arquitectura está organizada por capas y utiliza Entity Framework Core para la persistencia de datos y ASP.NET Core Identity para la gestión de usuarios.

El proyecto también contempla Azure Functions para la ejecución de tareas programadas relacionadas con las cuotas de los préstamos.

## Estructura del proyecto

La solución principal contiene los siguientes proyectos:

| Proyecto | Descripción |
|---|---|
| `FaweysBankingApp` | Aplicación web MVC. |
| `FaweysBankingApi` | API REST. |
| `FaweysBankingApp.Core.Application` | Lógica de aplicación. |
| `FaweysBankingApp.Core.Domain` | Entidades y reglas del dominio. |
| `FaweysBankingApp.Infrastructure.Identity` | Gestión de identidad y autenticación. |
| `FaweysBankingApp.Infrastructure.Persistence` | Persistencia y acceso a datos. |
| `FaweysBankingApp.Infrastructure.Shared` | Servicios e infraestructura compartida. |
| `FaweysBankingApp.Unit.Tests` | Pruebas unitarias. |
| `FaweysBankingApp.Integration.Tests` | Pruebas de integración. |
| `FaweysBankingApp.Functions` | Azure Function para marcar cuotas vencidas (`MarkOverdueInstallmentsFunction`). |

## Requisitos

- .NET SDK 9.
- SQL Server (LocalDB es suficiente para desarrollo).
- Entity Framework Core Tools:

  ```powershell
  dotnet tool install --global dotnet-ef
  ```

- Visual Studio 2022 o VS Code (opcional).
- Azure Functions Core Tools v4 y Azurite (solo si se ejecuta el proyecto Functions).

## Quick Start (5 minutos)

### 1. Restaurar y compilar

Desde el directorio raíz de la solución:

```powershell
dotnet restore
dotnet build
```

### 2. Confiar en el certificado HTTPS de desarrollo

Para que la WebApp funcione tanto en HTTP como en HTTPS:

```powershell
dotnet dev-certs https --trust
```

### 3. Configurar los archivos de configuración

Crear los archivos `appsettings.Development.json` en los siguientes directorios:

- `FaweysBankingApp/`
- `FaweysBankingApi/`

Consultar la sección [Configuración](#configuración) para conocer los valores necesarios.

### 4. Aplicar migraciones

Ejecutar los siguientes comandos desde el directorio raíz de la solución:

```powershell
dotnet ef database update --context FaweysBankingAppContext --project FaweysBankingApp.Infrastructure.Persistence --startup-project FaweysBankingApp

dotnet ef database update --context IdentityContext --project FaweysBankingApp.Infrastructure.Identity --startup-project FaweysBankingApp
```

### 5. Ejecutar la WebApp

```powershell
cd FaweysBankingApp
dotnet run
```

Abrir en el navegador:

- HTTP: [http://localhost:5165](http://localhost:5165)
- HTTPS: [https://localhost:7296](https://localhost:7296)

> La URL HTTPS requiere haber confiado previamente en el certificado de desarrollo.

### 6. Ejecutar la API

En otra terminal:

```powershell
cd FaweysBankingApi
dotnet run
```

Swagger estará disponible en:

[http://localhost:5196/swagger](http://localhost:5196/swagger)

---

## Configuración

### Base de datos

Ambos proyectos deben utilizar la misma instancia de SQL Server y la misma base de datos: `FaweysBankingDB`.

Ejemplo de configuración para LocalDB en `appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=FaweysBankingDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True",
    "IdentityConnection": "Server=(localdb)\\MSSQLLocalDB;Database=FaweysBankingDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
  }
}
```

Se utilizan dos contextos de Entity Framework Core:

- `FaweysBankingAppContext`
- `IdentityContext`

### Autenticación (JWT)

La API utiliza JWT para la autenticación.

Configurar `JwtSettings` en `FaweysBankingApi/appsettings.json` o `FaweysBankingApi/appsettings.Development.json`:

```json
{
  "JwtSettings": {
    "Issuer": "FaweysBankingApi",
    "Audience": "FaweysBankingApiClients",
    "SecretKey": "FaweysBankingDemoSecretKey_ChangeInProduction_2026_ABCDEFGHIJ",
    "DurationInMinutes": 60
  }
}
```

> **Importante:** En producción, la `SecretKey` debe tener al menos 32 caracteres y mantenerse fuera del repositorio. Se recomienda utilizar variables de entorno o un servicio seguro de gestión de secretos.

### Correo electrónico (Mailtrap)

El sistema utiliza un servidor SMTP para el envío de notificaciones.

En desarrollo se puede configurar cualquier servidor SMTP (Mailtrap, SMTP4Dev, etc.) en `appsettings.Development.json`:

```json
{
  "MailSettings": {
    "SmtpHost": "sandbox.smtp.mailtrap.io",
    "SmtpPort": 587,
    "EmailFrom": "no-reply@faweysbanking.com",
    "DisplayName": "Faweys Banking",
    "SmtpUser": "TU_USUARIO_MAILTRAP",
    "SmtpPass": "TU_PASSWORD_MAILTRAP",
    "UseSsl": false
  }
}
```

Si `SmtpHost` está vacío, la aplicación no envía correos, pero tampoco falla. En su lugar, se registra una advertencia (*warning*) en los logs.

### Azure Functions

El proyecto `FaweysBankingApp.Functions` utiliza un archivo `local.settings.json` con las siguientes configuraciones:

- `AzureWebJobsStorage`
- `FUNCTIONS_WORKER_RUNTIME`
- `UseInMemoryDatabase`
- `ConnectionStrings:DefaultConnection`

El runtime utilizado es:

```text
dotnet-isolated
```

> **Seguridad:** Las credenciales, claves secretas y cadenas de conexión privadas deben mantenerse fuera del repositorio.

---

## Migraciones

Las migraciones se pueden ejecutar desde Visual Studio utilizando la Package Manager Console:

```powershell
Update-Database -Context FaweysBankingAppContext
Update-Database -Context IdentityContext
```

O desde la CLI de .NET:

```powershell
dotnet ef database update --context FaweysBankingAppContext --project FaweysBankingApp.Infrastructure.Persistence --startup-project FaweysBankingApp

dotnet ef database update --context IdentityContext --project FaweysBankingApp.Infrastructure.Identity --startup-project FaweysBankingApp
```

---

## Ejecución

Las siguientes son las URL predeterminadas de los servicios:

| Aplicación | URL por defecto |
|---|---|
| WebApp (HTTP) | [http://localhost:5165](http://localhost:5165) |
| WebApp (HTTPS) | [https://localhost:7296](https://localhost:7296) |
| WebAPI (HTTP) | [http://localhost:5196](http://localhost:5196) |
| WebAPI (HTTPS) | [https://localhost:7002](https://localhost:7002) |
| Swagger | [http://localhost:5196/swagger](http://localhost:5196/swagger) |

> La WebApp ejecuta automáticamente los procesos de inicialización de datos (*seeds*) al iniciar.

## Usuarios iniciales

El sistema incluye los siguientes usuarios para el entorno de desarrollo y pruebas:

| Usuario | Contraseña |
|---|---|
| `admin` | `123P@$$word!` |
| `cajero` | `123P@$$word!` |
| `cliente` | `123P@$$word!` |
| `commerce01` | `123P@$$word!` |

> **Nota:** Estas credenciales corresponden exclusivamente al entorno de desarrollo y pruebas. No deben utilizarse en producción.

---

## Pruebas

Para ejecutar las pruebas unitarias y de integración, utilizar el siguiente comando desde el directorio raíz de la solución:

```powershell
dotnet test
```

---

## Notas finales

El proyecto utiliza las siguientes tecnologías y patrones de arquitectura:

- **Onion Architecture:** organización de la solución por capas.
- **CQRS:** separación de responsabilidades mediante MediatR.
- **Entity Framework Core:** persistencia y acceso a datos.
- **FluentValidation:** validación de datos.
- **Serilog:** gestión y registro de logs.
- **JWT:** autenticación y autorización mediante tokens.
- **ASP.NET Core Identity:** gestión de usuarios y autenticación.

### Logs

Los logs se escriben en el directorio `logs/`, utilizando archivos con extensión `.log` y salida por consola.

Se evita exponer información sensible en los registros.

### Hermes Pay

El módulo Hermes Pay permite procesar pagos con tarjeta y consultar transacciones mediante los siguientes endpoints:

| Método HTTP | Endpoint | Descripción |
|---|---|---|
| `POST` | `/api/pay/process-payment/{commerceId}` | Procesar un pago con tarjeta. |
| `GET` | `/api/pay/get-transactions/{commerceId}` | Consultar las transacciones de un comercio. |
