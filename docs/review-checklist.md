# Code review checklist

Every PR needs **1 approval** and **at least one specific line comment** before merge.
Review within 24 hours. Use "Request changes" with a reason if something must be fixed.

## 1. Does it do what the issue asks?
- [ ] The PR description says `Closes #N` and the change matches that issue
- [ ] Nothing unrelated is mixed in

## 2. Does it work?
- [ ] CI is green (build, tests, secret scan)
- [ ] I pulled the branch and ran it: `dotnet build`, `dotnet test`, or `docker compose up --build`
- [ ] Error cases are handled (bad input returns 400, missing item returns 404)

## 3. Is it safe?
- [ ] No passwords, tokens, keys or `.env` file
- [ ] Containers run as a non-root user
- [ ] Only the ports we need are published

## 4. Is it readable?
- [ ] Names say what things do
- [ ] Comments explain *why*, not *what*
- [ ] Same style as the rest of the project

## How to leave a line comment
**Files changed** tab → hover a line → click the blue **+** → write the comment → **Start a review** →
when done, **Review changes** → **Approve** or **Request changes** → **Submit review**.

Good comment: *"This returns 500 when the warehouse id does not exist. Can we return 400 like `/api/orders` does?"*
Bad comment: *"LGTM"*
