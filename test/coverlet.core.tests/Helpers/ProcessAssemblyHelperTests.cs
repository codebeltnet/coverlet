// Copyright (c) Toni Solarin-Sodara
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.IO;
using Coverlet.Core.Helpers;
using Microsoft.Extensions.DependencyModel;
using Xunit;

namespace Coverlet.Core.Tests.Helpers
{
  public class ProcessAssemblyHelperTests
  {
    private readonly ProcessAssemblyHelper _sut = new();

    [Fact]
    public void WhenGetLoadedAssemblyNamesThenReturnsNonEmptyList()
    {
      IReadOnlyList<string> result = _sut.GetLoadedAssemblyNames("SomeOtherAssembly");

      Assert.NotEmpty(result);
    }

    [Fact]
    public void WhenGetLoadedAssemblyNamesThenExcludesTestAssembly()
    {
      string testAssemblyName = "coverlet.core.tests";

      IReadOnlyList<string> result = _sut.GetLoadedAssemblyNames(testAssemblyName);

      Assert.DoesNotContain(testAssemblyName, result, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void WhenGetLoadedAssemblyNamesThenExcludesTestAssemblyCaseInsensitive()
    {
      IReadOnlyList<string> result = _sut.GetLoadedAssemblyNames("COVERLET.CORE.TESTS");

      Assert.DoesNotContain("coverlet.core.tests", result, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void WhenGetLoadedAssemblyNamesThenNoDuplicates()
    {
      IReadOnlyList<string> result = _sut.GetLoadedAssemblyNames("SomeOtherAssembly");

      var unique = new HashSet<string>(result, StringComparer.OrdinalIgnoreCase);
      Assert.Equal(unique.Count, result.Count);
    }

    [Fact]
    public void WhenGetLoadedAssemblyNamesThenAllNamesAreNonEmpty()
    {
      IReadOnlyList<string> result = _sut.GetLoadedAssemblyNames("SomeOtherAssembly");

      Assert.All(result, name => Assert.False(string.IsNullOrWhiteSpace(name)));
    }

    [Fact]
    public void WhenGetLoadedAssemblyNamesWithEmptyStringThenThrowsArgumentException()
    {
      Assert.Throws<ArgumentException>(() => _sut.GetLoadedAssemblyNames(string.Empty));
    }

    [Fact]
    public void WhenGetLoadedAssemblyNamesWithWhitespaceThenThrowsArgumentException()
    {
      Assert.Throws<ArgumentException>(() => _sut.GetLoadedAssemblyNames("   "));
    }

    [Theory]
    // Single segment — exact
    [InlineData("xunit", "[xunit]*")]
    // Two segments — exact
    [InlineData("ReportGenerator.Mtp", "[ReportGenerator.Mtp]*")]
    // Two segments — exact
    [InlineData("coverlet.core", "[coverlet.core]*")]
    // Longer names must also match only the discovered assembly.
    [InlineData("xunit.v3.core", "[xunit.v3.core]*")]
    [InlineData("xunit.runner.utility", "[xunit.runner.utility]*")]
    [InlineData("Microsoft.Testing.Platform", "[Microsoft.Testing.Platform]*")]
    [InlineData("Microsoft.Extensions.Configuration.Binder", "[Microsoft.Extensions.Configuration.Binder]*")]
    [InlineData("Codebelt.Extensions.Xunit", "[Codebelt.Extensions.Xunit]*")]
    [InlineData("Microsoft.Testing.Extensions.MSBuild", "[Microsoft.Testing.Extensions.MSBuild]*")]
    [InlineData("MSS.Tools.xUnit", "[MSS.Tools.xUnit]*")]
    [InlineData("MSS.Tools.xUnit-Runner", "[MSS.Tools.xUnit-Runner]*")]
    public void WhenToExcludeFilterThenReturnsCorrectPattern(string assemblyName, string expectedFilter)
    {
      string result = ProcessAssemblyHelper.ToExcludeFilter(assemblyName);

      Assert.Equal(expectedFilter, result);
    }

    [Theory]
    // An exact filter that is already covered by a wildcard should be pruned.
    [InlineData(new[] { "[coverlet.*]*", "[coverlet.core]*" }, new[] { "[coverlet.*]*" })]
    // A wildcard is not pruned by itself.
    [InlineData(new[] { "[coverlet.*]*" }, new[] { "[coverlet.*]*" })]
    // An exact filter not covered by any wildcard is kept.
    [InlineData(new[] { "[coverlet.*]*", "[Serilog]*" }, new[] { "[coverlet.*]*", "[Serilog]*" })]
    // Deeper exact filter covered by parent wildcard.
    [InlineData(new[] { "[Microsoft.Extensions.*]*", "[Microsoft.Extensions.Logging]*" }, new[] { "[Microsoft.Extensions.*]*" })]
    // Exact filter where no matching wildcard exists is kept.
    [InlineData(new[] { "[xunit.v3.*]*", "[System.Runtime]*" }, new[] { "[xunit.v3.*]*", "[System.Runtime]*" })]
    public void WhenPruneRedundantFiltersThenRemovesExactFiltersCoveredByWildcard(string[] input, string[] expected)
    {
      IEnumerable<string> result = ProcessAssemblyHelper.PruneRedundantFilters(input);

      Assert.Equal(expected, result);
    }

    [Fact]
    public void WhenGetLoadedAssemblyNamesThenContainsKnownAssembly()
    {
      // Derive the expected name from a type that is definitely in the test process,
      // so this test stays valid if the xUnit package or assembly name ever changes.
      string expectedAssemblyName = typeof(FactAttribute).Assembly.GetName().Name!;

      IReadOnlyList<string> result = _sut.GetLoadedAssemblyNames("SomeOtherAssembly");

      Assert.Contains(expectedAssemblyName, result, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void WhenGetDepsJsonAssemblyNamesThenReturnsRuntimeAssemblyNamesAndSkipsProjectLibraries()
    {
      string testModuleDirectory = AppContext.BaseDirectory;
      string testAssemblyName = Path.GetFileNameWithoutExtension(typeof(ProcessAssemblyHelperTests).Assembly.Location);

      IReadOnlyList<string> result = _sut.GetDepsJsonAssemblyNames(testModuleDirectory, testAssemblyName);

      Assert.NotEmpty(result);
      Assert.Contains(typeof(FactAttribute).Assembly.GetName().Name!, result, StringComparer.OrdinalIgnoreCase);
      Assert.DoesNotContain(testAssemblyName, result, StringComparer.OrdinalIgnoreCase);

      var unique = new HashSet<string>(result, StringComparer.OrdinalIgnoreCase);
      Assert.Equal(unique.Count, result.Count);

      IReadOnlySet<string> projectRuntimeLibraries = GetProjectRuntimeLibraryNames(testModuleDirectory);
      Assert.NotEmpty(projectRuntimeLibraries);
      Assert.All(projectRuntimeLibraries, projectName =>
        Assert.DoesNotContain(projectName, result, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void WhenDepsJsonIsAbsentAndDependencyManifestExistsThenReturnsExactDependencyNames()
    {
      string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
      Directory.CreateDirectory(directory);
      try
      {
        File.WriteAllLines(Path.Combine(directory, "CoverletDependencyExclusions_MyTests"), [
          "xunit.v3.assert",
          "Microsoft.TestPlatform.CoreUtilities",
          "Microsoft.TestPlatform.PlatformAbstractions.dll",
          "Example.Shared.Dependency",
          "MyTests",
          "  ",
          "_._",
          "_"
        ]);

        // Unrelated test project manifest in the same directory must not leak into MyTests.
        File.WriteAllLines(Path.Combine(directory, "CoverletDependencyExclusions_OtherTests"), [
          "Example.Shared.Product"
        ]);

        IReadOnlyList<string> result = _sut.GetDepsJsonAssemblyNames(directory, "MyTests");

        Assert.Contains("xunit.v3.assert", result, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("Microsoft.TestPlatform.CoreUtilities", result, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("Microsoft.TestPlatform.PlatformAbstractions", result, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("Example.Shared.Dependency", result, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("MyTests", result, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Example.Shared.Product", result, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("_._", result, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("_", result, StringComparer.OrdinalIgnoreCase);
      }
      finally
      {
        Directory.Delete(directory, recursive: true);
      }
    }

    [Fact]
    public void WhenDepsJsonAndDependencyManifestBothExistThenProjectLibrariesTakePrecedence()
    {
      string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
      Directory.CreateDirectory(directory);
      try
      {
        File.WriteAllText(Path.Combine(directory, "MyTests.deps.json"), """
          {
            "runtimeTarget": { "name": ".NETCoreApp,Version=v10.0" },
            "targets": {
              ".NETCoreApp,Version=v10.0": {
                "MyTests/1.0.0": { "runtime": { "MyTests.dll": {} } },
                "Example.Shared.Product/1.0.0": { "runtime": { "Example.Shared.Product.dll": {} } }
              }
            },
            "libraries": {
              "MyTests/1.0.0": { "type": "project", "serviceable": false, "sha512": "" },
              "Example.Shared.Product/1.0.0": { "type": "project", "serviceable": false, "sha512": "" }
            }
          }
          """);
        File.WriteAllLines(Path.Combine(directory, "CoverletDependencyExclusions_MyTests"), [
          "Example.Shared.Product",
          "xunit.v3.assert"
        ]);

        IReadOnlyList<string> result = _sut.GetDepsJsonAssemblyNames(directory, "MyTests");

        Assert.Contains("xunit.v3.assert", result, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Example.Shared.Product", result, StringComparer.OrdinalIgnoreCase);
      }
      finally
      {
        Directory.Delete(directory, recursive: true);
      }
    }

    [Fact]
    public void WhenNoDependencyManifestExistsThenReturnsEmptyList()
    {
      string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
      Directory.CreateDirectory(directory);
      try
      {
        IReadOnlyList<string> result = _sut.GetDepsJsonAssemblyNames(directory, "MyTests");

        Assert.Empty(result);
      }
      finally
      {
        Directory.Delete(directory, recursive: true);
      }
    }

    private static IReadOnlySet<string> GetProjectRuntimeLibraryNames(string testModuleDirectory)
    {
      var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
      using var reader = new DependencyContextJsonReader();

      foreach (string depsFile in Directory.EnumerateFiles(testModuleDirectory, "*.deps.json"))
      {
        using FileStream stream = File.OpenRead(depsFile);
        DependencyContext context = reader.Read(stream);

        foreach (RuntimeLibrary lib in context.RuntimeLibraries)
        {
          if (lib.Type.Equals("project", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(lib.Name))
          {
            names.Add(lib.Name);
          }
        }
      }

      return names;
    }
  }
}
