FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY HeistLog.Api/HeistLog.Api.csproj HeistLog.Api/
COPY HeistLog.Application/HeistLog.Application.csproj HeistLog.Application/
COPY HeistLog.Infrastructure/HeistLog.Infrastructure.csproj HeistLog.Infrastructure/
COPY HeistLog.Tests/HeistLog.Tests.csproj HeistLog.Tests/
RUN dotnet restore HeistLog.Api/HeistLog.Api.csproj

COPY . .
RUN dotnet publish HeistLog.Api/HeistLog.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app/publish .
# Run as the image's unprivileged "app" user.
USER $APP_UID
ENTRYPOINT ["dotnet", "HeistLog.Api.dll"]
