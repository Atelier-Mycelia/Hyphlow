---
name: hyphlow-commit
description: Write and make a git commit in the Hyphlow repo in the maintainer's own style, with pre-commit checks for Unity .meta files and generated files. Use whenever the user asks to commit, write a commit message, "commit this", or stage and commit work in Hyphlow. Do not use for pushing or opening PRs.
---

# Commit in the Hyphlow repo

Commit only when the user asks. Use the repo's own message shape, because the maintainer writes them this way and wants them to stay consistent.

## Pre-commit checks

1. `git status` and `git diff --stat`. Know what is going in.
2. **`.meta` files.** Every new `.cs`, asset or folder under `Assets/` needs its `.meta` committed, and a deleted file's `.meta` should be deleted with it. A new file with no `.meta` means Unity hasn't seen it yet: tell the user rather than inventing one. Never hand-write GUIDs.
3. **Generated files.** Don't stage root `*.csproj`, `*.sln*`, `Library`, `Temp`, `Logs`, `obj`.
4. **Stray test damage.** If a `.unity` scene or sample asset changed and the work didn't intend that, stop and ask (see `hyphlow-run-tests`).
5. **Secrets.** Don't commit `.claude/settings.local.json` or anything that looks like a credential.
6. Stage specific paths, not `git add -A`, when unrelated changes are mixed in.

## Message shape

Read `git log -5 --format=%B` first and match it. The pattern:

```
Topic | Topic | Tests

New
- Short bullet of what a user or developer can now do

Changes
- What behaves differently

Bugs Fixed
- Plain description of the symptom
  - Cause: what actually went wrong, in simple terms
  - Fix: what changed

Tests
- FixtureName: what it now checks

<attribution line>
```

- **Title**: 2–4 topics separated by ` | `, ending in `Tests` when tests were added. Title Case.
- **Essentials only.** No file lists, no deep implementation detail. A reader should learn what changed and, for bugs, why it happened.
- **Bugfixes**: always the cause and the fix, in plain words ("Turns out...", "the label was written with only handlers in mind").
- Skip any section that has nothing in it. Wrap around 72 columns.
- Don't mention the AI in the body. Finish with the attribution line the session's system reminder specifies, and use that exact line, since the model name changes between sessions.

## Making the commit

Use a heredoc so the multi-line message keeps its shape. If a hook fails, fix the cause and make a new commit. Don't use `--no-verify` or amend unless asked. Don't push.
