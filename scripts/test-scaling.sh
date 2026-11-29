#!/usr/bin/env bash
# Scaling test: run 3 copies of the app behind Nginx and show that requests
# are spread across them. Run from the repository root:   bash scripts/test-scaling.sh
set -euo pipefail

echo "== Scaling the app service to 3 replicas"
docker compose up -d --scale app=3

echo "== Waiting for the replicas to become healthy"
for i in $(seq 1 30); do
  healthy=$(docker compose ps app --format '{{.Health}}' | grep -c healthy || true)
  [ "$healthy" -ge 3 ] && break
  sleep 2
done
docker compose ps app

echo "== 30 requests to http://localhost/health: which container answered?"
for i in $(seq 1 30); do
  curl -s -w '\n' http://localhost/health | sed -E 's/.*"host":"([^"]+)".*/\1/'
done | sort | uniq -c

echo
echo "== Expected: 3 different container IDs, each with about 10 requests."
echo "== Scale back down with:  docker compose up -d --scale app=1"
