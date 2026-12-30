#!/usr/bin/env bash
# Starts the backend against a separate measurement database (explorer_perf) on port 5079, so the local
# database explorer stays untouched. The backend creates the database and applies the migrations itself.
# Run from backend/. The log, with every SQL command EF sends, goes to perf-host.log.
ConnectionStrings__Database="Host=localhost;Port=5432;Database=explorer_perf;Username=postgres;Password=admin" \
ASPNETCORE_ENVIRONMENT=Development \
dotnet run --project Host.Api --urls http://localhost:5079 > perf-host.log 2>&1 &
for i in $(seq 1 60); do
  sleep 3
  curl -s -o /dev/null -w "%{http_code}" http://localhost:5079/api/exploration/tours/featured | grep -q 200 && { echo "backend radi"; break; }
done
