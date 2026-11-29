# ---------- Stage 1: build ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY FactLab.EldSimulator.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- Stage 2: runtime ----------
# The simulator is not a web server, so the smaller .NET runtime image is enough (no ASP.NET).
FROM mcr.microsoft.com/dotnet/runtime:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Non-root user, same as the API.
USER app

ENTRYPOINT ["dotnet", "FactLab.EldSimulator.dll"]
