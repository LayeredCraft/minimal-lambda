# Drop .NET 8 and .NET 9 support

Status: In progress

Branch: `build/drop-net8-net9`

Date: 2026-12-04

## Goal

Raise the minimum supported target framework to `net10.0`.
Remove `net8.0` and `net9.0` from build assets, test runs, tooling, templates, examples, and docs.
Support `net10.0` and `net11.0` only.

The production code has no `#if NET8_0` or `#if NET9_0` branches.
The work is mostly build graph, test matrix, packaging, and documentation cleanup.

## Target frameworks after the change

| Project group                    | Current targets               | New targets     |
| -------------------------------- | ----------------------------- | --------------- |
| `MinimalLambda`                  | net8.0;net9.0;net10.0;net11.0 | net10.0;net11.0 |
| `MinimalLambda.Abstractions`     | net8.0;net9.0;net10.0;net11.0 | net10.0;net11.0 |
| `MinimalLambda.EventProcessing`  | net8.0;net9.0;net10.0;net11.0 | net10.0;net11.0 |
| `MinimalLambda.Testing`          | net8.0;net9.0;net10.0;net11.0 | net10.0;net11.0 |
| `MinimalLambda.OpenTelemetry`    | net9.0;net10.0;net11.0        | net10.0;net11.0 |
| 9 envelope projects              | net8.0;net9.0;net10.0         | net10.0;net11.0 |
| `MinimalLambda.DurableExecution` | net10.0                       | net10.0         |
| `MinimalLambda.SourceGenerators` | netstandard2.0                | netstandard2.0  |
| Template and example apps        | net8.0 or net9.0              | net10.0         |
| Library and fixture tests        | 4 target frameworks           | net10.0;net11.0 |
| Source generator tests           | 4 target frameworks           | net10.0;net11.0 |
| Event compatibility consumer     | 4 target frameworks           | net10.0;net11.0 |

`MinimalLambda.DurableExecution` stays on `net10.0` because the upstream AWS durable package
ships only a `net10.0` asset.
`MinimalLambda.SourceGenerators` stays on `netstandard2.0` because Roslyn analyzers must load in
older compilers.

`net10.0` is the default for templates and examples. It is the current LTS target and it has a
managed AWS Lambda runtime (`dotnet10`). `net11.0` remains available for consumers that want the
newest runtime.

## Why this is safe and useful

- The build and test matrix falls from four target frameworks to two.
- Four duplicate `AD0001` linker-analyzer suppressions for .NET 9 can be deleted.
- The .NET 8 and .NET 9 package version groups in `Directory.Packages.props` can be deleted.
- `Basic.Reference.Assemblies.Net80` and `Basic.Reference.Assemblies.Net90` can be deleted.
- The conditional reference selection in `GeneratorTestHelpers` becomes a two-branch selection.
- `mise` installs two SDKs instead of four.
- CI, package validation, and release scripts become smaller.
- Templates, examples, docs, and skills stop advertising unsupported targets.

No runtime feature is lost. Code that already compiles for `net10.0` or `net11.0` does not depend
on the removed targets.

## Breaking change and versioning

Dropping a target framework is a breaking change for NuGet consumers.
A project that targets `net8.0` or `net9.0` cannot restore a package that has only `net10.0` assets.

Recommended release:

- Publish the change as a major version (`3.0.0`).
- Keep the `2.x` line available for critical fixes if users must stay on .NET 8 or .NET 9.
- Add a migration page that says: upgrade the application to `net10.0` or `net11.0` before you
  upgrade MinimalLambda.
- Put the breaking change in the release notes and the pull request title (`build!` or a
  `BREAKING CHANGE:` footer).

## Current inventory

### Build configuration

- `Directory.Build.props`: the AOT compatibility condition references `net8.0`.
- `Directory.Packages.props`: `net8.0` and `net9.0` package groups exist.
- `Directory.Packages.props`: `Basic.Reference.Assemblies.Net80` and `Net90` exist.
- `global.json`: already selects the .NET 11 SDK. No change.
- `mise.toml` and `mise.lock`: install .NET 8, 9, 10, and 11.
- `tasks/BuildTasks.yml`: no .NET 8 or .NET 9 dependency. No change.

### Project files

38 project files contain `net8.0` or `net9.0`:

