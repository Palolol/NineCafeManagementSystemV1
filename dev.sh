#!/usr/bin/env bash
set -e
cd "$(dirname "$0")"
[ -s "$HOME/.nvm/nvm.sh" ] && . "$HOME/.nvm/nvm.sh"
export PATH="$PATH:$HOME/.dotnet/tools"
trap 'kill 0' INT TERM EXIT

# Build backend once before launching
dotnet build backend/NineCafeWebApi/NineCafeWebApi.csproj

# Ensure SQL Server (NineCafeWebDb) is ready and all EF Core migrations are applied
if dotnet ef --version >/dev/null 2>&1; then
  echo "Applying EF Core migrations to NineCafeWebDb..."
  for attempt in 1 2 3 4 5; do
    if (cd backend/NineCafeWebApi && dotnet ef database update --no-build); then
      break
    fi
    if [ "$attempt" -eq 5 ]; then
      echo "ERROR: Failed to apply EF Core migrations after 5 attempts. Check SQL Server (db:1433) and ConnectionStrings__DefaultConnection."
      exit 1
    fi
    echo "Database not ready yet (attempt $attempt/5); retrying in 3s..."
    sleep 3
  done
else
  echo "[dev.sh] Warning: dotnet-ef not found; skipping automatic migrations."
fi

(cd backend/NineCafeWebApi && ASPNETCORE_ENVIRONMENT=Development \
  dotnet run --no-build --no-launch-profile --urls "http://0.0.0.0:5275") &

(cd frontend && npm run dev) &

wait
