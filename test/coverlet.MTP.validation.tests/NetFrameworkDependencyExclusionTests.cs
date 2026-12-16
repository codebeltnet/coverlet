// Copyright (c) Toni Solarin-Sodara
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Text.Json;
using System.Xml.Linq;
using Xunit;

namespace Coverlet.MTP.validation.tests;

/// <summary>
/// End-to-end package validation tests verifying exact dependency exclusions on .NET Framework
/// where no <c>deps.json</c> manifest is generated.
/// </summary>
[Collection(nameof(MtpValidationTests))]
public class NetFrameworkDependencyExclusionTests : MtpValidationTestBase
{
  private const string NetFrameworkTfm = "net48";
  private const string DirectLibraryName = "Example.Shared.Product";
  private const string TransitiveLibraryName = "Example.Shared.Core";

  [Fact]
  public async Task NetFrameworkCoverage_ExcludesExternalTestDependenciesAndRetainsDirectAndTransitiveProjects()
  {
    Assert.SkipUnless(OperatingSystem.IsWindows(), "Test requires Windows");

    string testName = TestContext.Current.TestCase!.TestMethodName!;
    using var testProject = CreateNetFrameworkProject(testName);
    await BuildProjectAsync(testProject.SolutionPath);

    string testExecutablePath = Path.Combine(
      testProject.SolutionDirectory,
      "bin",
      TestProjectName,
      BuildConfiguration.ToLowerInvariant(),
      $"{TestProjectName}.exe");

    string workingDirectory = Path.GetDirectoryName(testExecutablePath)!;
    Assert.Empty(Directory.GetFiles(workingDirectory, "*.deps.json"));
    Assert.True(File.Exists(Path.Combine(workingDirectory, $"CoverletDependencyExclusions_{TestProjectName}")));

    // Verify Microsoft.TestPlatform.* and xunit.v3.assert are physically present in the output directory
    // so the test proves they are actively excluded rather than merely absent.
    Assert.True(File.Exists(Path.Combine(workingDirectory, "xunit.v3.assert.dll")));
    Assert.True(File.Exists(Path.Combine(workingDirectory, "Microsoft.TestPlatform.CoreUtilities.dll")));
    Assert.True(File.Exists(Path.Combine(workingDirectory, "Microsoft.TestPlatform.PlatformAbstractions.dll")));

    // Run twice to verify instrumentation restoration and repeated execution stability.
    for (int run = 1; run <= 2; run++)
    {
      string resultsSubDir = $"./results-run{run}";
      TestResult result = await RunNetFrameworkTestsWithCoverageAsync(
        testExecutablePath,
        $"--coverlet --coverlet-output-format json --coverlet-output-format opencover --results-directory {resultsSubDir}");

      TestContext.Current?.AddAttachment($"Run {run} Output", result.CombinedOutput);

      Assert.True(result.ExitCode == 0,
        $"Run {run}: Expected exit code 0 but got {result.ExitCode}.\n\n{result.CombinedOutput}");
      Assert.Contains("Passed!", result.StandardOutput);

      string runResultsDir = Path.Combine(workingDirectory, $"results-run{run}");
      string jsonFile = Assert.Single(Directory.GetFiles(runResultsDir, "coverage.*.json", SearchOption.AllDirectories));
      string openCoverFile = Assert.Single(Directory.GetFiles(runResultsDir, "coverage.opencover.*.xml", SearchOption.AllDirectories));

      using JsonDocument doc = JsonDocument.Parse(await File.ReadAllTextAsync(jsonFile, TestContext.Current!.CancellationToken));
      string[] jsonModules = [.. doc.RootElement.EnumerateObject().Select(p => p.Name).OrderBy(n => n, StringComparer.OrdinalIgnoreCase)];

      Assert.Equal([$"{TransitiveLibraryName}.dll", $"{DirectLibraryName}.dll"], jsonModules);

      XDocument openCoverDoc = XDocument.Load(openCoverFile);
      string[] openCoverModules = [.. openCoverDoc
        .Descendants("Module")
        .Select(m => m.Element("ModuleName")?.Value ?? string.Empty)
        .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)];

      Assert.Equal([TransitiveLibraryName, DirectLibraryName], openCoverModules);

      // Verify meaningful covered and uncovered sequence points and branches in both direct and transitive projects.
      foreach (string moduleName in new[] { TransitiveLibraryName, DirectLibraryName })
      {
        XElement module = openCoverDoc.Descendants("Module").Single(m => m.Element("ModuleName")?.Value == moduleName);
        int[] seqHits = [.. module.Descendants("SequencePoint").Select(sp => int.Parse(sp.Attribute("vc")!.Value))];
        int[] branchHits = [.. module.Descendants("BranchPoint").Select(bp => int.Parse(bp.Attribute("vc")!.Value))];

        Assert.Contains(seqHits, hits => hits > 0);
        Assert.Contains(seqHits, hits => hits == 0);
        Assert.Contains(branchHits, hits => hits > 0);
        Assert.Contains(branchHits, hits => hits == 0);

        // Verify all reported source files exist locally (no external /_/ dependency sources).
        string[] reportedFiles = [.. module.Descendants("File").Select(f => f.Attribute("fullPath")!.Value)];
        Assert.NotEmpty(reportedFiles);
        Assert.All(reportedFiles, filePath => Assert.True(File.Exists(filePath), $"Expected local source file to exist: {filePath}"));
      }
    }
  }

  [Fact]
  public async Task NetFrameworkCoverage_HonorsExplicitIncludeAndExcludeFilters()
  {
    Assert.SkipUnless(OperatingSystem.IsWindows(), "Test requires Windows");

    string testName = TestContext.Current.TestCase!.TestMethodName!;
    using var testProject = CreateNetFrameworkProject(testName);
    await BuildProjectAsync(testProject.SolutionPath);

    string testExecutablePath = Path.Combine(
      testProject.SolutionDirectory,
      "bin",
      TestProjectName,
      BuildConfiguration.ToLowerInvariant(),
      $"{TestProjectName}.exe");

    string workingDirectory = Path.GetDirectoryName(testExecutablePath)!;

    TestResult result = await RunNetFrameworkTestsWithCoverageAsync(
      testExecutablePath,
      $"--coverlet --coverlet-output-format json --coverlet-include \"[{DirectLibraryName}]*\" --results-directory ./results-include");

    TestContext.Current?.AddAttachment("Test Output", result.CombinedOutput);

    Assert.True(result.ExitCode == 0,
      $"Expected exit code 0 but got {result.ExitCode}.\n\n{result.CombinedOutput}");

    string jsonFile = Assert.Single(Directory.GetFiles(Path.Combine(workingDirectory, "results-include"), "coverage.*.json", SearchOption.AllDirectories));
    using JsonDocument doc = JsonDocument.Parse(await File.ReadAllTextAsync(jsonFile, TestContext.Current!.CancellationToken));
    string[] jsonModules = [.. doc.RootElement.EnumerateObject().Select(p => p.Name).OrderBy(n => n, StringComparer.OrdinalIgnoreCase)];

    Assert.Equal([$"{DirectLibraryName}.dll"], jsonModules);
  }

  [Fact]
  public async Task NetFrameworkCoverage_PublishedTestsKeepDependencyExclusions()
  {
    Assert.SkipUnless(OperatingSystem.IsWindows(), "Test requires Windows");

    string testName = TestContext.Current.TestCase!.TestMethodName!;
    using var testProject = CreateNetFrameworkProject(testName);
    string publishDirectory = Path.Combine(testProject.SolutionDirectory, "publish");
    await PublishTestProjectAsync(Path.Combine(testProject.TestProjectPath, $"{TestProjectName}.csproj"), publishDirectory);

    Assert.Empty(Directory.GetFiles(publishDirectory, "*.deps.json"));
    Assert.True(File.Exists(Path.Combine(publishDirectory, $"CoverletDependencyExclusions_{TestProjectName}")));
    Assert.True(File.Exists(Path.Combine(publishDirectory, "xunit.v3.assert.dll")));
    Assert.True(File.Exists(Path.Combine(publishDirectory, "Microsoft.TestPlatform.CoreUtilities.dll")));

    TestResult result = await RunNetFrameworkTestsWithCoverageAsync(
      Path.Combine(publishDirectory, $"{TestProjectName}.exe"),
      "--coverlet --coverlet-output-format json --results-directory ./results-publish");

    TestContext.Current?.AddAttachment("Test Output", result.CombinedOutput);

    Assert.True(result.ExitCode == 0,
      $"Expected exit code 0 but got {result.ExitCode}.\n\n{result.CombinedOutput}");

    string jsonFile = Assert.Single(Directory.GetFiles(Path.Combine(publishDirectory, "results-publish"), "coverage.*.json", SearchOption.AllDirectories));
    using JsonDocument doc = JsonDocument.Parse(await File.ReadAllTextAsync(jsonFile, TestContext.Current!.CancellationToken));
    string[] jsonModules = [.. doc.RootElement.EnumerateObject().Select(p => p.Name).OrderBy(n => n, StringComparer.OrdinalIgnoreCase)];

    Assert.Equal([$"{TransitiveLibraryName}.dll", $"{DirectLibraryName}.dll"], jsonModules);
  }

  private TestProjectInfo CreateNetFrameworkProject(string testName)
  {
    string artifactsTemp = Path.Combine(RepoRoot, "artifacts", "tmp", BuildConfiguration.ToLowerInvariant());
    Directory.CreateDirectory(artifactsTemp);

    string solutionPath = CreateSolutionDirectory(artifactsTemp, "MTP_NetFxDeps_", SanitizePathName(testName));
    string coreProjectPath = Path.Combine(solutionPath, TransitiveLibraryName);
    string productProjectPath = Path.Combine(solutionPath, DirectLibraryName);
    string testProjectPath = Path.Combine(solutionPath, TestProjectName);

    Directory.CreateDirectory(coreProjectPath);
    Directory.CreateDirectory(productProjectPath);
    Directory.CreateDirectory(testProjectPath);

    CreateNugetConfig(solutionPath);
    string coverletMtpVersion = GetCoverletMtpPackageVersion();

    CreateTransitiveLibraryProject(coreProjectPath);
    CreateDirectLibraryProject(productProjectPath);
    CreateNetFrameworkTestProject(testProjectPath, coverletMtpVersion);

    string solutionFile = Path.Combine(solutionPath, "TestSolution.sln");
    CreateThreeProjectSolutionFile(solutionFile);

    string outputPath = Path.Combine(solutionPath, "bin", TestProjectName, BuildConfiguration.ToLowerInvariant());
    return new TestProjectInfo(solutionFile, testProjectPath, outputPath, solutionPath);
  }

  private static void CreateTransitiveLibraryProject(string projectPath)
  {
    File.WriteAllText(Path.Combine(projectPath, $"{TransitiveLibraryName}.csproj"), """
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <LangVersion>latest</LangVersion>
    <IsPackable>false</IsPackable>
    <UseArtifactsOutput>true</UseArtifactsOutput>
    <ArtifactsPath>$(MSBuildThisFileDirectory)..</ArtifactsPath>
    <ManagePackageVersionsCentrally>false</ManagePackageVersionsCentrally>
  </PropertyGroup>
</Project>
""");

    File.WriteAllText(Path.Combine(projectPath, "CoreCalculator.cs"), """
namespace Example.Shared.Core;

public static class CoreCalculator
{
  public static int Classify(int value)
  {
    if (value > 0)
    {
      return value * 2;
    }

    return -1;
  }
}
""");
  }

  private static void CreateDirectLibraryProject(string projectPath)
  {
    string relativeCorePath = Path.Combine("..", TransitiveLibraryName, $"{TransitiveLibraryName}.csproj");
    File.WriteAllText(Path.Combine(projectPath, $"{DirectLibraryName}.csproj"), $$"""
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <LangVersion>latest</LangVersion>
    <IsPackable>false</IsPackable>
    <UseArtifactsOutput>true</UseArtifactsOutput>
    <ArtifactsPath>$(MSBuildThisFileDirectory)..</ArtifactsPath>
    <ManagePackageVersionsCentrally>false</ManagePackageVersionsCentrally>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="{{relativeCorePath}}" />
  </ItemGroup>
</Project>
""");

    File.WriteAllText(Path.Combine(projectPath, "ProductService.cs"), """
using Example.Shared.Core;

namespace Example.Shared.Product;

public sealed class ProductService
{
  public int Compute(int input)
  {
    if (input > 0)
    {
      return CoreCalculator.Classify(input) + 1;
    }

    return 0;
  }
}
""");
  }

  private static void CreateNetFrameworkTestProject(string testProjectPath, string coverletMtpVersion)
  {
    string relativeProductPath = Path.Combine("..", DirectLibraryName, $"{DirectLibraryName}.csproj");

    File.WriteAllText(Path.Combine(testProjectPath, $"{TestProjectName}.csproj"), $$"""
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>{{NetFrameworkTfm}}</TargetFramework>
    <LangVersion>latest</LangVersion>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
    <UseMicrosoftTestingPlatformRunner>true</UseMicrosoftTestingPlatformRunner>
    <TestingPlatformDotnetTestSupport>true</TestingPlatformDotnetTestSupport>
    <OutputType>Exe</OutputType>
    <ManagePackageVersionsCentrally>false</ManagePackageVersionsCentrally>
    <UseArtifactsOutput>true</UseArtifactsOutput>
    <ArtifactsPath>$(MSBuildThisFileDirectory)..</ArtifactsPath>
    <Deterministic>false</Deterministic>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="{{relativeProductPath}}" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="{{MtpPackageVersions.MicrosoftNETTestSdk}}" />
    <PackageReference Include="xunit.v3.mtp-v2" Version="{{MtpPackageVersions.XunitV3}}" />
    <PackageReference Include="xunit.runner.visualstudio" Version="{{MtpPackageVersions.XunitRunnerVisualstudio}}" />
    <PackageReference Include="Microsoft.Testing.Platform" Version="{{MtpPackageVersions.MicrosoftTestingPlatform}}" />
    <PackageReference Include="Codebelt.Coverlet.MTP" Version="{{coverletMtpVersion}}" />
    <PackageReference Include="Microsoft.NETFramework.ReferenceAssemblies" Version="1.0.3">
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
  </ItemGroup>
</Project>
""");

    File.WriteAllText(Path.Combine(testProjectPath, "ProductTests.cs"), """
using Example.Shared.Product;
using Xunit;

namespace TestProject;

public sealed class ProductTests
{
  [Fact]
  public void Compute_PositiveInput_ReturnsExpectedValue()
  {
    var service = new ProductService();
    Assert.Equal(11, service.Compute(5));
  }
}
""");
  }

  private static void CreateThreeProjectSolutionFile(string solutionFilePath)
  {
    string coreGuid = Guid.NewGuid().ToString("B").ToUpperInvariant();
    string productGuid = Guid.NewGuid().ToString("B").ToUpperInvariant();
    string testGuid = Guid.NewGuid().ToString("B").ToUpperInvariant();

    File.WriteAllText(solutionFilePath, $$"""
Microsoft Visual Studio Solution File, Format Version 12.00
# Visual Studio Version 17
VisualStudioVersion = 17.0.31903.59
MinimumVisualStudioVersion = 10.0.40219.1
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "{{TransitiveLibraryName}}", "{{TransitiveLibraryName}}\{{TransitiveLibraryName}}.csproj", "{{coreGuid}}"
EndProject
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "{{DirectLibraryName}}", "{{DirectLibraryName}}\{{DirectLibraryName}}.csproj", "{{productGuid}}"
EndProject
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "{{TestProjectName}}", "{{TestProjectName}}\{{TestProjectName}}.csproj", "{{testGuid}}"
EndProject
Global
	GlobalSection(SolutionConfigurationPlatforms) = preSolution
		Debug|Any CPU = Debug|Any CPU
		Release|Any CPU = Release|Any CPU
	EndGlobalSection
	GlobalSection(ProjectConfigurationPlatforms) = postSolution
		{{coreGuid}}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
		{{coreGuid}}.Debug|Any CPU.Build.0 = Debug|Any CPU
		{{coreGuid}}.Release|Any CPU.ActiveCfg = Release|Any CPU
		{{coreGuid}}.Release|Any CPU.Build.0 = Release|Any CPU
		{{productGuid}}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
		{{productGuid}}.Debug|Any CPU.Build.0 = Debug|Any CPU
		{{productGuid}}.Release|Any CPU.ActiveCfg = Release|Any CPU
		{{productGuid}}.Release|Any CPU.Build.0 = Release|Any CPU
		{{testGuid}}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
		{{testGuid}}.Debug|Any CPU.Build.0 = Debug|Any CPU
		{{testGuid}}.Release|Any CPU.ActiveCfg = Release|Any CPU
		{{testGuid}}.Release|Any CPU.Build.0 = Release|Any CPU
	EndGlobalSection
EndGlobal
""");
  }

  private async Task PublishTestProjectAsync(string projectFilePath, string publishDirectory)
  {
    var processStartInfo = new ProcessStartInfo
    {
      FileName = "dotnet",
      Arguments = $"publish \"{projectFilePath}\" -c {BuildConfiguration} -o \"{publishDirectory}\"",
      RedirectStandardOutput = true,
      RedirectStandardError = true,
      UseShellExecute = false,
      CreateNoWindow = true,
    };
    BuildProcessIsolation.Apply(processStartInfo);

    using var process = Process.Start(processStartInfo)!;
    Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
    Task<string> stderrTask = process.StandardError.ReadToEndAsync();

    await Task.WhenAll(stdoutTask, stderrTask, process.WaitForExitAsync());

    Assert.True(
      process.ExitCode == 0,
      $"Publish failed with exit code {process.ExitCode}.\n\nStdOut:\n{await stdoutTask}\n\nStdErr:\n{await stderrTask}");
  }

  private static async Task<TestResult> RunNetFrameworkTestsWithCoverageAsync(string testExecutablePath, string arguments)
  {
    string workingDirectory = Path.GetDirectoryName(testExecutablePath)!;

    var processStartInfo = new ProcessStartInfo
    {
      FileName = testExecutablePath,
      Arguments = arguments,
      RedirectStandardOutput = true,
      RedirectStandardError = true,
      UseShellExecute = false,
      CreateNoWindow = true,
      WorkingDirectory = workingDirectory,
    };

    using var process = Process.Start(processStartInfo)!;
    Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
    Task<string> stderrTask = process.StandardError.ReadToEndAsync();

    await process.WaitForExitAsync();
    await Task.WhenAll(stdoutTask, stderrTask);

    return new TestResult(process.ExitCode, await stdoutTask, await stderrTask);
  }
}
