// Copyright (c) Toni Solarin-Sodara
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace Coverlet.MTP.validation.tests;

/// <summary>
/// Keeps the <c>dotnet</c> build commands started by the validation tests from leaving persistent build processes behind.
/// A reused MSBuild node or MSBuild server keeps the task assemblies it loaded from a generated solution's package folder
/// open, which blocks deleting that solution directory on the next run.
/// </summary>
internal static class BuildProcessIsolation
{
    /// <summary>Applies the isolation settings to a <c>dotnet</c> build, restore, clean or publish start info.</summary>
    internal static ProcessStartInfo Apply(ProcessStartInfo startInfo)
    {
        startInfo.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        startInfo.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0";
        return startInfo;
    }
}
