# ── Build stage ────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY DeFirdausPortal.csproj ./
RUN dotnet restore DeFirdausPortal.csproj

COPY . .
RUN dotnet publish DeFirdausPortal.csproj -c Release -o /app/publish /p:UseAppHost=false

# ── Runtime stage ──────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Data source + uploads live outside the image so they survive redeploys.
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080

COPY --from=build /app/publish .
RUN mkdir -p /app/wwwroot/uploads/proofs

ENTRYPOINT ["dotnet", "DeFirdausPortal.dll"]
