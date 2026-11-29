# ---------- Stage 1: build (has the full .NET SDK, about 800 MB) ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy only the project file first and restore NuGet packages.
# Docker caches this layer, so packages are re-downloaded only when the .csproj changes.
COPY FactLab.Api.csproj .
RUN dotnet restore

# Now copy the source code and publish a Release build.
COPY . .
RUN dotnet publish -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- Stage 2: runtime (only the ASP.NET runtime, about 220 MB) ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final

# curl is needed for the HEALTHCHECK below (the base image does not include it).
RUN apt-get update \
 && apt-get install -y --no-install-recommends curl \
 && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080 \
    APP_VERSION=1.0.0
EXPOSE 8080

# Run as the built-in non-root user "app": if the app is ever hacked, the attacker is not root.
USER app

HEALTHCHECK --interval=10s --timeout=3s --start-period=30s --retries=3 \
  CMD curl -fsS http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "FactLab.Api.dll"]
