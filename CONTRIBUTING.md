# Contributing to MinimalLambda

Thank you for your interest in contributing to the MinimalLambda project! This document provides
guidelines and instructions for contributing.

## Table of Contents

<!-- TOC -->

- [Contributing to MinimalLambda](#contributing-to-minimal-lambda)
  - [Table of Contents](#table-of-contents)
  - [Code of Conduct](#code-of-conduct)
  - [Getting Started](#getting-started)
  - [Development Setup](#development-setup)
  - [Code Formatting](#code-formatting)
  - [Making Changes](#making-changes)
  - [Commit Guidelines](#commit-guidelines)
  - [Pull Request Process](#pull-request-process)
  - [Code Style](#code-style)
  - [Testing](#testing)
  - [Documentation](#documentation)
  - [Target Frameworks](#target-frameworks)
  - [Central Package Management](#central-package-management)
  - [CI/CD Integration](#cicd-integration)
  - [Questions or Need Help?](#questions-or-need-help)
  - [License](#license)

<!-- TOC -->

## Code of Conduct

We are committed to providing a welcoming and inclusive environment for all contributors. Please be
respectful and constructive in all interactions.

## Getting Started

1. **Fork the repository** on GitHub
2. **Clone your fork** locally:
   ```bash
   git clone https://github.com/YOUR_USERNAME/minimal-lambda.git
   cd minimal-lambda
   ```
3. **Add the upstream remote**:
   ```bash
   git remote add upstream https://github.com/LayeredCraft/minimal-lambda.git
   ```
4. **Create a feature branch** (see [Branching Strategy](#branching-strategy))

## Development Setup

### Setup with mise

Use mise to set up a local developer workstation or an AI agent's remote development environment.
It installs the project tools and restores development dependencies from one configuration.

Install [mise](https://mise.jdx.dev/getting-started.html), version 2026.11.8 or later, and Git.
Configure Git's `user.name` and `user.email`, then run from the repository root:

```bash
mise trust
mise install
mise run setup
```

Review `mise.toml` before trusting it. The configuration installs the build SDK from `global.json`,
.NET 10 and .NET 11 SDKs for the test runtimes, Node.js, Python, uv, and Task. SDKs share one .NET root so
all test frameworks are available to the .NET 11 host. Tool installation runs sequentially to
avoid concurrent SDK installers writing the same files. Resolved tool versions are recorded in
`mise.lock` for Linux and macOS on x64/arm64, and Windows on x64.

The setup task installs Node dependencies and Husky commit hooks with `npm ci`, restores NuGet
packages and local .NET tools, and restores documentation dependencies from `uv.lock` using the
mise-selected Python. `UV_PYTHON` keeps uv on that interpreter even if an existing environment
uses another Python version. Run setup again after dependency changes.

For remote agents and other non-interactive shells, use `mise exec --` for development commands
without shell activation. CI continues to use the existing GitHub Actions and LayeredCraft DevOps
workflows.

Existing Taskfiles remain the build, test, and formatting commands:

```bash
mise exec -- dotnet build --configuration Release
mise exec -- task test:all
mise exec -- task format
mise exec -- task local:docs:build
```

[Activate mise in your shell](https://mise.jdx.dev/shell-setup.html) to use these commands
without the `mise exec --` prefix. Native AOT publishing still requires the platform's C/C++ build
tools, such as Xcode Command Line Tools on macOS or the compiler/linker prerequisites on Linux.

To refresh locked tool versions after reviewing available updates:

```bash
mise lock --bump --platform linux-x64,linux-arm64,macos-x64,macos-arm64,windows-x64
```

Keep the build SDK version in `global.json`; `mise.toml` reads it directly. Commit `mise.lock`
with tool changes. Put machine-specific overrides in the ignored `mise.local.toml`.

### Manual setup

Without mise, install the stable .NET 11 SDK, the .NET 10 SDK or its runtime, Node.js 24,
Python 3.13, uv, Task, and Git. Then run:

```bash
npm ci
dotnet restore MinimalLambda.sln
dotnet tool restore
uv sync --frozen --python python
dotnet build --configuration Release
task test:all
```

The SDK includes both .NET and ASP.NET Core runtimes. When installing only runtimes, install both
families for both supported target frameworks. Exact SDK and tool versions are listed in `mise.lock`.

## Code Formatting

Code formatting is automated using **CleanupCode** and **CSharpier**, ensuring consistent style
across the project. All PRs are checked for formatting compliance in CI/CD.

### Formatting Tools

The project uses two complementary tools:

1. **CleanupCode**: JetBrains code cleanup tool

- Applies code organization and style rules
- Uses the "Built-in: Full Cleanup" profile configured in `MinimalLambda.sln.DotSettings`
- Handles code structure and consistency

2. **CSharpier**: Opinionated C# code formatter

- Enforces consistent formatting (similar to Prettier for C#)
- Handles spacing, line breaks, and code layout

Tools can be installed using **NuGet**:

```bash
dotnet tool restore
```

### Running Format Commands

With [Task](https://taskfile.dev) installed:

```bash
# Format entire solution (both CleanupCode and CSharpier)
task format

# Run only CleanupCode
task format:cleanupcode

# Run only CSharpier
task format:csharpier
```

Always run `task format` before committing changes. Failing to format code may cause CI/CD checks to
fail, as the GitHub Actions workflow (`pr-quality.yaml`) runs CleanupCode and validates no files were modified.

### IDE Integration

If you're using **JetBrains Rider** or **Visual Studio** with ReSharper:

- The solution includes `MinimalLambda.sln.DotSettings` with formatting rules
- Format on save can be configured in your IDE settings
- This ensures consistency even before running Task commands

## Making Changes

### Branching Strategy

Create branches following this naming convention:

```
feature/#<issue-number>-description     # New features
bug/description                         # Bug fixes (or bug/#<issue-number>-description)
chore/#<issue-number>-description       # Maintenance, tooling, build changes
docs/description                        # Documentation updates
```

**Example**:

```bash
git checkout -b feature/#42-add-custom-serializer
git checkout -b bug/on-shutdown-generator-trying-to-return-void
```

## Commit Guidelines

We follow [Conventional Commits](https://www.conventionalcommits.org/) format:

```
<type>(<optional scope>): <description>

[optional body]

[optional footer(s)]
```

### Commit Types

- **feat**: A new feature (e.g., `feat(source-generators): add OnShutdown support`)
- **fix**: A bug fix (e.g., `fix(#73): update MapHandler source generation`)
- **docs**: Documentation updates (e.g., `docs(openTelemetry): add XML documentation`)
- **refactor**: Code refactoring without feature changes (e.g.,
  `refactor(source-generators): simplify logic`)
- **test**: Adding or updating tests (e.g., `test: add coverage for edge cases`)
- **chore**: Build, CI/CD, tooling, dependencies (e.g., `chore: update build targets`)
- **style**: Code style changes without logic changes (e.g., `style: simplify formatting`)

### Example Commits

```
feat(source-generators): add OnShutdown support for block lambdas and test coverage

Implements support for block lambda syntax in OnShutdown operations.
Includes comprehensive unit test coverage.
```

```
fix(#73): correct MapHandler detection in source generator

The source generator was not correctly identifying MapHandler methods
when using extension method syntax.
```

## Pull Request Process

1. **Ensure your branch is up to date**:

   ```bash
   git fetch upstream
   git rebase upstream/main
   ```

2. **Push to your fork**:

   ```bash
   git push origin your-branch-name
   ```

3. **Create a Pull Request** using the [PR template](/.github/pull_request_template.md):

- **Title must follow Conventional Commits format** (validated by CI)
- Format: `<type>(scope): <description>`
- Valid types: `feat`, `fix`, `docs`, `refactor`, `test`, `chore`, `ci`, `style`
- Reference related issues (e.g., `Closes #42`)
- Complete the PR template checklist
- Request review from maintainers

4. **Respond to feedback**:

- Address review comments promptly
- Push additional commits to the same branch
- Avoid force-pushing after review has started

5. **Merge**:

- Ensure all checks pass (CI/CD, tests, code review)
- Maintainer will merge the PR
- Your branch will be deleted after merge

## Code Style

### C# Conventions

- **Indentation**: 4 spaces
- **File-scoped namespaces**: Use `namespace MinimalLambda;` format
- **Nullable reference types**: Always enabled (`<Nullable>enable</Nullable>`)
- **Modern syntax**: Use records, top-level statements, and nullable annotations where appropriate
- **Line length**: Keep to 100 characters when practical

### XML Documentation

- **Document all public APIs** with XML documentation tags
- **Use only standard C# XML tags**: `<summary>`, `<param>`, `<returns>`, `<exception>`,
  `<remarks>`, `<example>`
- **Do NOT use unsupported tags** like `<strong>`, `<em>`, etc. (Use `<c>` for code/emphasis)
- **Example**:
  ```csharp
  /// <summary>
  /// Creates a new Lambda application builder.
  /// </summary>
  /// <param name="hostBuilder">The underlying host builder.</param>
  /// <returns>A configured <see cref="LambdaApplication"/> instance.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="hostBuilder"/> is null.</exception>
  public static LambdaApplication CreateBuilder(IHostBuilder hostBuilder) { }
  ```

## Testing

### Testing Framework

- **Framework**: xUnit v3
- **Assertions**: AwesomeAssertions (fluent assertions)
- **Mocking**: NSubstitute and AutoFixture
- **Test Location**: `/tests/` directory with project name pattern `*.UnitTests`

### Test Conventions

- **Test class naming**: `[SubjectClass]Test` (e.g., `LambdaApplicationTest`)
- **Test method naming**: Descriptive, following pattern `[Method]_[Condition]_[Expected]`
- **Test organization**: Use Arrange-Act-Assert pattern
- **Mark test subject**: Use `[TestSubject(typeof(...))]` attribute on test class

### Example Test

```csharp
[TestSubject(typeof(LambdaApplication))]
public class LambdaApplicationTest
{
    [Fact]
    public void RunAsync_WhenCalled_InvokesHandler()
    {
        // Arrange
        var mockHost = Substitute.For<IHost>();
        var application = new LambdaApplication(mockHost);

        // Act
        var result = await application.RunAsync();

        // Assert
        result.Should().BeSuccessful();
    }

    [Theory]
    [InlineData(null)]
    public void Constructor_WithNullHost_ThrowsArgumentNullException(IHost host)
    {
        // Act & Assert
        var act = () => new LambdaApplication(host);
        act.Should().Throw<ArgumentNullException>()
            .WithParameter(nameof(host));
    }
}
```

### Running Tests

```bash
# Run all tests
dotnet test

# Run tests for specific project
dotnet test tests/MinimalLambda.UnitTests

# Run with verbose output
dotnet test --verbosity detailed

# Run with coverage (MTP)
dotnet test --coverage --coverage-output-format cobertura
```

### Test Requirements

- **All public methods** should have corresponding unit tests
- **Happy path**: Test expected behavior with valid inputs
- **Error cases**: Test exception handling and validation
- **Edge cases**: Test boundary conditions and special cases
- **Coverage**: Aim for >80% code coverage on new features

## Documentation

### Project Documentation

- Update **README.md** for user-facing changes
- Add/update **XML documentation** for all public APIs
- Create/update docs in **/docs/claude/** for developer guides (if applicable)

### PR Documentation

- Include clear description of what changed and why
- Reference related issues
- Include examples for new features
- Document breaking changes prominently

### Documentation Standards

- **Clear and concise**: Write for developers unfamiliar with the code
- **Examples**: Provide code examples for complex features
- **Links**: Cross-reference related documentation
- **Keep current**: Update docs when implementation changes

## Target Frameworks

This project supports two .NET versions:

- **.NET 10.0** (supported)
- **.NET 11.0** (primary target)

The library packages stop at `net10.0` and `net11.0`. .NET 8 and .NET 9 are no longer supported.

Build the repository with the stable .NET 11 SDK, version 11.0.100 or later, and C# 15.
`task build:aot-check` validates Native AOT publishing on .NET 10 and .NET 11.

Test your changes against all supported frameworks:

```bash
dotnet build --configuration Release
task test:all
```

## Central Package Management

Package versions are managed centrally in `Directory.Packages.props`. When adding dependencies:

1. Add the package version to `Directory.Packages.props`
2. Reference in project `.csproj` without version specifier
3. Document why the dependency is needed

## CI/CD Integration

All pull requests run through automated checks:

- **Build**: `dotnet build`
- **Tests**: `dotnet test`

Ensure your changes pass all checks before requesting review.

## Questions or Need Help?

- **GitHub Issues**: For bug reports or feature requests
- **GitHub Discussions**: For questions or design discussions
- **PR Comments**: For implementation feedback

## License

By contributing to this project, you agree that your contributions will be licensed under the same
MIT License as the project.

______________________________________________________________________

**Thank you for contributing to MinimalLambda!** 🚀
