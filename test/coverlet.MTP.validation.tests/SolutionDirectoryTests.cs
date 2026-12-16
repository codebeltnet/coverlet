// Copyright (c) Toni Solarin-Sodara
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics;
using Xunit;

namespace Coverlet.MTP.validation.tests;

public class SolutionDirectoryTests
{
    [Fact]
    public void CreateFallbackDirectoryName_KeepsThePreferredNameLength()
    {
        const string prefix = "MTP_NetFxDeps_";
        const string testName = "NetFrameworkTestProject_ExcludesThirdPartyDependen";

        string name = MtpValidationTestBase.CreateFallbackDirectoryName(prefix, testName, new DateTime(2026, 12, 16, 9, 5, 7, 42));

        Assert.Equal(prefix.Length + testName.Length, name.Length);
        Assert.Equal($"{prefix}{testName[..^10]}_090507042", name);
    }

    [Fact]
    public void CreateFallbackDirectoryName_KeepsPartOfAShortTestName()
    {
        string name = MtpValidationTestBase.CreateFallbackDirectoryName("MTP_", "Short", new DateTime(2026, 12, 16, 23, 59, 59, 999));

        Assert.Equal("MTP_S_235959999", name);
    }

    [Fact]
    public void BuildProcessIsolation_DisablesPersistentBuildProcesses()
    {
        ProcessStartInfo startInfo = BuildProcessIsolation.Apply(new ProcessStartInfo("dotnet", "build"));

        Assert.Equal("1", startInfo.Environment["MSBUILDDISABLENODEREUSE"]);
        Assert.Equal("0", startInfo.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"]);
    }
}
