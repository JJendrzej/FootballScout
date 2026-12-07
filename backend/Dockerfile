FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ScoutApp.Api/ScoutApp.Api.csproj ScoutApp.Api/
RUN dotnet restore ScoutApp.Api/ScoutApp.Api.csproj
COPY ScoutApp.Api/ ScoutApp.Api/
RUN dotnet publish ScoutApp.Api/ScoutApp.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "ScoutApp.Api.dll"]
