# syntax=docker/dockerfile:1.7
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props AirtimeVending.slnx ./
COPY src/AirtimeVending.Api/AirtimeVending.Api.csproj src/AirtimeVending.Api/
COPY tests/AirtimeVending.Tests/AirtimeVending.Tests.csproj tests/AirtimeVending.Tests/
RUN dotnet restore AirtimeVending.slnx

COPY . .
RUN dotnet publish src/AirtimeVending.Api/AirtimeVending.Api.csproj \
    -c Release \
    --no-restore \
    -o /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
RUN apk add --no-cache krb5-libs
WORKDIR /app
COPY --from=build --chown=app:app /app/publish .

ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_EnableDiagnostics=0
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "AirtimeVending.Api.dll"]
