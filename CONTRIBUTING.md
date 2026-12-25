# Git Workflow

Each project has its own repository and follows these rules.

## 1. Branches

`main` always works. Nobody commits to it directly after the first setup commit. Each task gets a short-lived branch, which is deleted after merging.

Format: `type/issue-number-short-name`

| Type | Use for | Example |
|---|---|---|
| `feature/` | New behaviour | `feature/5-transfers` |
| `fix/` | Bug fixes | `fix/20-statement-running-balance` |
| `chore/` | Setup and tooling | `chore/1-project-setup` |
| `docs/` | Documentation only | `docs/13-readme-and-demo` |
| `test/` | Tests only | `test/6-concurrency-proof` |

## 2. Commits

Format: `type(area): what this commit does`

- Types: `feat`, `fix`, `test`, `docs`, `refactor`, `chore`, `ci`, `perf`
- Areas: `api`, `db`, `accounts`, `ledger`, `transfers`, `idempotency`, `audit`, `reconcile`, `loadtest`, `ci`, `docs`
- Start with a lowercase verb: "add", not "added" or "adds"
- Keep the first line under 72 characters, with no full stop
- One logical change per commit, and it must build
- If the reason is not obvious, explain why in the body

| Good | Avoid |
|---|---|
| `feat(transfers): lock both accounts lowest id first` | `update code` |
| `fix(ledger): reject entries that do not sum to zero` | `bug fixed` |
| `test(idempotency): send 20 copies of one transfer at once` | `final changes 2` |

## 3. Before every commit

1. `dotnet build` has no errors
2. `dotnet test` passes
3. `git status` lists only the files you expect
4. `git diff --staged` has been read
5. No passwords, keys or connection strings are included

## 4. Pull requests

The title uses the commit format. The description uses this template:

```markdown
## What
One or two sentences on what changed.

## Why
The problem this solves.

## How it was tested
- [ ] Automated tests pass
- [ ] Run locally

Closes #ISSUE
```

Read the Files changed tab before merging. Choose **Create a merge commit**, so the branch and its commits stay visible in the history. Then delete the branch.

## 5. Issues and board

- One issue per task, all created before work starts
- Labels: `feature`, `bug`, `docs`, `infra`, `test`
- Each issue belongs to a release milestone, such as `v0.1.0`
- Board columns: Backlog, Next, In progress, In review, Done

## 6. Releases

- One release when its milestone is complete, tagged on `main`
- Tags: `v0.1.0`, `v0.2.0`, `v0.3.0`, then `v1.0.0`
- Release notes: Added, Changed, Fixed, Known issues

## 7. If something goes wrong

| Problem | Command |
|---|---|
| Wrong message on the last commit, not pushed | `git commit --amend -m "new message"` |
| Staged the wrong file | `git restore --staged path/to/file` |
| Undo the last commit but keep the work, not pushed | `git reset --soft HEAD~1` |
| Undo a commit already pushed | `git revert COMMIT_ID` |

Never force-push to `main`. If a password or key is ever pushed, replace it immediately, because deleting the commit does not make it safe.
