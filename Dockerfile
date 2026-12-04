# syntax=docker/dockerfile:1

# Stage 1: build the web app into static files.
FROM node:26-alpine AS web
WORKDIR /web
# Dependencies first, so this layer is reused while package files don't change.
COPY web/package.json web/package-lock.json web/.npmrc ./
RUN npm ci
COPY web/ ./
RUN npm run build

# Stage 2: publish the API.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /source
COPY Directory.Build.props ./
COPY src/ControlGastos.Core/ControlGastos.Core.csproj src/ControlGastos.Core/
COPY src/ControlGastos.Infrastructure/ControlGastos.Infrastructure.csproj src/ControlGastos.Infrastructure/
COPY src/ControlGastos.Api/ControlGastos.Api.csproj src/ControlGastos.Api/
RUN dotnet restore src/ControlGastos.Api/ControlGastos.Api.csproj
COPY src/ src/
RUN dotnet publish src/ControlGastos.Api/ControlGastos.Api.csproj -c Release --no-restore -o /app

# Stage 3: the image that runs. Only the runtime, the published API and the web files.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /app ./
COPY --from=web /web/dist ./wwwroot
# Non-root user provided by the .NET images. The API listens on port 8080.
USER $APP_UID
ENTRYPOINT ["dotnet", "ControlGastos.Api.dll"]
