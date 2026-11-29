# Team charter: FactLab

## Goal
Deliver a containerised logistics platform with live ELD tracking that any teammate can run with
one command (`docker compose up --build -d`), by the mid-term deadline.

## Roles

| Role | Person | Responsible for |
|---|---|---|
| Tech Lead | Yoqubjon Majamolov | Repo owner, `main` protection, final merges, backend core |
| DevOps / Platform Engineer | Yoqubjon Majamolov | Dockerfiles, Compose, Nginx, cAdvisor, CI |
| Product Owner / Scrum Master | Xojiakbar Muxitdinov | Issues, board, stand-ups, logistics API |
| QA & Code Review Lead | Asilbek Xo'janazarov | Reviews, tests, ELD simulator, scaling and outage tests |
| Technical Writer & Security Champion | Fazlidinov Mavlonbek | README, docs, map dashboard, secret scan |

## How we work (GitHub Flow)
1. Every piece of work starts as a **GitHub issue** with an assignee.
2. One **branch per issue**: `feature/<short-name>`, created from the latest `main`.
3. Small commits with clear messages: *"Add shipments API"*, not *"update"*.
4. Open a **pull request** with `Closes #<issue>` and fill in the template.
5. **1 approval** is required. Nobody merges their own PR without a review. Nobody pushes to `main`.
6. Reviews happen **within 24 hours**, with at least one specific line comment.
7. After merge: delete the branch, `git switch main && git pull`.

## Communication
- Telegram group for quick questions; decisions are written in `docs/decisions.md`.
- Stand-up twice a week (10 minutes), notes in `docs/meetings.md`.
- If you are blocked for more than a day, say so in the stand-up or in Telegram.

## Definition of done
- Code merged to `main` through a reviewed PR
- `dotnet build` and `dotnet test` pass, CI is green
- `docker compose up --build -d` still works
- The author can explain the change

## Signed
- [ ] Yoqubjon Majamolov
- [ ] Xojiakbar Muxitdinov
- [ ] Asilbek Xo'janazarov
- [ ] Fazlidinov Mavlonbek
