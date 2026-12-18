# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [11.1.0] - 2026-12-18

This is a minor release from 11.0.0: it adds a build-time dependency exclusion manifest for .NET Framework coverage, fixes branch-coverage detection for generated async, switch, and assertion code, updates the Microsoft.Testing.Platform and NuGet.Versioning dependencies, and adds DocFX sources for the public API documentation. The public API is unchanged apart from XML documentation comments.

### Added

- Emit a dependency exclusion manifest (`CoverletDependencyExclusions_<AssemblyName>`) beside the test assembly when the SDK omits `deps.json` and the build finds eligible copy-local dependencies. Publish the manifest with the test assembly when it exists. With `CopyLocalLockFileAssemblies=false`, .NET Framework builds can omit the manifest even though publish still copies package assemblies, so third-party assemblies with PDBs can appear in coverage reports. See [Known Limitations](Documentation/Coverlet.MTP.Integration.md#known-limitations) for workarounds,
- Add DocFX sources under `.docfx/` for the public API documentation, including the site configuration, landing pages, namespace and type overview pages, and image build and publish scripts.

### Changed

- Update the Microsoft .NET 10 runtime pin from 10.0.15 to 10.0.16 and the .NET 11 pin from 11.0.0 to 11.0.1,
- Update the Microsoft.Testing.Platform dependency from 2.5.2 to 2.5.3, and the NuGet.Versioning dependency from 7.9.0 to 8.0.1 for .NET 10 and .NET 11, keeping the 6.14.3 override for .NET Standard 2.0,
- Update test and build tooling dependencies: Microsoft.NET.Test.Sdk from 18.11.0 to 18.13.0, xunit.v3 from 4.0.3 to 4.0.4, xunit.runner.visualstudio from 4.0.1 to 4.0.2, Microsoft.CodeAnalysis.CSharp from 5.9.0 to 5.13.0, ReportGenerator.Core 5.6.3 for .NET 11, and LinqKit.Microsoft.EntityFrameworkCore 10.1.2 for .NET 10 and 11.0.2 for .NET 11,
- Run the MTP validation tests' `dotnet` build commands without MSBuild node reuse or the MSBuild server, retry deleting stale generated solution directories, and keep any timestamped fallback directory name to the length of the preferred name, avoiding intermittent .NET Framework `FileNotFoundException` failures when generated paths reached MAX_PATH,
- Reduce redundant dictionary lookups while building coverage results in `coverlet.core`,
- Require an explicit `publish-nuget` boolean workflow input (`default: false`) to run NuGet publication in `.github/workflows/ci-pipeline.yml`, so manual macOS validation dispatches cannot trigger package publication while preserving the existing release guards.

### Fixed

- Exclude copy-local dependencies from .NET Framework coverage reports by reading the dependency exclusion manifest alongside `*.deps.json`, so external dependencies with embedded or adjacent PDBs, such as `xunit.v3.assert`, no longer contaminate coverage while direct and transitive project references are preserved,
- Count branch hits on executed edges instead of shared jump targets in `Instrumenter`, preventing branches that share a destination from being credited with arrivals from unrelated paths or unexecuted lines,
- Apply `ExcludeByFile` per sequence point instead of per method, so partial-class constructors and methods spanning multiple source documents exclude generated files without dropping hand-written initializers,
- Saturate merged line and branch hit counts at `int.MaxValue` in `Coverage` and `CoverageResult.Merge`, so high hit counts no longer overflow to negative values,
- Skip compiler-generated branches for runtime-async catch flags, first-instruction delegate caches, `Debug.Assert` interpolated messages, repeated string-switch null checks, and the selector switch that dispatches awaited catch blocks, so these branches are no longer reported as missed,
- Keep the last string switch comparison as a branch point, so the decision between that arm and the default arm is still measured,
- Recognize Task- and ValueTask-based async disposal guards, and keep user-written null checks after bare `catch` blocks as branch points,
- Find the compiler-generated attribute on the outermost declaring type of lambda state machines, so their fields are recognized as compiler-generated.

## [11.0.0] - 2026-11-10

This major release adds .NET 11 support, removes the dedicated .NET 9 target, and incorporates upstream improvements to branch coverage and local-function instrumentation. MTP package-validation tests also prepare their own Codebelt.Coverlet.MTP package during local builds, including Visual Studio Test Explorer runs.

### Added

- Add control-flow analysis that identifies branches unreachable from method entry, including through exception handlers, with compatibility for existing serialized instrumentation state,
- Add regression coverage for MTP central configuration files, report formats, coverage thresholds, shared-framework resolution, and branch reachability,
- Add automatic preparation of the Codebelt.Coverlet.MTP package for the MTP package-validation tests during local builds, skipped for IDE design-time builds, with isolated output under `artifacts/validation` per configuration and framework.

### Changed

- Target .NET 10 and .NET 11 alongside .NET Standard 2.0, with Microsoft runtime dependencies aligned to 10.0.15 for .NET 10 and .NET Standard 2.0 and 11.0.0 for .NET 11,
- Use .NET 10 versions of Microsoft.Extensions.FileSystemGlobbing, Microsoft.Extensions.DependencyModel, Microsoft.Extensions.DependencyInjection, Microsoft.Extensions.Configuration, Microsoft.Extensions.Configuration.Json, System.Security.Cryptography.Pkcs, and System.Text.Json for the .NET Standard 2.0 package assets instead of .NET 8 overrides,
- Update the .NET Standard test sample's Microsoft.Bcl.AsyncInterfaces dependency to 10.0.15,
- Pin the .NET 11.0.100 SDK and stop opting into preview SDK installation in CI,
- Preserve reviewed upstream history through merge ancestry while retaining selective Codebelt file integration; the 2026-11-01 synchronization through `2e0a852` changes no production code, dependencies, or package layout,
- Exclude unreachable branches from branch coverage totals and from Cobertura, LCOV, and OpenCover branch details,
- Update Microsoft Testing Platform to 2.5.2, Microsoft.NET.Test.Sdk to 18.11.0, xunit.v3.mtp-v2 to 4.0.3, xunit.runner.visualstudio to 4.0.1, Moq to 4.21.0, LinqKit.Microsoft.EntityFrameworkCore to 10.1.1, and ReportGenerator.Core to 5.5.12,
- Update NuGet.Packaging and NuGet.Versioning to 7.9.0, retaining a NuGet.Versioning 6.14.3 override for .NET Standard 2.0,
- Change the validation tests to read the package folder from MSBuild metadata instead of a hard-coded `artifacts/package/<configuration>` path, with missing-package guidance that points to `-p:PrepareValidationPackage=true` or an existing package,
- Disable automatic package preparation in GitHub Actions so validation consumes the downloaded release package, while allowing opt-out outside GitHub Actions with `-p:PrepareValidationPackage=false`,
- Document the automatic packing behavior and opt-out in `CONTRIBUTING.md`, replacing the manual `dotnet pack` step.

### Removed

- Remove the dedicated .NET 9 target,
- Remove the direct System.Reflection.Metadata reference from the core test project, which uses the framework-provided assembly.

### Fixed

- Prevent invalid IL from branch trampolines near exception-handler boundaries and optimized loop back-edges,
- Instrument local functions when CompilerGeneratedAttribute or GeneratedCodeAttribute is excluded, while continuing to honor other configured exclusion attributes,
- Resolve shared-framework assemblies when runtime directory names contain version suffixes,
- Align pattern-matching branch assertions with the selected SDK's compiled output.

## [10.1.2] - 2026-11-03

This is a patch release that restores coverage for project assemblies accidentally matched by generated dependency exclusions and fixes a separate framework assembly-resolution failure reproduced with Cuemon on .NET Framework 4.8. The dependency-filter defect was first included in Codebelt 10.0.1; the facade-resolution defect has a separate, older upstream origin. Package identity, public APIs, dependency versions, and supported target frameworks are unchanged. Restored modules can change coverage totals and quality-gate outcomes.

> [!WARNING]
> Versions 10.0.1 through 10.1.1 can produce incomplete coverage while tests and CI pass. BenchmarkDotNet's historical 92.3% report measured only its tooling runner; the library modules were missing. Review expected modules and source files when regenerating coverage. See the [full advisory](Documentation/DependencyExclusionRegression.md) for affected configurations, upstream [PR #1946](https://github.com/coverlet-coverage/coverlet/pull/1946) and commit [`c502253`](https://github.com/coverlet-coverage/coverlet/commit/c5022539cfdf3c6246c2e49b7789d7e8e529ef47), historical CI evidence, and the separately traced .NET Framework instrumentation fix validated with Cuemon.

### Changed

- Document exact dependency discovery and retained xUnit build exclusions, with prominent coverage alerts, upstream provenance, affected-version analysis, and verified results for the seven reported consumer repositories and Cuemon on .NET Framework 4.8.

### Fixed

- Generate exclusion filters from the managed runtime assets, including RID-specific assemblies, declared by non-project libraries in `deps.json` instead of from package IDs, so dependencies no longer exclude project assemblies that merely share a name prefix; preserve project outputs also listed in SDK reference entries,
- Accept hyphenated assembly names such as `[xunit.v3.mtp-v2]*` as valid exclude filters, and exclude the `xunit.abstractions`, `xunit.runner.visualstudio.testadapter`, `xunit.v3.runner.utility.netcore`, and `xunit.v3.runner.utility.netfx` build assets that the xUnit runner and VSTest adapter copy without `deps.json` runtime entries,
- Keep the runtime `netstandard.dll` facade bound to its owning assembly resolver so forwarded enum types retain configured framework fallbacks during instrumentation; restore coverage for `Cuemon.Core`, `Cuemon.Kernel`, and `Cuemon.Extensions.Core` on .NET Framework 4.8, with regression coverage for optional enum metadata.

## [10.1.1] - 2026-10-20

This is a patch release that fixes module unload mutex collisions between unrelated coverage sessions and updates the Microsoft runtime pins and the `System.Security.Cryptography.Pkcs` override used by coverlet.core, with no new capabilities.

### Changed

- Update the central Microsoft .NET 10 and .NET 9 runtime pins from 10.0.12 and 9.0.20 to 10.0.13 and 9.0.21,
- Update the `System.Security.Cryptography.Pkcs` override in coverlet.core from 8.0.1 to 8.0.2.

### Fixed

- Fix unrelated coverage sessions sharing the module unload mutex by naming it from the full hit file name instead of the extension-stripped name, with regression coverage for the legacy assembly-prefix collision.

## [10.1.0] - 2026-09-27

This release synchronizes the Codebelt.Coverlet.MTP fork with upstream coverlet 10.1.0 fixes that apply to the narrowed MTP/core package surface while preserving the fork's multi-targeted package layout.

### Fixed

- Honor the Microsoft Testing Platform `--config-file` argument in coverlet.MTP instead of falling back directly to legacy `coverlet.mtp.appsettings.json` discovery.
- Resolve shared-framework assemblies that are missing from `compileLibraries` by falling back to `NetCoreSharedFrameworkResolver`, preventing silently empty coverage for modules affected by newer SDK dependency context behavior.
- Add regression coverage for `ExcludeByAttribute=CompilerGeneratedAttribute` so async state-machine methods remain instrumented.

## [10.0.1] - 2026-09-20

This is a minor release focused on the Codebelt.Coverlet.MTP fork with narrowed scope, enhanced coverage analysis, improved testing infrastructure, and build reliability improvements.

### Added

- Codebelt CI/CD pipeline with shared workflow jobs replacing legacy Azure Pipelines,
- Coverage threshold failure messages and exit codes for MTP handler,
- Method coverage calculation and reporting alongside line and branch coverage,
- CoverletCoverageDataProducer for MTP message bus publishing of coverage data,
- Preflight checks for locked and unresolvable assemblies before instrumentation,
- Architecture documentation and diagrams for all integration points,
- Comprehensive unit tests for previously untested internal methods with dependency injection test setup,
- Benchmarks, GitHub Actions, and documentation infrastructure for performance testing,
- Test for [DoesNotReturn] detection in async state machines,
- Dynamic exclusion filters for Coverlet.MTP assemblies to improve filtering reliability,
- netstandard2.0 target framework support for broader compatibility,
- Trace diagnostics via --diag option and actionable warnings for instrumentation, hit, and empty-result failures,
- ResourceStream null guard to improve robustness,
- URL documentation for central testconfig.json configuration,
- MinVer tag prefix configuration for source projects to ensure correct semantic version tag detection during build,
- Pre-publish validation job in CI pipeline to verify calculated release version before packing,
- Comprehensive package artifact validation that verifies package filename, contents, and nuspec metadata match expected values,
- Targeted NuGet package push that publishes only the validated package instead of using wildcard patterns.

### Changed

- Rebranded repository to Codebelt.Coverlet.MTP fork with narrowed scope focusing on MTP integration,
- Removed legacy projects, workflows, documentation, and examples to simplify codebase,
- Updated target frameworks to netstandard2.0, net9.0, and net10.0,
- Aligned dependencies to modern framework versions including .NET 10.0.12,
- Enhanced core instrumentation code and capabilities with improved architecture,
- Integrated MTP extension and fixed test isolation issues,
- Updated test infrastructure for modern testing platform (xunit v3, Microsoft.Testing.Platform),
- Improved .NET Framework assembly resolution on Windows,
- Enhanced report output with summary table and console reporters,
- Improved pattern matching branch detection logic and documentation,
- Improved log formatting for multi-line messages in console output,
- Replaced ConcurrentBag with List for unload handlers registry with explicit locking,
- Eliminated phantom branches from async try-finally with await statements,
- Relaxed auto-property skip logic to improve coverage for records,
- Configuration parsing and CoverageConfiguration enhancements,
- Replaced legacy .sln files with modern .slnx format,
- Updated dependencies to latest stable releases across all packages.

### Fixed

- Fix silent zero coverage on .NET Framework that occurred since 8.0.0,
- Fix EndOfStreamException in coverage collection,
- Fix pattern matching 'or' synthetic branch detection,
- Fix FieldReference handling in delegate cache branch detection,
- Avoid unnecessary testhost restarts during test execution,
- Normalize Cobertura XML paths to forward slashes for consistency,
- Module restored atomically to prevent loaded assembly corruption,
- Unknown assembly fallback behavior and error handling,
- MTP validation tests infrastructure and test isolation issues,
- Remove skipping UnresolvableDependencies from preflight checks.

### Removed

- Legacy .sln solution files (replaced with .slnx format),
- Legacy projects and workflows,
- Documentation files (Changelog.md, GlobalTool.md, KnownIssues.md, MSBuildIntegration.md, VSTestIntegration.md, UnderstandingBranchCoverage.md, Troubleshooting.md, DeterministicBuild.md, etc.),
- Example projects for MSBuild and VSTest integrations,
- CodeQL GitHub Actions workflow (integrated into ci-pipeline.yml),
- Legacy dotnet.yml and other Azure Pipelines workflows,
- Legacy build scripts (scripts/build.ps1, scripts/test.ps1, scripts/report.ps1),
- .vscode/settings.json configuration,
- .devcontainer legacy configuration.

[11.1.0]: https://github.com/codebeltnet/coverlet/compare/v11.0.0...v11.1.0
[11.0.0]: https://github.com/codebeltnet/coverlet/compare/v10.1.2...v11.0.0
[10.1.2]: https://github.com/codebeltnet/coverlet/compare/v10.1.1...v10.1.2
[10.1.1]: https://github.com/codebeltnet/coverlet/compare/v10.1.0...v10.1.1
[10.1.0]: https://github.com/codebeltnet/coverlet/compare/v10.0.1...v10.1.0
[10.0.1]: https://github.com/codebeltnet/coverlet/compare/v10.0.0...v10.0.1
