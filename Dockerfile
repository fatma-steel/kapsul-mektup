FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY KapsulMektup.sln .editorconfig ./
COPY src/KapsulMektup/KapsulMektup.csproj src/KapsulMektup/
RUN dotnet restore src/KapsulMektup/KapsulMektup.csproj

COPY src/ src/
RUN dotnet publish src/KapsulMektup/KapsulMektup.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    SQLITE_PATH=/tmp/kapsul.db

COPY --from=build /app .

EXPOSE 8080
USER $APP_UID

ENTRYPOINT ["dotnet", "KapsulMektup.dll"]
