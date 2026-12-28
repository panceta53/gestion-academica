FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Project files first, so that the restored packages stay cached while only the code changes.
COPY global.json Directory.Build.props .editorconfig ./
COPY src/Academic.Domain/Academic.Domain.csproj src/Academic.Domain/
COPY src/Academic.Application/Academic.Application.csproj src/Academic.Application/
COPY src/Academic.Infrastructure/Academic.Infrastructure.csproj src/Academic.Infrastructure/
COPY src/Academic.Api/Academic.Api.csproj src/Academic.Api/
RUN dotnet restore src/Academic.Api/Academic.Api.csproj
COPY src/ src/
RUN dotnet publish src/Academic.Api/Academic.Api.csproj --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
# Without a configured key, a random one is generated on every start: no secret is stored anywhere,
# and the only effect of a restart is that open sessions must sign in again.
ENTRYPOINT ["/bin/sh", "-c", "export Jwt__SigningKey=\"${Jwt__SigningKey:-$(head -c 48 /dev/urandom | base64 -w 0)}\"; exec dotnet Academic.Api.dll"]
