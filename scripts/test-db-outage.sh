#!/usr/bin/env bash
# Database outage test: stop PostgreSQL, show the app reports it clearly (503),
# start it again, show the app recovers on its own. Data must survive (named volume).
# Run from the repository root:   bash scripts/test-db-outage.sh
set -euo pipefail

count_pings() {
  docker compose exec -T db sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" -tAc "SELECT count(*) FROM \"LocationPings\";"'
}

echo "== 1. Normal state"
curl -s -w '  HTTP %{http_code}\n' http://localhost/health
echo "Stored ELD pings: $(count_pings)"

echo
echo "== 2. Stopping the database"
docker compose stop db
sleep 3
curl -s -w '  HTTP %{http_code}\n' http://localhost/health || true
curl -s -w '  HTTP %{http_code}\n' http://localhost/api/trucks || true
echo "Expected: /health says database \"down\" (HTTP 503), /api/trucks returns 503 database_unavailable."
echo "The map shows a red banner. The simulator logs failed pings and keeps retrying."

echo
echo "== 3. Starting the database again"
docker compose start db
for i in $(seq 1 30); do
  code=$(curl -s -o /dev/null -w '%{http_code}' http://localhost/health || true)
  [ "$code" = "200" ] && break
  sleep 2
done
curl -s -w '  HTTP %{http_code}\n' http://localhost/health
echo "Stored ELD pings: $(count_pings)   (same or more than before: data survived)"
echo
echo "== Expected: the app recovered without a restart, and no data was lost."
