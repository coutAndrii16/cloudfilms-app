# Dockerfile для CloudFilms.Worker (контекст збірки — корінь репозиторію)
FROM mcr.microsoft.com/dotnet/sdk:10.0.404-noble AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props global.json ./
COPY src/CloudFilms.Domain/CloudFilms.Domain.csproj src/CloudFilms.Domain/packages.lock.json src/CloudFilms.Domain/
COPY src/CloudFilms.Application/CloudFilms.Application.csproj src/CloudFilms.Application/packages.lock.json src/CloudFilms.Application/
COPY src/CloudFilms.Infrastructure/CloudFilms.Infrastructure.csproj src/CloudFilms.Infrastructure/packages.lock.json src/CloudFilms.Infrastructure/
COPY src/CloudFilms.Worker/CloudFilms.Worker.csproj src/CloudFilms.Worker/packages.lock.json src/CloudFilms.Worker/
RUN dotnet restore src/CloudFilms.Worker/CloudFilms.Worker.csproj --locked-mode

COPY src/ src/
RUN dotnet publish src/CloudFilms.Worker/CloudFilms.Worker.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.15-noble AS runtime
WORKDIR /app

RUN useradd --create-home --uid 1001 appuser
USER appuser

COPY --from=build --chown=appuser:appuser /app/publish ./
ENTRYPOINT ["dotnet", "CloudFilms.Worker.dll"]
