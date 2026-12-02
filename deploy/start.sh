#!/bin/bash
# Container entry point for the public demo (W-12): Mailpit, the Notification service and the API run side by side.
# If any of the three exits, the container exits too and the platform restarts it.
set -euo pipefail

# Redis: the platform gives host and port; the timeouts are a little longer than local development (ISKELET §5.14).
if [[ -n "${REDIS_HOST:-}" ]]; then
  export ConnectionStrings__Redis="${REDIS_HOST}:${REDIS_PORT:-6379},abortConnect=false,connectTimeout=2000,syncTimeout=2000"
fi

# The platform tells the web service which port to listen on.
export ASPNETCORE_HTTP_PORTS="${PORT:-8080}"

# SMTP and the web UI listen on loopback only: nothing outside this container can read or send mail (ISKELET K-08).
mailpit --smtp 127.0.0.1:1025 --listen 127.0.0.1:8025 --max 500 --smtp-auth-accept-any --smtp-auth-allow-insecure &

# The API and the Notification service migrate different schemas (public, notifications), so they start together.
(cd /app/notifications && exec dotnet EventTicketing.Notifications.dll) &
(cd /app/api && exec dotnet EventTicketing.Api.dll) &

# Shutdown from the platform (SIGTERM) reaches every process, so the API and the worker stop gracefully.
trap 'kill -TERM $(jobs -p) 2>/dev/null; wait; exit 0' TERM INT

wait -n
exit 1
