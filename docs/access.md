# Access control

Who can do what in this repository. Reviewed by the Security Champion. Update it whenever access changes.

## GitHub repository `YaqubAliy02/FactLab`

| Person | GitHub | Permission | Why |
|---|---|---|---|
| Yoqubjon Majamolov | @YaqubAliy02 | Owner (admin) | Tech Lead, manages settings and protection |
| Xojiakbar Muxitdinov | @xojiakbarFounder | Write | Product Owner |
| Asilbek Xo'janazarov | @akhujanazarov | Write | QA Lead |
| Fazlidinov Mavlonbek | @Mavlonbek55 | Write | Technical Writer & Security |
| Muhammadjon Xolmirzayev | @MuhammadjonX | Collaborator | Instructor (review and grading) |
| Isfandiyor Madaminov | @isfandiyorTM | Write | Inactive member; access kept. His tasks were covered by the Tech Lead (Yoqubjon). |

## How changes are approved
- `main` is protected: changes only through a pull request with **1 approval**, no bypassing.
- Direct pushes to `main` are rejected (GH006).
- Only the Tech Lead merges after approval.

## Secrets
- Database credentials live in `.env` on each machine. `.env` is in `.gitignore`.
- No passwords, tokens or keys in the repository, in screenshots or in issues.
- CI runs a gitleaks secret scan on every push and PR.
- If a secret is ever committed: rotate it immediately (change the password), then remove it from history.

## Runtime access
- Only nginx (port 80) and cAdvisor (port 8080) are published to the host.
- The API (`app:8080`) and PostgreSQL (`db:5432`) are reachable only inside the Docker network.
- The `app` and `eld-simulator` containers run as the non-root user `app`.
