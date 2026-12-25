FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Restore first, so packages are only downloaded again when the project file changes.
COPY global.json ./
COPY src/PayLedger.Api/PayLedger.Api.csproj src/PayLedger.Api/
RUN dotnet restore src/PayLedger.Api/PayLedger.Api.csproj

COPY src/PayLedger.Api/ src/PayLedger.Api/
RUN dotnet publish src/PayLedger.Api/PayLedger.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "PayLedger.Api.dll"]
