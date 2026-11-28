# syntax=docker/dockerfile:1

# ---- Etapa 1: compilación y publicación ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restaurar primero (capa cacheable): solo los archivos de proyecto.
COPY Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Viamatica.Domain/Viamatica.Domain.csproj src/Viamatica.Domain/
COPY src/Viamatica.Application/Viamatica.Application.csproj src/Viamatica.Application/
COPY src/Viamatica.Infrastructure/Viamatica.Infrastructure.csproj src/Viamatica.Infrastructure/
COPY src/Viamatica.Api/Viamatica.Api.csproj src/Viamatica.Api/
RUN dotnet restore src/Viamatica.Api/Viamatica.Api.csproj

COPY src/ src/
COPY database/ database/
RUN dotnet publish src/Viamatica.Api/Viamatica.Api.csproj -c Release -o /app/publish --no-restore -p:UseAppHost=false

# ---- Etapa 2: runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080 \
    Logging__Directory=/app/logs \
    TZ=America/Guayaquil

# Carpeta de logs de Serilog, escribible por el usuario sin privilegios de la imagen.
RUN mkdir -p /app/logs && chown -R "$APP_UID" /app/logs

COPY --from=build /app/publish .

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Viamatica.Api.dll"]
