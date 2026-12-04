# Estágio 1: Build e Publish
FROM mcr.microsoft.com/dotnet/sdk:11.0-alpine AS build
WORKDIR /src

# Copia apenas o .csproj primeiro para aproveitar o cache de camadas do Docker no restore
COPY src/SqliteOutbox.Worker/SqliteOutbox.Worker.csproj src/SqliteOutbox.Worker/
RUN dotnet restore src/SqliteOutbox.Worker/SqliteOutbox.Worker.csproj

# Copia o restante do código-fonte e publica em Release
COPY src/SqliteOutbox.Worker/ src/SqliteOutbox.Worker/
RUN dotnet publish src/SqliteOutbox.Worker/SqliteOutbox.Worker.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Estágio 2: Runtime leve
FROM mcr.microsoft.com/dotnet/runtime:11.0-alpine AS final
WORKDIR /app

# Cria a pasta de dados do SQLite e ajusta a propriedade para o usuário não-root padrão ($APP_UID)
RUN mkdir -p /app/data && chown -R $APP_UID:$APP_UID /app/data

COPY --from=build /app/publish .

# Roda o container com usuário não-root por segurança
USER $APP_UID

# Declara o volume onde ficarão outbox.db, outbox.db-wal e outbox.db-shm
VOLUME ["/app/data"]

ENTRYPOINT ["dotnet", "SqliteOutbox.Worker.dll"]
