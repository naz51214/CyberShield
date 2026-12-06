# CyberShield API container. Build from the repository root:
#   docker build -f src/CyberShield.Api/Dockerfile -t cybershield-api .
# Secrets are NOT in the image: pass them as environment variables when the container runs.

# ---- Stage 1: build with the .NET 10 SDK ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project files first, so "restore" is cached when only code changes.
COPY global.json ./
COPY src/CyberShield.Domain/CyberShield.Domain.csproj src/CyberShield.Domain/
COPY src/CyberShield.Application/CyberShield.Application.csproj src/CyberShield.Application/
COPY src/CyberShield.Infrastructure/CyberShield.Infrastructure.csproj src/CyberShield.Infrastructure/
COPY src/CyberShield.Api/CyberShield.Api.csproj src/CyberShield.Api/
RUN dotnet restore src/CyberShield.Api/CyberShield.Api.csproj

# Now the source code of the 4 backend projects (Clean Architecture layers).
COPY src/CyberShield.Domain/ src/CyberShield.Domain/
COPY src/CyberShield.Application/ src/CyberShield.Application/
COPY src/CyberShield.Infrastructure/ src/CyberShield.Infrastructure/
COPY src/CyberShield.Api/ src/CyberShield.Api/
RUN dotnet publish src/CyberShield.Api/CyberShield.Api.csproj -c Release -o /app --no-restore

# ---- Stage 2: small runtime image (no SDK, no source code) ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .

# The API listens on port 8080 inside the container. Runs as the non-root "app" user.
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "CyberShield.Api.dll"]
