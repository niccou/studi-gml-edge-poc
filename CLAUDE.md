# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Current state

Proof of concept of an offline engine for a truck tablet, in C# / .NET 10. `GmlEdge.slnx` holds:

- `src/GmlEdge.Core`: pure computations, with no console, pause or file path;
- `src/GmlEdge.Cli`: files, display, pauses and exit codes;
- `tests/GmlEdge.Tests`: xUnit, split into `Unit/` and `Acceptance/`.

`data/` holds the reference data of the exam (never edit it) and `data/invalid/` one small file per error case. The rules to follow are in `.specify/memory/constitution.md`; the progress is in `specs/001-edge-engine/tasks.md`.

## Commands

```bash
dotnet format GmlEdge.slnx --verify-no-changes
dotnet build GmlEdge.slnx -c Release -warnaserror
dotnet test GmlEdge.slnx --no-build -c Release
dotnet run --project src/GmlEdge.Cli -c Release -- demo --delay-ms 0
dotnet test GmlEdge.slnx --no-build -c Release --filter "FullyQualifiedName~ZoneReaderTests"   # one class
```

## Environment

- Development runs in a devcontainer (`.devcontainer/`) on the `mcr.microsoft.com/devcontainers/dotnet:2-10.0-noble` image: **.NET SDK 10 GA** (not the RC; the compose file cites decision `research.md R1`). Node LTS, GitHub CLI and Claude Code are added as devcontainer features.
- The container runs as `root`, on rootless Docker on a VPS. Ports are only forwarded through the VS Code SSH tunnel and never exposed publicly. Port **5000** is reserved for the "API orchestrateur" (orchestrator API).
- Volumes that survive rebuilds: the NuGet cache (`/root/.nuget/packages`) and the Claude config (`/root/.claude`).
- `scripts/post-create.sh` runs once at container creation. It installs `uv` and **Spec Kit** (the `specify` CLI, from github/spec-kit), trusts the dotnet dev HTTPS certificate, installs or updates `dotnet-ef` globally, and runs `dotnet restore` when a `*.sln`/`*.slnx` sits at the repo root. Keep the solution file at the root so this step still finds it.
- Secrets (passwords) go in `.env` at the repo root, which docker-compose loads as `env_file`. It is git-ignored; `.env.example` is the committed template, which `post-create.sh` copies to `.env` when it is missing. Add any new variable to `.env.example` (without real values).

## Workflow

- Spec Kit (`specify`) is installed for spec-driven development. Specs and research notes such as `research.md` are expected to drive design decisions, so look for them before making architectural choices.
- C# code, its comments and commits are written in English (constitution). Documentation, pull requests and the comments of scripts and workflows are written in French.
