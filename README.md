# control-gastos

Aplicación personal de control de gastos.

> En construcción. Las instrucciones completas llegan al cerrar el primer hito.

## Levantar todo con Docker

Requiere Docker.

1. Copiar `.env.example` a `.env` y elegir una contraseña para la base.
2. `docker compose up --build -d --wait`
3. Abrir `http://localhost:8080`: la API sirve la web compilada y responde en `/api`.

## Desarrollo local

Requiere el SDK de .NET 10, Docker y Node.js.

1. Copiar `.env.example` a `.env` y elegir una contraseña para la base.
2. Levantar solo Postgres: `docker compose up -d --wait db` (queda en `127.0.0.1:5433`).
3. Guardar la cadena de conexión de la API, con la misma contraseña:

   ```sh
   dotnet user-secrets set "ConnectionStrings:Default" "Host=127.0.0.1;Port=5433;Database=control_gastos;Username=control_gastos;Password=<contraseña>" --project src/ControlGastos.Api
   ```

4. Correr la API: `dotnet run --project src/ControlGastos.Api`. Al arrancar aplica las migraciones pendientes.
5. Correr la web, en `web/`: `npm ci` y después `npm run dev`. Queda en `http://localhost:5173` y reenvía `/api` a la API.
   - `npm run dev:lan` la expone también en la red local, para abrirla desde el celular. Cualquiera en esa red puede entrar.

Tests: `dotnet test --solution ControlGastos.slnx` (los de integración necesitan Docker).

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
