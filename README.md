# control-gastos

Aplicación personal de control de gastos.

> En construcción. Las instrucciones completas llegan al cerrar el primer hito.

## Desarrollo local

Requiere el SDK de .NET 10 y Docker.

1. Copiar `.env.example` a `.env` y elegir una contraseña para la base.
2. Levantar Postgres: `docker compose up -d --wait` (queda en `localhost:5433`).
3. Guardar la cadena de conexión de la API, con la misma contraseña:

   ```sh
   dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=control_gastos;Username=control_gastos;Password=<contraseña>" --project src/ControlGastos.Api
   ```

4. Correr la API: `dotnet run --project src/ControlGastos.Api`. Al arrancar aplica las migraciones pendientes.

## Stack previsto

| Pieza | Elección |
|---|---|
| Backend | C# · ASP.NET Core Web API (.NET 10) |
| Base de datos | PostgreSQL |
| Acceso a datos | Dapper con SQL escrito a mano |
| Autenticación | JWT |
| Tests | xUnit |
| Infraestructura | Docker Compose |
| Frontend | React |
