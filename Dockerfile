# Backend (ASP.NET Core API) image. The React client is deployed separately as a static site.

# 1) Build stage: has the full .NET SDK, compiles and publishes the API.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Restore first (cached as long as the project files do not change).
COPY HabitTracker.slnx ./
COPY src/HabitTracker.Domain/HabitTracker.Domain.csproj src/HabitTracker.Domain/
COPY src/HabitTracker.Application/HabitTracker.Application.csproj src/HabitTracker.Application/
COPY src/HabitTracker.Persistence/HabitTracker.Persistence.csproj src/HabitTracker.Persistence/
COPY src/HabitTracker.Infrastructure/HabitTracker.Infrastructure.csproj src/HabitTracker.Infrastructure/
COPY src/HabitTracker.Host/HabitTracker.Host.csproj src/HabitTracker.Host/
RUN dotnet restore src/HabitTracker.Host/HabitTracker.Host.csproj

COPY src/ src/
RUN dotnet publish src/HabitTracker.Host/HabitTracker.Host.csproj -c Release -o /app --no-restore

# 2) Runtime stage: only the ASP.NET runtime and the published files (much smaller image).
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Do not run as root.
USER $APP_UID
ENTRYPOINT ["dotnet", "HabitTracker.Host.dll"]
