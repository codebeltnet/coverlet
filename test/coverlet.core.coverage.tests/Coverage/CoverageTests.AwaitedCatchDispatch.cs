// Copyright (c) Toni Solarin-Sodara
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.IO;
using System.Threading.Tasks;
using Coverlet.Core.CoverageSamples.Tests;
using Coverlet.Core.Tests;
using Coverlet.Tests.Utils;
using Xunit;

namespace Coverlet.CoreCoverage.Tests
{
  public partial class CoverageTests
  {
    [Fact]
    public void AwaitedCatchDispatch_Issue2085()
    {
      string path = Path.GetTempFileName();
      try
      {
        FunctionExecutor.Run(async (string[] pathSerialize) =>
        {
          await TestInstrumentationHelper.Run<AwaitedCatchDispatch>(async instance =>
                  {
                    Assert.Equal(1, await (Task<int>)instance.ThreeHandlers(new ArgumentNullException()));
                    Assert.Equal(2, await (Task<int>)instance.ThreeHandlers(new ArgumentOutOfRangeException()));
                    Assert.Equal(3, await (Task<int>)instance.ThreeHandlers(new InvalidOperationException()));

                  }, persistPrepareResultToFile: pathSerialize[0]);
          return 0;
        }, [path]);

        TestInstrumentationHelper.GetCoverageResult(path)
        .Document("Instrumentation.AwaitedCatchDispatch.cs")
        .AssertLinesCoveredAllBut(BuildConfiguration.Debug | BuildConfiguration.Release)
        .ExpectedTotalNumberOfBranches(0);
      }
      finally
      {
        File.Delete(path);
      }
    }

    [Fact]
    public void SyncCatchFollowedByUserSwitch_PreservesSwitchBranches()
    {
      string path = Path.GetTempFileName();
      try
      {
        FunctionExecutor.Run(async (string[] pathSerialize) =>
        {
          await TestInstrumentationHelper.Run<SyncCatchFollowedBySwitchSample>(async instance =>
                  {
                    Assert.Equal(10, await (Task<int>)instance.Execute(-1));
                    Assert.Equal(20, await (Task<int>)instance.Execute(2));
                  }, persistPrepareResultToFile: pathSerialize[0]);
          return 0;
        }, [path]);

        // 2 branch points from `if (code < 0)` (both covered) + 4 branch points from `switch (code)` (default=0, case 1=1, case 2=1, case 3=0).
        // In Release, Roslyn attaches a hidden sequence point to `switch (code)` so the switch maps to the preceding catch-closing line 33.
        TestInstrumentationHelper.GetCoverageResult(path)
        .Document("Instrumentation.AwaitedCatchDispatch.cs")
        .AssertBranchesCovered(BuildConfiguration.Debug, (25, 0, 1), (25, 1, 1), (35, 2, 0), (35, 3, 1), (35, 4, 1), (35, 5, 0))
        .AssertBranchesCovered(BuildConfiguration.Release, (25, 0, 1), (25, 1, 1), (33, 2, 0), (33, 3, 1), (33, 4, 1), (33, 5, 0))
        .ExpectedTotalNumberOfBranches(2);
      }
      finally
      {
        File.Delete(path);
      }
    }
  }
}
