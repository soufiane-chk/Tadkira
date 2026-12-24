# Compilation dans un conteneur .NET 8, sans SDK installé sur le PC.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Billetterie.Web/Billetterie.Web.csproj Billetterie.Web/
RUN dotnet restore Billetterie.Web/Billetterie.Web.csproj --source https://api.nuget.org/v3/index.json
COPY Billetterie.Web/ Billetterie.Web/
RUN dotnet publish Billetterie.Web/Billetterie.Web.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Image finale : uniquement le runtime ASP.NET Core et les fichiers publiés.
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
USER root
RUN apt-get update && apt-get install -y --no-install-recommends tzdata fontconfig fonts-dejavu-core && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /app/wwwroot/uploads /home/app/.aspnet/DataProtection-Keys && chown -R app:app /app/wwwroot/uploads /home/app/.aspnet
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Billetterie.Web.dll"]
