# AGENTS.md

See `CLAUDE.md` for full project overview, solution structure, architecture, coding standards, and build/test commands.

## Cursor Cloud specific instructions

The Cursor Cloud environment notes (system dependencies, build and test commands, running the app on Linux, Docker/SQL Server/SQLite setup, gRPC, Qodana conventions, bUnit/StubBus patterns, EF Core gotchas, and work-item handling) live in `.cursor/rules/cursor-cloud-environment.mdc`. They are an agent-requested rule to keep always-loaded context small.

**Cloud agents: read `.cursor/rules/cursor-cloud-environment.mdc` before building, testing, running the app, or editing code.** Scope, workflow, and issue-creation guidance is in `.cursor/rules/cloud-agent-instructions.mdc`; solution layout and key paths are in `.cursor/rules/codebase-structure.mdc`.