- 5 core library projects.
- 9 envelope projects.
- 11 test projects.
- 7 example projects.
- 1 template package project.
- 4 template content projects.
- 1 package compatibility consumer.

### Code

- `tests/MinimalLambda.SourceGenerators.UnitTests/GeneratorTestHelpers.cs` selects
  `Net110`, `Net100`, `Net90`, or `Net80` references at compile time.
- No production code has a `NET8_0` or `NET9_0` conditional branch.

### Tests and package validation

- `scripts/test-package-compatibility.sh` expects four target frameworks in package archives and
  nuspec dependency groups.
- The same script builds the event consumer for `net8.0`, `net9.0`, and `net11.0`.
- `tests/package-compatibility/EventProcessorConsumer` targets four frameworks.

### Examples and templates

- Six examples target `net8.0`. The OpenTelemetry example targets `net9.0`.
- `examples/MinimalLambda.Example.EventProcessor/aws-lambda-tools-defaults.json` uses
  `dotnet8`.
- `mlambda` and `mlambda-aot` templates target `net8.0` and use the `dotnet8` managed runtime.
- The template test projects target `net8.0`.

### Documentation and skills

- `docs/getting-started/index.md`: says .NET 8 SDK or later.
- `docs/getting-started/first-lambda.md`: says .NET 8 SDK.
- `docs/getting-started/installation.md`: lists four package assets, uses `net8.0` in examples,
  and says .NET 8.0 or later in troubleshooting.
- `docs/guides/configuration.md`: uses a `net8.0` publish path.
- `docs/guides/handler-registration.md`: says keyed services require .NET 8+.
- `docs/guides/lifecycle-management.md`: uses `AWS_Lambda_dotnet8` as an example runtime ID.
- `CONTRIBUTING.md`: lists .NET 8 and .NET 9 as supported, and installs their SDKs.
- `skills/minimal-lambda/references/client-project-setup.md`: uses `net8.0`.
- `skills/minimal-lambda/references/repo-workflow.md`: says libraries target .NET 8, 9, 10, and 11.
- `examples/MinimalLambda.Example.EventProcessor/README.md`: requires the .NET 8 runtime.

## Execution plan

### Phase 1: Build graph

01. Change the shared libraries to `net10.0;net11.0`.
02. Change the envelope projects to `net10.0;net11.0`.
03. Change the test projects and test fixture projects to `net10.0;net11.0`.
04. Keep `MinimalLambda.DurableExecution` on `net10.0`.
05. Keep `MinimalLambda.SourceGenerators` on `netstandard2.0`.
06. Remove the `net8.0` and `net9.0` package groups from `Directory.Packages.props`.
07. Remove the `Basic.Reference.Assemblies.Net80` and `Net90` package versions and references.
08. Change the AOT compatibility condition in `Directory.Build.props` from `net8.0` to
    `net10.0`.
09. Delete the four `AD0001` suppression blocks for .NET 9.
10. Run `dotnet restore` and fix any restore or asset-selection error.

Checkpoint: the solution restores and builds for `net10.0` and `net11.0`.

### Phase 2: Code and tests

1. Replace the reference selection in `GeneratorTestHelpers.cs` with `Net110` for
   `NET11_0_OR_GREATER` and `Net100` otherwise.
2. Update the package compatibility consumer target frameworks.
3. Update `scripts/test-package-compatibility.sh`:
   - expected library assets become `net10.0` and `net11.0`.
   - expected dependency groups become `net10.0` and `net11.0`.
   - the event consumer build loop becomes `net10.0` and `net11.0`.
4. Run the unit tests for both target frameworks.

Checkpoint: tests pass on `net10.0` and `net11.0`, including the Runtime Async run.

### Phase 3: Examples and templates

1. Change the seven example projects to `net10.0`.
2. Change template content projects to `net10.0`.
3. Change `aws-lambda-tools-defaults.json` files from `dotnet8` to `dotnet10`.
4. Change the template package project to `net10.0`.
5. Build every example and generate both templates in a temporary directory.

Checkpoint: generated `mlambda` and `mlambda-aot` projects build.

### Phase 4: Documentation and skills

1. Update prerequisites to .NET 10 or later as the target runtime.
   Keep the .NET 11 SDK requirement for source generators and interceptors.
