FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY src/Matchmaking.Domain/*.csproj src/Matchmaking.Domain/
COPY src/Matchmaking.Application/*.csproj src/Matchmaking.Application/
COPY src/Matchmaking.Infrastructure/*.csproj src/Matchmaking.Infrastructure/
COPY src/Matchmaking.Api/*.csproj src/Matchmaking.Api/
RUN dotnet restore src/Matchmaking.Api/Matchmaking.Api.csproj

COPY src/ src/
RUN dotnet publish src/Matchmaking.Api/Matchmaking.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Matchmaking.Api.dll"]