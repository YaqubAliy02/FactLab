# FactLab Fleet: live ELD tracking for logistics

Unit 4 DevOps mid-term project · PDP University · Team **FactLab**

A logistics platform for trucking in Uzbekistan. Trucks carry an **ELD** (Electronic Logging Device)
that sends GPS position and the driver's duty status every few seconds. The dashboard shows every truck
live on a map, the driver's daily log, and **hours-of-service** warnings.
Orders, warehouses and shipments are managed through a REST API.

> We do not have real trucks, so an **ELD simulator** container plays the role of 6 truck devices
> driving real Uzbek highways (Tashkent–Samarkand, Samarkand–Bukhara, Fergana Valley, …), 60× faster
> than real time.

## Architecture

```
                    ┌──────────────────────── docker compose ────────────────────────┐
 Browser ──:80──▶   │  nginx  ──round robin──▶  app (ASP.NET Core 8) ×1..N  ──▶  db   │
                    │    ▲                       │  REST API + map dashboard     (Postgres 16,
                    │    │                       │                                named volume)
                    │  eld-simulator ── POST /api/eld/pings (every 2 s per truck)     │
                    │                                                                 │
 Browser ──:8080──▶ │  cadvisor (container CPU / memory / network metrics)            │
                    └─────────────────────────────────────────────────────────────────┘
```

| Service | Image / build | Purpose |
|---|---|---|
| `app` | `src/FactLab.Api` (multi-stage .NET 8, non-root) | REST API, map dashboard, health checks |
| `eld-simulator` | `src/FactLab.EldSimulator` (multi-stage .NET 8, non-root) | Simulates 6 trucks' ELD devices |
| `db` | `postgres:16-alpine` | Data, stored in the `pgdata` named volume |
| `nginx` | `nginx:1.27-alpine` | Reverse proxy and load balancer on port 80 |
| `cadvisor` | `gcr.io/cadvisor/cadvisor` | Container monitoring on port 8080 |

## Run it (one command)

Requirements: Docker Desktop (or Docker Engine + Compose plugin) and Git.

```bash
git clone https://github.com/YaqubAliy02/FactLab.git
cd FactLab
cp .env.example .env          # then change POSTGRES_PASSWORD in .env
docker compose up --build -d
```

| Open | What you see |
|---|---|
| http://localhost | Live map dashboard |
| http://localhost/swagger | API documentation (try every endpoint) |
| http://localhost/health | `{"status":"ok","database":"up","host":"<container id>"}` |
| http://localhost:8080 | cAdvisor container metrics |

Stop: `docker compose down` · Stop and delete the data: `docker compose down -v`

## Demo script (for the presentation)

1. **Everything runs:** `docker compose ps`: all services `Up`, `app` is `healthy`.
2. **Live map:** open http://localhost, click a truck to see its driver log and HOS bars.
   Truck #6's driver skips breaks, so after a few minutes it shows a red ⚠ violation.
3. **Scaling:** `bash scripts/test-scaling.sh`: 3 app replicas, requests spread across all 3
   (watch "Served by container" in the dashboard footer change).
4. **Database outage:** `bash scripts/test-db-outage.sh`: the DB stops, the API answers 503 and
   the map shows a red banner; the DB starts again, the app recovers by itself, and no data is lost.
5. **Monitoring:** http://localhost:8080 shows CPU and memory for each container.
6. **Logs:** `docker compose logs -f app eld-simulator`.

## API overview

| Method | Path | Description |
|---|---|---|
| GET | `/health`, `/health/live` | Readiness (checks DB) and liveness |
| GET | `/api/trucks`, `/api/drivers` | Fleet |
| GET | `/api/trucks/positions` | Latest position + HOS summary of every truck |
| GET | `/api/trucks/{id}/track` | Recent GPS trail |
| GET | `/api/drivers/{id}/logs`, `/api/drivers/{id}/hos` | Driver duty log, hours-of-service |
| POST | `/api/eld/pings` | ELD device ingest |
| GET/POST | `/api/warehouses` | Warehouses |
| GET/POST | `/api/orders`, `POST /api/orders/{id}/cancel` | Orders |
| GET/POST | `/api/shipments`, `POST …/{id}/start`, `POST …/{id}/deliver`, `GET …/{id}/events` | Shipments and tracking |

## Development without Docker

```bash
dotnet build          # builds everything
dotnet test           # 17 unit tests (HOS rules, route math, simulator)
```

## Security

- Secrets live only in `.env`, which is in `.gitignore`. Only `.env.example` is committed.
- Both app containers run as the non-root `app` user.
- Only ports 80 (nginx) and 8080 (cAdvisor) are published. The API and database are internal.
- Secret scan: CI runs gitleaks on every push. Locally:
  `docker run --rm -v "$PWD:/repo" zricethezav/gitleaks:latest detect --source /repo -v`

## Team

| Role | Person |
|---|---|
| Tech Lead + DevOps | Yoqubjon Majamolov (@YaqubAliy02) |
| Product Owner / Scrum Master | Xojiakbar Muxitdinov (@xojiakbarFounder) |
| QA & Code Review Lead | Asilbek Xo'janazarov (@akhujanazarov) |
| Technical Writer & Security Champion | Fazlidinov Mavlonbek (@Mavlonbek55) |

More: [team charter](docs/team-charter.md) · [access](docs/access.md) · [decisions](docs/decisions.md) ·
[meetings](docs/meetings.md) · [review checklist](docs/review-checklist.md)