2. Update the package asset statement to `net10.0` and `net11.0`.
3. Replace `net8.0` paths and target framework examples with `net10.0`.
4. Update the supported framework table in `CONTRIBUTING.md`.
5. Remove the .NET 8 and .NET 9 SDK steps from setup instructions.
6. Update both affected skill references.
7. Add a migration note for consumers on .NET 8 or .NET 9.

Checkpoint: no user-facing document advertises .NET 8 or .NET 9 as supported.

### Phase 5: Tooling

1. Change `mise.toml` .NET tools to `["{{ read_json(path='global.json')['sdk']['version'] }}", "10"]`.
2. Regenerate `mise.lock`.
3. Update `CONTRIBUTING.md` setup text.
4. Check `.github/workflows` for stale matrix entries. The current workflows install only the
   .NET 11 SDK, so no matrix change is expected.

Checkpoint: `mise install` and `task test:all` pass in a clean environment.

### Phase 6: Validation and release preparation

1. Run the full build with warnings as errors.
2. Run the unit tests on `net10.0` and `net11.0`.
3. Run the Runtime Async test pass.
4. Run `task build:aot-check`.
5. Run `task build:package-compat`.
6. Pack the solution and inspect `lib/` folders and nuspec dependency groups.
7. Run formatting and confirm no diff.
8. Draft the major-version release note and the migration note.

## Simplification targets

These are the concrete removals this change enables:

- 3 copied `AD0001` suppression blocks.
- 2 target-framework package groups in central package management.
- 2 `Basic.Reference.Assemblies` packages and their references.
- 1 conditional branch in the generator test helper.
- 2 SDK installations in `mise`.
- 2 target frameworks in every multi-target build and test run.
- Stale target framework guidance in docs, skills, templates, and examples.

Optional follow-up, not required for this change: centralize the common
`net10.0;net11.0` value in `Directory.Build.props`.
Do not do it now. It couples projects that need different targets and adds indirection for a
small amount of duplication.

## Acceptance criteria

- All packages except Durable Execution, source generators, and templates expose only
  `net10.0` and `net11.0` assets.
- Durable Execution continues to expose only `net10.0`.
- Source generators continue to expose only `netstandard2.0`.
- No tracked source, build, test, template, example, or documentation file references
  `net8.0` or `net9.0` as a supported target.
  Historical release notes and the migration page may mention them.
- `mise` installs only the .NET 10 and .NET 11 SDKs.
- The package compatibility script validates the new target sets.
- CI passes build, tests, Runtime Async tests, AOT validation, package validation, and formatting.
- The release notes declare a breaking change.

## Risks and mitigations

| Risk                                                | Mitigation                                                     |
| --------------------------------------------------- | -------------------------------------------------------------- |
| Consumers on .NET 8 or .NET 9 cannot upgrade        | Major version, migration page, keep 2.x for critical fixes     |
| NuGet selects a `net10.0` asset for a `net11.0` app | Ship `net11.0` assets for core libraries and test both targets |
| Envelope projects currently lack a `net11.0` asset  | Add `net11.0` in Phase 1 and validate with the AOT app         |
| Durable Execution cannot add `net11.0`              | Keep `net10.0` only and document the upstream constraint       |
| Test helper uses the wrong reference assembly       | Keep `Net110` and `Net100` only; remove the unused branches    |
| SDK installation changes break local setup          | Regenerate `mise.lock` and validate in a clean checkout        |

## Implementation status

The branch contains the full change.

Completed validation:

- `dotnet restore MinimalLambda.sln` succeeds.
- `dotnet build MinimalLambda.sln -c Release /p:TreatWarningsAsErrors=true` succeeds with zero
  warnings.
- All test assemblies pass on `net10.0` and `net11.0`.
- The `net11.0` Runtime Async build and test pass.
- `task build:aot-check` passes for `net10.0`, `net11.0`, and `net11.0` Runtime Async.
- `task build:package-compat` passes with the new package assets and dependency groups.
- Both generated templates build with the local package feed.
- `task local:docs:build` reports no issues.

## Resolved decisions

1. The next release is a major version: `3.0.0`.
2. Envelope packages ship `net10.0` and `net11.0` assets.
3. Templates default to `net10.0` because it is the current LTS target and has a managed Lambda
   runtime.
