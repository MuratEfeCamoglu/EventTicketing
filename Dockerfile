# Image for the public demo (W-12, ISKELET K-10): the API, the Notification service and a private Mailpit run in one
# container, because the hosting plan gives one free web service. They stay separate processes that talk only through
# RabbitMQ and SMTP, exactly as in local development. Local development does not use this file (`dotnet run`).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/EventTicketing.Contracts/EventTicketing.Contracts.csproj src/EventTicketing.Contracts/
COPY src/EventTicketing.Api/EventTicketing.Api.csproj src/EventTicketing.Api/
COPY src/EventTicketing.Notifications/EventTicketing.Notifications.csproj src/EventTicketing.Notifications/
RUN dotnet restore src/EventTicketing.Api/EventTicketing.Api.csproj \
 && dotnet restore src/EventTicketing.Notifications/EventTicketing.Notifications.csproj
COPY src/ src/
RUN dotnet publish src/EventTicketing.Api/EventTicketing.Api.csproj -c Release --no-restore -o /app/api \
 && dotnet publish src/EventTicketing.Notifications/EventTicketing.Notifications.csproj -c Release --no-restore -o /app/notifications

# Same pinned version as compose.yaml; e-mails never leave the container (ISKELET K-08).
FROM axllent/mailpit:v1.31.5 AS mailpit

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/api ./api
COPY --from=build /app/notifications ./notifications
COPY --from=mailpit /mailpit /usr/local/bin/mailpit
COPY deploy/start.sh ./start.sh
ENV ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_ENVIRONMENT=Production \
    DOTNET_gcServer=0 \
    DOTNET_GCConserveMemory=5 \
    Database__MigrateOnStartup=true \
    Smtp__Host=127.0.0.1 \
    Smtp__Port=1025
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["/bin/bash", "/app/start.sh"]
