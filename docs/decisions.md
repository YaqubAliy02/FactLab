# Decision log

Short records of important choices: what we decided, and why.

| # | Date | Decision | Why | Alternatives considered |
|---|---|---|---|---|
| 1 | 2026-11 | Topic: **logistics with live ELD tracking** | On the instructor's topic list; a live map makes the DevOps work visible | Ticket booking, hospital |
| 2 | 2026-11 | **.NET 8 / ASP.NET Core** for the API | Team's strongest language; LTS release; small official Docker images | Python Flask, Java Spring (allowed by instructor) |
| 3 | 2026-11 | **PostgreSQL 16** with a named volume | Reliable relational DB; the volume keeps data when containers are recreated | MySQL, SQLite (no network access) |
| 4 | 2026-11 | **Nginx** reverse proxy in front of the app | One public port; load-balances across scaled replicas; the app is never exposed directly | Publishing the app port directly |
| 5 | 2026-11 | **ELD simulator** instead of a real ELD provider | Real ELD APIs (Motive, Samsara) need a company fleet account, certified devices and paid keys | Static fake data (not live) |
| 6 | 2026-11 | Simulator runs **60× faster** than real time | Hours-of-service rules (8 h, 11 h, 14 h) become visible within minutes during a demo | Real time (nothing would change during a demo) |
| 7 | 2026-11 | The map **polls every 3 s** instead of WebSockets | Works with `--scale app=3` without sticky sessions or a Redis backplane | SignalR (needs sticky sessions when scaled) |
| 8 | 2026-11 | Tables created with `EnsureCreated` plus a **PostgreSQL advisory lock** | Simple; the lock stops 3 replicas creating tables at the same time | EF migrations (more moving parts for a mid-term) |
| 9 | 2026-11 | **Multi-stage Dockerfiles**, non-root `app` user | Small images without the SDK; a container break-in does not get root | Single-stage SDK image |
| 10 | 2026-11 | **cAdvisor** for monitoring | Shown in the instructor's reference project; zero configuration | Prometheus + Grafana (more setup) |
| 11 | 2026-11 | Team of 4: the Tech Lead also covers **DevOps** | Two members (Abdulloh, Isfandiyor) became inactive; Mavlonbek joined as Technical Writer | Leaving DevOps unassigned |

## Template
| # | Date | Decision | Why | Alternatives considered |
|---|---|---|---|---|
| 12 | 2026-11 | GitGuardian password placeholder | The POSTGRES_PASSWORD variable is a placeholder loaded from the git-ignored .env file, not a committed secret | Hardcoding a real password |

### Decision #12: GitGuardian password placeholder

Gitleaks full-history scan result: pending verification.