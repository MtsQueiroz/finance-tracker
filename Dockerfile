FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY src/FinanceTracker.Api/FinanceTracker.Api.csproj src/FinanceTracker.Api/
RUN dotnet restore src/FinanceTracker.Api/FinanceTracker.Api.csproj
COPY src/FinanceTracker.Api/ src/FinanceTracker.Api/
RUN dotnet publish src/FinanceTracker.Api/FinanceTracker.Api.csproj --configuration Release --no-restore --output /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /publish/ .
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "FinanceTracker.Api.dll"]
