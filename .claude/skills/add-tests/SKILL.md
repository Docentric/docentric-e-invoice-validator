---
name: add-tests
description: Write xUnit v3 tests for server code in src/Server.Tests, or Playwright BDD scenarios for the web UI in src/WebUI.E2E.Tests. Use when asked to add or extend unit tests or end-to-end tests.
---
For code in `src/WebUI`, add scenarios in `src/WebUI.E2E.Tests` as the section "End-to-end tests" of `AGENTS.md` describes, run `src/webui-e2e-tests.ps1` and fix failures. The rules below apply to server code.

Write tests for the selected code in `src/Server.Tests`, following the "Tests" section of `AGENTS.md`.

- Mirror the source structure and naming (`<Type>Tests`).
- xUnit v3 with `[Fact]` / `[Theory]`, built-in `Assert`, Arrange-Act-Assert.
- Cover normal, edge (empty/invalid input), cancellation and failure cases.
- Test via public APIs only; mock only external dependencies (Java process, file system).
- No loops or conditionals; deterministic and parallel-safe.
- Document every public test class and test method with XML docs (`<summary>`, plus `<param>` for theory and fixture parameters). Apply the `doc-avoid-writing-slop` skill (quick pass) to them.

Run `dotnet test src/Docentric.EInvoice.Validator.slnx` and fix failures.
