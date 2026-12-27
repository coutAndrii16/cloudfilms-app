# Dockerfile для CloudFilms.Api (контекст збірки — корінь репозиторію)
# Базові образи зафіксовані точно: SDK 10.0.404, ASP.NET runtime 10.0.15.
FROM mcr.microsoft.com/dotnet/sdk:10.0.404-noble AS build
WORKDIR /src

# Копіюємо лише файли проєктів і lock-файли для кешування відновлення
COPY Directory.Build.props Directory.Packages.props global.json ./
COPY src/CloudFilms.Domain/CloudFilms.Domain.csproj src/CloudFilms.Domain/packages.lock.json src/CloudFilms.Domain/
COPY src/CloudFilms.Application/CloudFilms.Application.csproj src/CloudFilms.Application/packages.lock.json src/CloudFilms.Application/
COPY src/CloudFilms.Infrastructure/CloudFilms.Infrastructure.csproj src/CloudFilms.Infrastructure/packages.lock.json src/CloudFilms.Infrastructure/
COPY src/CloudFilms.Api/CloudFilms.Api.csproj src/CloudFilms.Api/packages.lock.json src/CloudFilms.Api/
RUN dotnet restore src/CloudFilms.Api/CloudFilms.Api.csproj --locked-mode

COPY src/ src/
RUN dotnet publish src/CloudFilms.Api/CloudFilms.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.15-noble AS runtime
WORKDIR /app

# Non-root користувач
RUN useradd --create-home --uid 1001 appuser
USER appuser

COPY --from=build --chown=appuser:appuser /app/publish ./
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "CloudFilms.Api.dll"]
