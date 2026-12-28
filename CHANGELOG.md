# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.43.0] - 2026-12-28

### Added

- **`COLUMNS` and `NO_COLOR` are followed.** `COLUMNS` sets the width of the console output, and `NO_COLOR` turns off all styling, bold included.

### Fixed

- **Console output is no longer wrapped at 80 columns in a CI log, a pipe or a file.** Long lines, such as paths, stay whole.

## [0.42.1] - 2026-12-25

### Fixed

- **An option whose text reads as nothing is refused**, with "needs a value", where 0.42.0 took the error itself for the value.

## [0.42.0] - 2026-12-25

### Added

- **Packages are attached to the GitHub release.** The `deploy` job of the .NET package and tool workflows attaches every `.nupkg` it packed.
- **`Diagnostic`**, an error that also carries the exception behind it (`Cause`) or content to copy (`Verbatim`).

### Changed

- **Results and errors come from [Wolfe.Toolbox](https://github.com/tom-wolfe/Wolfe.Toolbox).** `Result<T>` and `Error` are now in `Wolfe.Toolbox.Results`. An error has a kind, so `Result.Error("…")` and `Error.From("…")` become `Error.Invalid("…")`, `Error.Failure("…")` and so on.
- **`Errors` is never null.** On a `Result<T>` or a `StepResult` that succeeded, it is empty.

### Removed

- **A string no longer converts to an `Error`.** `StepResult.Failed("…")` still takes one.
- **`Error.Cause` and `Error.Verbatim`**, which are on `Diagnostic`.

## [0.41.0] - 2026-12-24

### Added

- **Command stop timeouts.** (`Command.StopTimeout`, `WithStopTimeout`) lets you set a grace period for a command to terminate gracefully when canceled.

### Changed

- **Graceful command shutdown.** When canceled, `ICommandRunner` sends `SIGTERM` to the running command and its process tree.

### Fixed

- **A command canceled while its input was being written is stopped**, where it used to be left running, and a run already canceled no longer starts its command.

## [0.40.1] - 2026-12-22

### Fixed

- **Update YamlDotNet to 18.1.2.** To resolve https://github.com/advisories/GHSA-r5w3-c3gf-w53h

## [0.40.0] - 2026-12-21

### Added

- **Pull request artifact support.** `IPullRequestArtifacts` can be injected into a step to publish a document artifact to the local file system.
- **GitHub Actions Pull Request Artifacts support.** [Currently in preview](https://docs.github.com/en/pull-requests/reference/pull-request-artifacts).

## [0.39.1] - 2026-12-17

### Fixed

- **Coverage is reliable when several test assemblies run at once.** Each now writes its own report, where a multi-targeted solution's used to overwrite one shared file and intermittently fail `read coverage` with a truncated report.
- **Coverage counts each test application once**, no longer adding the copies of its report that the test results attach.

## [0.39.0] - 2026-12-17

### Added

- **`IDocker.ListPorts` says where a container's port is published** on its host: each address and the host's port there (`PublishedPort`), as Docker assigned it to a publish that named none; none when the port is not published, `null` when there is no such container. A read, so a dry run runs it. Adding to `IDocker` breaks an implementation outside Ritten. (breaking)

## [0.38.0] - 2026-12-16

### Fixed

- **`ToolInstallArgs.Feed` sets feed explicitly (breaking)** using `--source`, instead of `--add-source`. The SDK refuses an added source wherever NuGet's package source mapping is configured.

## [0.37.0] - 2026-12-13

### Changed

- **`npm ci` can run with variables** (`INpm.Install`): an `EnvironmentVariables` argument before the cancellation token, as `IDocker`'s compose methods take, so a registry's token reaches npm through the variable the project's `.npmrc` names. A call passing its token by position names it (`ct:`). (breaking)

## [0.36.0] - 2026-12-12

### Added

- **NPM packages can be published** (`Ritten.Npm`): `INpm` now has all the functionality required to verify and publish packages.

## [0.35.0] - 2026-12-11

### Added

- **A compose service says what it mounts** (`ComposeService.Volumes`, `ComposeVolume`): each bind, volume and tmpfs mount from `docker compose config'.

## [0.34.0] - 2026-11-28

### Added

- **A container run can name its user and entrypoint** (`ContainerRun.User`, `ContainerRun.Entrypoint`): `docker run --user` and `--entrypoint`.

## [0.33.0] - 2026-11-26

### Changed

- **Ritten now targets .NET 11.** (breaking)
- **`INuGet.GetPublishedVersions` uses the .NET CLI** (`dotnet package search --exact-match`), so it behaves like regular NuGet.

### Removed

- **`NuGetFeed.Username`, `NuGetFeed.Password` and `WithCredentials`** (breaking), which are no-longer needed.
- **`LoggerExtensions.ForNuGet`** (breaking), and with it the `NuGet.Protocol` and `NuGet.Common` dependencies, and `System.Security.Cryptography.Pkcs`.

## [0.32.0] - 2026-11-23

### Added

- **Commands hold their own effect.** When `Command.Effect` is `CommandEffect.Change` (the default), those commands get skipped during a dry run.
  **Extensible command clients.** `IGit`, `IDocker`, `IDotNet`, `INpm`, `INSchema` and `IOpenTofu` now expose `RunCommand(configure)` for running
  custom commands.
- **`EnvironmentVariableName` and `EnvironmentVariables`.** Dedicated value types for environment variables.
- **`TofuEnvironment.Variables`.** Variables every `tofu` command runs under besides its env files'.

### Changed

- **Environment variables are `EnvironmentVariables`, not string dictionaries** (breaking): `Command.EnvironmentVariables` and `WithEnvironmentVariables`, `EnvironmentFile.Parse` and `Load`, `ContainerRun.Environment`, `NSchemaEnvironment.Variables` and `IDocker`'s compose `environment`.
- **Commands are skipped by default.** (breaking): `Command` objects now default to `CommandEffect.Change`. Use `WithEffect(CommandEffect.None)` to
  mark them as safe to run during a dry run.

### Removed

- **The rehearsals of `IGit`, `IDocker`, `INSchema`, `IOpenTofu` and `INuGet`**, whose every skip is now the command runner's. `IDotNet`'s keeps only what stopping commands cannot do: formatting by verifying, and writing no version.

## [0.31.0] - 2026-11-18

### Added

- **`Ritten.Bitwarden`.** Secret client that reads `bw://collection/item/field` references from a Bitwarden or Vaultwarden server through the `bw` CLI.
  A machine logs in as its own user from `BW_CLIENTID`, `BW_CLIENTSECRET` and `BW_PASSWORD`.

## [0.30.0] - 2026-11-14

### Added

- **`Ritten.Npm`.** `INpmClient` runs `npm ci` and a project's scripts in its directory, with the steps `NpmInstall`, `NpmLint`, `NpmBuild` and `NpmTest` (the `lint`, `build` and `test` scripts), each reporting the end of a failing script's output. Call `AddNpm()` to register it on the workflow builder or any host.
- **`SectionName.Linting`**, for what a linter found.

## [0.29.0] - 2026-11-14

### Added

- **`Ritten.NSchema`.** `INSchema` client for automating the `nschema` CLI. Call `AddNSchema()` to register it on the workflow builder.
- **`SectionName.Database`**, for changes to a database's schema.

## [0.28.0] - 2026-11-01

### Added

- **`IDocker.ComposeImages` reads the images a compose stack's containers were created from**, running or stopped, by id.
- **`IDocker.RemoveImage` removes an image nothing needs any more.** It is never forced, so the daemon keeps an image a container was created from or another name refers to, and says why.

## [0.27.0] - 2026-10-21

### Added

- **`ToolScope.Path` installs a tool into a directory of its own.** `--tool-path`: the tool's command at the directory's top, run by its full path from anywhere, shared with neither the user's tools nor a manifest.
- **`ToolInstallArgs.Feed` asks a feed beside the configured ones** (`--add-source`), for a tool the machine's own sources may not name.

## [0.26.0] - 2026-10-19

### Added

- **`RetireReportsJob` removes the reports of subjects that weren't reported on this time.** Add it to a workflow and run it after the subject runs, with their subjects in `RetireReportsArguments.Reported`.
- **`ReportKey` and `IPublishedReports`**, for finding a published report again and removing it.

### Changed

- **`IForgejoCommentService` and `IGitHubCommentService` take the report's `ReportKey`**, and list and delete through `IPublishedReports`. `IForgejoCommentService` is a singleton, and its `Unavailable` says why it can't comment.

## [0.25.0] - 2026-10-17

### Added

- **`RunOptions.Subject` names what a run is for/about.** Mostly helpful for report headings and pull request comments, e.g. `Subject = "caddy/infrastructure"`.

## [0.24.0] - 2026-10-10

### Added

- **`JobOption.Set` is public**, so a host that builds a job's arguments itself can apply what the command line gave.

### Changed

- **An enum option given a value it doesn't take names the ones it does**, e.g. `'--kind' takes host or docker, not 'nope'.`

## [0.23.0] - 2026-10-09

### Changed

- **Every service is registered once at the start, and runs are scoped.** Workflows and jobs no longer register services: the host composes its clients in `Program.cs`.
- **Jobs run with a typed arguments model.** `Job<TArguments>` replaces `Job<TSettings>`; each property reaches steps as a `Run` parameter of its type.
- **Project values moved out of client options.** `DotNetBuildSettings`, `PackageRepository`, `ReleaseSettings`, `DockerImages` and `TofuModule` are arguments now; `GitOptions` and `NuGetOptions` keep only what the environment sets.
- **Clients are scoped to the run.** Anything registered as a singleton that depends on one fails `Build`.
- **A resource detector reads the application's services**, not the run's.
- **`IGit` acts on the repository each call names.** Every method takes the repository first, and `InRepository` is gone.
- **A command with no directory of its own runs in the project root inside a run, and in the process's directory outside one.**

### Added

- **`WorkflowApplication.Run(workflow, job, arguments, directory, options)`**, for a host that chooses the job and its arguments itself, and `WorkflowApplication.Workflows`.
- **`JobCommand.Create` and a public `WorkflowFlags`**, for a host building its own command line from Ritten's commands.
- **`WorkflowRegistry.Add<T>()` builds the workflow from the application's services**, so it can take dependencies.
- **`services.AddGit()` and `services.AddCommandRunner()`** register the clients with any host's services, such as a background service's. Outside a run nothing is narrated.
- **The command runner logs what it runs through `ILogger`**: the executable, its directory and its exit code, never its arguments.

### Removed

- **`WorkflowSettings`, `SettingsValidator`, `JobArgument`, `JobArguments`, `WorkflowRunBuilder` and `WorkflowRun`.** Use an arguments model, `ArgumentsValidator`, and `WorkflowApplication.Run`.

## [0.22.0] - 2026-10-07

### Fixed

- **`check` and `deploy` work on pull requests in CI again.** 0.21.0 unconditionally diffed every PR against the branch, which doesn't exist in a standard CI clone. It now fetches the base first if needed.

### Added

- **`IGit.FetchMergeBase`.** Fetches a branch with enough history for `ChangedFilesSince` to compare against it.

### Changed

- **`ReadShippedChanges` and `ShippedChanges` moved to `Ritten.NuGet`**, in the `Ritten.Releases` and `Ritten.Releases.Steps` namespaces, beside the release cadence that decides whether they measure anything. The step now reads the cadence from `NuGetOptions`, so a job using it needs `AddNuGet`.

## [0.21.0] - 2026-10-06

### Added

- **OpenTelemetry support.** Add a package reference to `Ritten.OpenTelemetry`, call `builder.AddOpenTelemetry(otel => …)` and set `OTEL_EXPORTER_OTLP_ENDPOINT`._
- **`RunContext.Id` and `RunContext.Url`.** The GitHub and Forgejo runtimes expose the URL to see the build logs.
- **More of the file system.** Last-write times, moving a directory, listing directories recursively, and `IFileSystem.CreateTempDirectory`.
- **`IDocker.ComposeConfig` and `IDocker.Exec`.**
- **`IGit.Tags`, `IGit.IsShallow` and `IGit.TrackedFiles`.**

### Changed

- **`IDocker.Inspect` returns `null` for a container that doesn't exist**, rather than throwing.
- **`IFile`, `IDirectory` and `IFileSystem` have new members.**

## [0.20.1] - 2026-09-25

### Fixed

- **Broken Forgejo link.** The runner was reporting the address it connected with, rather than the public instance URL.

## [0.20.0] - 2026-09-24

### Added

- **`WriteAllText` and `ReadAllTextIfExists` on every `IFile`**. Writes are atomic by default.
- **`IFile.MoveTo`, `GetUnixFileMode` and `SetUnixFileMode`**, the primitives the atomic write is built from.

### Changed

- **`IFile.OpenWrite` truncates.** It used to open an existing file without emptying it, so every whole-file writer carried the same `SetLength(0)` workaround; they all use `WriteAllText` now.

## [0.19.0] - 2026-09-23

### Added

- **`Ritten.NuGet`.** The feed client, `NugetRead`, `CheckVersion`, `NugetAuthenticate`, `NugetPush`, so a host composing its own jobs can check and publish packages without the tool.
- **A continuous release cadence.** `release.cadence` in `ritten.json` — `curated` or `continuous`. Under `continuous` every merge that changes what ships is a release, so a pull request that changes it must move the version.

## [0.18.0] - 2026-09-22

### Changed

- **Empty reports no longer get commented.** A run that stops early before any report section no longer gets posted as a comment on the PR.

## [0.17.0] - 2026-09-22

### Added

- **`ISecretProvider`, the secrets provider a host registers.** `Resolve` turns a reference into the secret it names.
- **`Ritten.OnePassword`.** The first provider: `AddOnePassword()` resolves `op://vault/item/field` references through the 1Password CLI, authenticated from the environment or a service-account token file.
- **`EnvironmentFile`.** Reads an env file the way `docker compose --env-file` does — `NAME=value`, comments, quotes — and resolves the references in it through the registered provider, so a file on disk holds the names of secrets and never a value.
- **`TofuEnvironment`.** The environment a root module is applied to: a variable file and env files, produced by a workflow's own step and read by every OpenTofu step after it.

### Changed

- **The OpenTofu client deploys to any environment.** `Init`, `Plan` and `Apply` take the `TofuEnvironment` per call.
- **`TofuPlan` produces its `TofuPlanResult`.**

## [0.16.1] - 2026-09-20

### Fixed

- **Ritten.OpenTofu is no longer missing.** Forgot to include the project in `ritten.json`.

## [0.16.0] - 2026-09-20

### Added

- **`Ritten.OpenTofu`.** `IOpenTofu` over the `tofu` on the path, with `TofuInit`, `TofuFormatCheck`, `TofuPlan` and `TofuApply` steps.
- **`SectionName.Infrastructure`.** What a change would do, or did, to the infrastructure.
- **Docker steps.** `ComposeCheck`, `BuildImages` and `ComposeUp` in `Ritten.Docker`.
- **`IDocker.ComposeValidate`.** Resolves the compose file without touching anything, and hands back what compose objected to rather than a pass/fail.
- **The tool registers the Forgejo runtime.** `ritten` on a Forgejo runner now gets the job summary and the pull request comment `Ritten.Forgejo` already knew how to write.

## [0.15.0] - 2026-09-20

### Added

- **Forgejo PR comments.** `Ritten.Forgejo` now keeps one comment per workflow on the pull request under review.
- **Better Forgejo environment support.** The runtime now reads the pull request's number and base ref from the run and registers a `PullRequest` info model.
- **`IGit.ChangedFilesSince`.** For checking what files have been changed in a given branch.

## [0.14.0] - 2026-09-18

### Added

- **`IDocker` can stop and start a compose stack in place.** `ComposeStop`/`ComposeStart`. Dry runs report the stop and start.

## [0.13.0] - 2026-09-18

### Added

- **`IGit.IsRepository`.** Whether the directory the client addresses is a working tree or inside one.
- **`Ritten.Forgejo`.** The Forgejo Actions runtime: detected on `FORGEJO_ACTIONS`, claiming the `GITHUB_*` mirrors the runner exports for GitHub-written workflows so it outranks the GitHub runtime where both are registered.
- **`Ritten.Docker`.** A docker client for workflows: `IDocker` builds, tags, pushes and logs in, runs a container to completion, and converges or removes a compose stack.

## [0.12.0] - 2026-09-17

### Added

- **`IGit` can address a repository other than the workflow's.** `InRepository(directory)` returns a client bound to that working tree, for a job that maintains a checkout beside its own.
- **`IGit` commits and pushes.** `Stage`, `Commit`, `Push` (with an optional `GitCredential`, handed to git through a one-shot credential helper in the environment so it never reaches the remote URL or an argument list), `AddRemote`, `CurrentBranch`, `Upstream` and `CommitsAhead` join the tagging operations. Dry runs report each write instead of making it.

## [0.11.0] - 2026-08-27

### Added

- Added shell auto-completion support through the `completion` command.

### Fixed

- **`prepare` no longer describes one version twice.** A version whose packages had shipped in part was read as one that had never shipped at all, so `prepare` staged it a second time.
- **Notes written after a `prepare` join the entry they belong to.** Preparing a version the changelog already has an entry for now adds the unreleased notes to that entry rather than giving the version a second heading.

## [0.10.0] - 2026-08-23

### Added

- **The tool client works the way the SDK does.** `IDotNet`'s tool methods are one per `dotnet tool` verb — `ToolInstall`, `ToolUpdate`, `ToolUninstall`, and `InstalledToolVersion` for `list`.
- **The engine reads and writes project files.** `IProjectFiles` and `ProjectFile` load a `ritten.json` as a document, set values by key path, and write it back with everything else intact.
- **`Ritten.GitHub` maintains GitHub Actions workflows.** `IActionsWorkflows` and `ActionsWorkflow` read a workflow file, find its jobs by what they run, and write a job or a trigger back into it without disturbing a line of the rest.
- **`Ritten.DotNet` manages the tool manifest.** `IDotNet` gains `ToolUpdate` and `CreateToolManifest`, and `DotNetProjects` reads what a repository holds.
- **Jobs can declare that they run without a project.** `IJob.RequiresProject` is what lets a job create the project file.
- **Workflows can check compatibility.** `IWorkflow.IsCompatible` answers whether a directory looks like its kind, and `WorkflowRegistry.IsCompatible` asks each in registration order.
- **A file knows its directory, and a directory can place one.** `IFile.Directory` returns the directory a file is in, so anything writing a nested file can create the path first, and `IDirectory.RelativePath(file)`/`RelativePath(directory)` write a path the way a project file spells one.

### Changed

- **`ritten init` is now a job instead of a command.** It runs like every other job, with `--dry-run`, `--verbose` and the rest, and each workflow declares its own. A repository with no `ritten.json` yet has its workflow detected by what's in it, or `--workflow` sets one explicitly.
- **Resolving a repository is its own step.** `WorkflowApplication.SelectWorkflow` detects the workflow for a given directory.
- **Workflows can run without a project file.** `RittenProject.Resolve` answers with a synthetic project when nothing has been written yet.
- **Init ensures rather than scaffolds.** Every file it touches is loaded as a document, given whatever it's missing, and written back, so a changelog keeps its entries, a `ritten.json` keeps all its keys, a tool manifest keeps the other tools it pins, and an Actions workflow keeps its other jobs, triggers, and comments.
- **The Actions workflow is named for the project, and found by what it runs.** Ritten owns the jobs it wrote, not the file they live in: a renamed workflow file is updated in place rather than duplicated.

## [0.9.0] - 2026-08-22

### Added

- **The report is written to a file.** Every run now leaves its report at `artifacts/report.md`, so the best thing a run produces is no longer readable only on GitHub Actions.
- **`ritten init` sets a repository up.** It writes the four files a repository needs — `ritten.json`, `CHANGELOG.md`, the tool manifest, and the GitHub Actions workflow. `--check` reports what's missing or has drifted, `--verbose` shows what a drifted file should say, and `--force` rewrites the files Ritten generates.
- **Jobs declare what they're for.** `JobKind` classifies a job the way `StepKind` classifies a step — `Work`, `Check`, or `Deploy`.
- **`PhysicalFile` and `PhysicalDirectory` are public.** `IFile` and `IDirectory` were public with no way for anything outside the engine to produce one, so a module holding a real path had nothing to hand back.
- **Steps can reach the repository root.** `IGit.RepositoryRoot()` returns the root of the repository the workflow is running in, which isn't always the project root.

### Fixed

- **The pending comment links to the run logs.** Just the same as the completed report comment.
- **Output lines up outside a run.** A step's body is indented under its heading, which left a command that runs no steps reporting at two different levels for no reason.

## [0.8.0] - 2026-08-21

### Added

- **`ritten prepare` stages the next release.** It gives the unreleased notes a version heading, brings the changelog's version links up to date, updates the project version, and formats the code. The version is derived from the unreleased notes and confirmed before anything is written; use `--version` to name one explicitly.
- **Jobs can now take arguments.** A job's `Arguments` name what it needs to run. The job reads them in `Configure` and registers the domain values its steps consume, so steps never see a command line and stay reusable.
- **The command line ships as a package.** `Ritten.CommandLine` renders a System.CommandLine surface from the registered model: commands are the jobs of whichever workflow the repository declares, carrying each job's `Description` and an option per argument it takes. A host wires it up in a line — `await command.InstallRitten(application).
- **Changelogs can be written, not just read.** `IChangelog.Write` and `Render` join the client's read half, with a dry-run pairing so a rehearsal narrates the file it would write instead of writing it.

### Changed

- **`--force` belongs to the job that honors it.** It was a global flag that every job accepted and only `install` read. It's now an argument `install` declares, so it appears exactly where it means something.
- **`Changelog` and `ChangelogEntry` are records.** Preparing a release is a change to one entry of an otherwise untouched document, which wants `with`.

## [0.7.0] - 2026-08-21

### Added

- **Tools install from source.** The dotnet-tool workflow gains an `install` job: it builds, packs, and installs the tool globally from the working tree, so no feed is needed to try a build. A version that's already installed stops the job early; `--force` reinstalls it.
- **Package metadata is checked.** `check` and `deploy` now fail when a shipped package is missing a description, readme, or license — the gaps NuGet only warns about after the push.
- **Report sections share a vocabulary.** `SectionName` is a value object for the sections of the workflow report.

### Fixed

- **Every package carries the readme.** The engine and domain packages now pack the repository readme, so their NuGet pages aren't bare.

## [0.6.0] - 2026-08-19

### Changed

- **Commands show their output.** A command's output now prints by default, so long-running tools like `dotnet test` narrate themselves the way they do outside Ritten.
- **`AddGit()` needs no tag prefix.** The prefix configures the tagging steps, not the client, so a host that never tags adds the client alone.

## [0.5.0] - 2026-08-19

### Added

- **Git can read files and changes.** `IGit` gains `Show` (a file's content as it exists at a reference) and `ChangedFiles` (the paths that differ from the committed state, untracked files included), so checks can compare against a base branch through the same client that tags.

## [0.4.0] - 2026-08-19

### Added

- **GitHub ships as a package.** The GitHub Actions runtime now ship as `Ritten.GitHub`.
- **Git and .NET ship as packages.** `Ritten.Git` and `Ritten.DotNet` carry their own tech-specific stuff.
- **The engine runs external commands.** The `Ritten.Commands` module moved from the CLI into `Ritten.Core`.
- **Steps can read the pull request under review.** The engine owns a `PullRequest` contract (number, base ref) and an `IPullRequestLabels` read returning `Label` values (name, color, description), and the active runtime supplies them — GitHub Actions fills both from its own claims and the GitHub API. Where nothing can answer — a local run, a runtime without the concept — labels read as null, distinct from a pull request that simply carries none, and a host can always register its own implementation to take precedence.

### Changed

- **IBuildReport is now IWorkflowReport.** It more accurately reflects that the report covers one workflow execution.
- **Run context is injected directly.** `RunContext` (and the new `PullRequest`) are immutable records that steps and services take by type, no longer configured or consumed through `IOptions`.
- **Exit codes are value objects.** `ExitCode` replaces the bare `int` (and the `WorkflowExitCodes` constants, which now live on it as `ExitCode.Success` and friends). It converts implicitly to and from `int` at the process boundaries.
- **Result sinks are called on start and finish.** `IWorkflowResultSink` (was `IReportSink`) can announce the run when it starts with a pending pull request comment, and publishes a single artifact.
- **`MarkdownReportRenderer` is public.** And now takes the `Report` whole, for any sinks that want to render in Markdown.

## [0.3.0] - 2026-08-19

### Changed

- **Separate `Ritten.Core` package.** With this release, `Ritten.Core` is now published for direct consumption in building custom CI workflows.

## [0.2.0] - 2026-08-19

### Added

- **The Core is a separate project.** Ritten.Core now lives in a separate project. In a future release, it will be consumable directly.
- **A repository can ship several packages.** `build.projects` lists every project to pack and publish (single-target projects keep using `build.project`). Packages release in lockstep, with one key version, one changelog entry, and one tag. The first project is used as the metadata source.
- **Decorators are builder-level now.** Service decorators and replacements for dry runs can now be registered directly on the builder using `builder.Decorators`.
- **The project file is the host's to name.** An application built on the engine can point at its own file (`builder.ProjectFileName = "build.json"`), and every error message names that file, so embedding Ritten never has to be announced in the repository.

## [0.1.0] - 2026-08-18

### Changed

- **Projects declare a `workflow`, not a `pipeline`.** Ritten's unit of jobs is now called a workflow, completing the job/step taxonomy it already shares with GitHub Actions. `ritten.json` must now say `"workflow": "dotnet-tool"`; the old `pipeline` key is no longer read.
- **Debug logging belongs to the runtime.** `RUNNER_DEBUG` now enables verbose output only when the run is actually on GitHub Actions.
- **Familiar builder pattern.** The pipeline host builder is now a pipeline application builder and follow a similar shape to the .NET standard hosts.

### Fixed

- **A test run that dies before reporting shows its output.** When `dotnet test` fails without producing any test results, the step and the pull request comment now carry the command's output tail, instead of requiring `--verbose`.

## [0.0.6] - 2026-08-17

### Changed

- **Tests now target Microsoft Testing Platform 2.** The `dotnet test` command now uses the MTP v2.x argument pattern for collecting code coverage.
- **The runtime is now detected automatically.** Ritten now identifies the environment it's running in (currently only GitHub Actions, or the local terminal), and uses that to provide platform portability.
- **`GITHUB_TOKEN` only authenticates the GitHub API on GitHub Actions.** Outside GitHub Actions the variable can belong to a different forge entirely, so local runs now use an explicit `GH_TOKEN` or the gh CLI's stored login; a `GITHUB_TOKEN` exported in the shell is no longer read.

## [0.0.5] - 2026-08-17

### Added

- **Unpublished project support.** There's a new `dotnet` pipeline for projects that ship nothing. It just runs the build and tests, but doesn't bother with a deploy.

### Changed

- **The format check verifies whitespace only.** The formatting step now runs `dotnet format whitespace --verify-no-changes` instead of the full style-and-analyzer pass, which was the slowest step in the pipeline.
- **Validation steps are now called checks.** `Validation` is now `Check`. It fits better with the domain grammar and is fewer characters to type.

### Fixed

- **`build` no longer leaves a stray format report.** The dotnet client owns where its `dotnet format` report lives and removes it once the result has been read, so `temp/` is gone again after a run.
- **Restore failures name the problem.** When `dotnet restore` fails, the NuGet and MSBuild errors, like a vulnerable package, or an unreachable feed, are parsed and reported the same way build failures are.
- **The pull request comment no longer vaguely mentions unknown errors.** When a failing step writes nothing to the report, the comment now shows the step's name and its errors.
- **Command failure messages read stdout too.** MSBuild-family tools report their errors on standard output, so a failed command's message now falls back to the stdout tail when stderr is empty, rather than reporting the exit code alone.

## [0.0.4] - 2026-08-16

### Added

- **NuGet package projects.** A `dotnet-package` pipeline runs the same jobs as the tool pipeline for plain library packages; declare `"pipeline": "dotnet-package"` to use it.

### Changed

- **`ritten.json` must declare its pipeline.** Every project now names the pipeline it runs — `"pipeline": "dotnet-tool"` or `"dotnet-package"`.
- **`deploy` needs no environment variables up front.** The repository ID requirement was left over from before releases were addressed by owner and name, and the NuGet API key is now resolved by a dedicated `nuget auth` step: from `RITTEN_NUGET_API_KEY` when set, otherwise by asking at the terminal.
- **Report sections are more granular.** Changelog remarks come under **Changelog** and the version's standing against the feed under **Version**, leaving **Release** for what actually shipped.

## [0.0.3] - 2026-08-15

### Added

- **Steps can be synchronous.** Step classes can return a plain `StepResult` or `StepResult<T>` directly.
- **`ritten status`.** Reports the current state of the project, including its version, release state, and the changelog,.
- **Code coverage.** Tests collect coverage by default via the coverlet collector, and the line and branch rates are reported alongside the results. A `"coverage"` section in `ritten.json` with `line`/`branch` minimums makes the numbers enforced. Requires the `coverlet.collector` package in test projects.
- **The pull request comment links to the run logs.** The comment now ends with a link to the GitHub Actions run page for when the report isn't detailed enough.
- **The repository URL is picked up automatically.** Ritten reads the URL from the project file's `RepositoryUrl`, or failing that the origin git remote, when it's not given explicitly.

### Changed

- **The repository is now set using `repository`.** Rather than being a property of `changelog`, the `repository` setting now hangs off the document root.
- **Deployments no longer depend on GitHub Actions.** The GitHub release is created against the repository derived from the project, instead of the repository ID that only Actions provides, so `deploy` can run from anywhere.
- **GitHub authentication is picked up ambiently.** When neither `GH_TOKEN` nor `GITHUB_TOKEN` is set, Ritten asks the gh CLI for its stored login before falling back to anonymous access, so a local `deploy` works if you're signed in to `gh`.
- **Determining the release state is its own step.** Similar to the changelog step refactor in the last iteration, this should help keep steps loosely coupled and composable.
- **Validating the changelog links is its own step.** The links are a lint on the document, applying in every release state, while the entry requirement attaches to the release being prepared.
- **Namespaces are organized by domain.** Each domain (Changelogs, DotNet, Git, NuGet, GitHub, and Releases) owns its client, steps, and options in one place, instead of being split between an infrastructure tree and a pipelines tree.

## [0.0.2] - 2026-08-15

### Added

- **The `build` job now packs the project.** This means packaging errors surface in pull requests instead of at deploy time.
- **Backports.** Versions are now validated against their own release line, so a fix can ship to an older major when a newer one is already out. Projects that treat the major number as a product version can set `"release": { "lines": "minor" }` to allow releasing to older minors too. Backported releases are not marked latest.
- **Steps are now minimal-API-style methods.** A step's `Run` method can use parameter-based dependency injection to inject a value `T` returned by any earlier step, and returning `Task<StepResult<T>>` is how you provide that `T` in the first place. Task ordering is validated at runtime.
- **Job-shape rules.** A job's shape is validated before anything runs: steps must run in produce-then-consume order, nothing irreversible can run before a gate, and validations must come ahead of any publish step.
- **`--quiet` shows the job's shape.** Step names, kind glyphs, outcomes, and timings render at every verbosity; quiet silences only what the steps say in between.

### Changed

- **The `verify` job is now called `build`, and the old `build` is now `check`.** `build` answers "does it compile and pass its tests"; `check` is the pull request gate, asking "could this ship". It does everything `build` does, plus release validation.
- **The `dotnet restore` step now happens before `dotnet format`.** Running `dotnet format` implicitly restore packages, meaning restore failures got logged as formatting errors with a generic exception. Running a dedicated restore first causes the error to get reported more accurately.
- **The `dotnet format` step now runs with `--no-restore`.** In combination with the above change, this stops Ritten trying to restore packages a second time.
- **`check` now recognises when a version is the latest of its line.** When a version has already been published and is at the tip of its major/minor line, the project is considered "at rest", so new changes are expected to accrue under `[Unreleased]`, and no version bump is required.
- **Running `deploy` on a project that has already been deployed now succeeds.** Deployments should be re-runnable in the case of intermittent issues, and even just for reassurance. The deploymeny reports if the version is already published and stops before tagging or pushing, and exits 0.
- **Steps declarations are attribute-based.** Steps must now declare a `[Step]` attribute that describes them as work, validation, gate, or publish, which is shown as a colored glyph beside each step in the terminal.
- **Reading the changelog is its own step.** This allows better decoupling between multiple steps that need to access the changelog without validating it.
- **Normal output is noisier.** Steps report more about what they're doing by default. Raw commands now require `--verbose` for their output to show.

### Removed

- **`RITTEN_SKIP_VERSION_CHECK` and `RITTEN_SKIP_CHANGELOG` are gone.** They existed for dependabot pull requests, which the at-rest state now handles naturally.
- **`IPipelineState` is gone.** Steps take their inputs as `Run` parameters and return what they produce, so nothing needed the blackboard any more.

## [0.0.1] - 2026-08-15

Initial release.

[0.43.0]: https://github.com/ritten-org/Ritten/compare/v0.42.1...v0.43.0
[0.42.1]: https://github.com/ritten-org/Ritten/compare/v0.42.0...v0.42.1
[0.42.0]: https://github.com/ritten-org/Ritten/compare/v0.41.0...v0.42.0
[0.41.0]: https://github.com/ritten-org/Ritten/compare/v0.40.1...v0.41.0
[0.40.1]: https://github.com/ritten-org/Ritten/compare/v0.40.0...v0.40.1
[0.40.0]: https://github.com/ritten-org/Ritten/compare/v0.39.1...v0.40.0
[0.39.1]: https://github.com/ritten-org/Ritten/compare/v0.39.0...v0.39.1
[0.39.0]: https://github.com/ritten-org/Ritten/compare/v0.38.0...v0.39.0
[0.38.0]: https://github.com/ritten-org/Ritten/compare/v0.37.0...v0.38.0
[0.37.0]: https://github.com/ritten-org/Ritten/compare/v0.36.0...v0.37.0
[0.36.0]: https://github.com/ritten-org/Ritten/compare/v0.35.0...v0.36.0
[0.35.0]: https://github.com/ritten-org/Ritten/compare/v0.34.0...v0.35.0
[0.34.0]: https://github.com/ritten-org/Ritten/compare/v0.33.0...v0.34.0
[0.33.0]: https://github.com/ritten-org/Ritten/compare/v0.32.0...v0.33.0
[0.32.0]: https://github.com/ritten-org/Ritten/compare/v0.31.0...v0.32.0
[0.31.0]: https://github.com/ritten-org/Ritten/compare/v0.30.0...v0.31.0
[0.30.0]: https://github.com/ritten-org/Ritten/compare/v0.29.0...v0.30.0
[0.29.0]: https://github.com/ritten-org/Ritten/compare/v0.28.0...v0.29.0
[0.28.0]: https://github.com/ritten-org/Ritten/compare/v0.27.0...v0.28.0
[0.27.0]: https://github.com/ritten-org/Ritten/compare/v0.26.0...v0.27.0
[0.26.0]: https://github.com/ritten-org/Ritten/compare/v0.25.0...v0.26.0
[0.25.0]: https://github.com/ritten-org/Ritten/compare/v0.24.0...v0.25.0
[0.24.0]: https://github.com/ritten-org/Ritten/compare/v0.23.0...v0.24.0
[0.23.0]: https://github.com/ritten-org/Ritten/compare/v0.22.0...v0.23.0
[0.22.0]: https://github.com/ritten-org/Ritten/compare/v0.21.0...v0.22.0
[0.21.0]: https://github.com/ritten-org/Ritten/compare/v0.20.1...v0.21.0
[0.20.1]: https://github.com/ritten-org/Ritten/compare/v0.20.0...v0.20.1
[0.20.0]: https://github.com/ritten-org/Ritten/compare/v0.19.0...v0.20.0
[0.19.0]: https://github.com/ritten-org/Ritten/compare/v0.18.0...v0.19.0
[0.18.0]: https://github.com/ritten-org/Ritten/compare/v0.17.0...v0.18.0
[0.17.0]: https://github.com/ritten-org/Ritten/compare/v0.16.1...v0.17.0
[0.16.1]: https://github.com/ritten-org/Ritten/compare/v0.16.0...v0.16.1
[0.16.0]: https://github.com/ritten-org/Ritten/compare/v0.15.0...v0.16.0
[0.15.0]: https://github.com/ritten-org/Ritten/compare/v0.14.0...v0.15.0
[0.14.0]: https://github.com/ritten-org/Ritten/compare/v0.13.0...v0.14.0
[0.13.0]: https://github.com/ritten-org/Ritten/compare/v0.12.0...v0.13.0
[0.12.0]: https://github.com/ritten-org/Ritten/compare/v0.11.0...v0.12.0
[0.11.0]: https://github.com/ritten-org/Ritten/compare/v0.10.0...v0.11.0
[0.10.0]: https://github.com/ritten-org/Ritten/compare/v0.9.0...v0.10.0
[0.9.0]: https://github.com/ritten-org/Ritten/compare/v0.8.0...v0.9.0
[0.8.0]: https://github.com/ritten-org/Ritten/compare/v0.7.0...v0.8.0
[0.7.0]: https://github.com/ritten-org/Ritten/compare/v0.6.0...v0.7.0
[0.6.0]: https://github.com/ritten-org/Ritten/compare/v0.5.0...v0.6.0
[0.5.0]: https://github.com/ritten-org/Ritten/compare/v0.4.0...v0.5.0
[0.4.0]: https://github.com/ritten-org/Ritten/compare/v0.3.0...v0.4.0
[0.3.0]: https://github.com/ritten-org/Ritten/compare/v0.2.0...v0.3.0
[0.2.0]: https://github.com/ritten-org/Ritten/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/ritten-org/Ritten/compare/v0.0.6...v0.1.0
[0.0.6]: https://github.com/ritten-org/Ritten/compare/v0.0.5...v0.0.6
[0.0.5]: https://github.com/ritten-org/Ritten/compare/v0.0.4...v0.0.5
[0.0.4]: https://github.com/ritten-org/Ritten/compare/v0.0.3...v0.0.4
[0.0.3]: https://github.com/ritten-org/Ritten/compare/v0.0.2...v0.0.3
[0.0.2]: https://github.com/ritten-org/Ritten/compare/v0.0.1...v0.0.2
[0.0.1]: https://github.com/ritten-org/Ritten/releases/tag/v0.0.1
