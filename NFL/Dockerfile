
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY NFL.API/NFL.API.csproj NFL.API/
RUN dotnet restore NFL.API/NFL.API.csproj

COPY NFL.API/ NFL.API/

WORKDIR /src/NFL.API
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "NFL.API.dll"]
