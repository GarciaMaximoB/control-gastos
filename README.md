# control-gastos

Aplicación personal de control de gastos.

> En construcción. Por ahora hay una pantalla de estado que muestra si la API y la base responden.

## Levantar todo con Docker

Requiere Docker.

1. Copiar `.env.example` a `.env` y elegir una contraseña para la base.
2. `docker compose up --build -d --wait`
3. Abrir `http://localhost:8080`: la API sirve la web compilada y responde en `/api`.

`docker compose stop` apaga todo sin borrar datos. `docker compose down -v` borra también la base.

Crear un usuario, o cambiar su contraseña si ya existe: `docker compose run --rm api create-user <nombre>`. Pide la contraseña dos veces, sin mostrarla; debe tener al menos 15 caracteres. El comando usa la imagen ya construida: después de cambiar el código, reconstruirla con `docker compose build api`.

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
6. Crear un usuario, o cambiar su contraseña si ya existe: `dotnet run --project src/ControlGastos.Api -- create-user <nombre>`. Pide la contraseña dos veces, sin mostrarla; debe tener al menos 15 caracteres.

Tests: `dotnet test --solution ControlGastos.slnx`. Los de integración necesitan Docker abierto: crean su propio Postgres en cada corrida.

## Estructura

| Carpeta | Qué contiene |
|---|---|
| `src/ControlGastos.Core` | Reglas de negocio e interfaces. No depende de ningún otro proyecto |
| `src/ControlGastos.Infrastructure` | Acceso a Postgres (Npgsql, Dapper) y migraciones SQL (DbUp) |
| `src/ControlGastos.Api` | Controllers HTTP y comandos de consola; conecta cada interfaz con su implementación |
| `tests/ControlGastos.Core.Tests` | Tests unitarios, sin Docker |
| `tests/ControlGastos.IntegrationTests` | Tests contra la API y un Postgres real (Testcontainers) |
| `web` | Frontend: Vite, React, TanStack Query y Router, Tailwind |

## Stack

| Pieza | Elección |
|---|---|
| Backend | C# · ASP.NET Core Web API (.NET 10) |
| Base de datos | PostgreSQL 18 |
| Acceso a datos | Dapper con SQL escrito a mano; migraciones con DbUp |
| Autenticación | JWT (próximamente) |
| Tests | xUnit v3, Testcontainers |
| Infraestructura | Docker Compose |
| Frontend | React con Vite, TanStack Query y Router, Tailwind |
