# syntax=docker/dockerfile:1

# Faza 1 (build): SDK prevodi i objavljuje Host.Api. Ova faza ne ulazi u finalnu sliku.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Prvo samo projektni fajlovi i zajednička podešavanja, pa restore. Dok se oni ne promene,
# Docker ponovo koristi keširan sloj sa preuzetim paketima i ne preuzima ih iznova.
COPY Directory.Build.props Directory.Packages.props ./
COPY --parents **/*.csproj ./
RUN dotnet restore Host.Api/Host.Api.csproj

# Zatim ostatak izvornog koda i objavljivanje u Release režimu.
COPY . .
RUN dotnet publish Host.Api/Host.Api.csproj --configuration Release --no-restore --output /app/publish

# Faza 2 (final): samo ASP.NET runtime i objavljeni binari, bez SDK-a i izvornog koda.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Host.Api.dll"]
