// Remember to use full name because adding new using directives change line numbers

namespace Coverlet.Core.CoverageSamples.Tests
{
  // https://github.com/coverlet-coverage/coverlet/issues/2085
  public class AwaitedCatchDispatch
  {
    public async System.Threading.Tasks.Task<int> ThreeHandlers(System.Exception error)
    {
      try { throw error; }
      catch (System.ArgumentNullException) { await System.Threading.Tasks.Task.CompletedTask; return 1; }
      catch (System.ArgumentOutOfRangeException) { await System.Threading.Tasks.Task.CompletedTask; return 2; }
      catch (System.InvalidOperationException) { await System.Threading.Tasks.Task.CompletedTask; return 3; }
    }
  }

  public class SyncCatchFollowedBySwitchSample
  {
    public async System.Threading.Tasks.Task<int> Execute(int value)
    {
      await System.Threading.Tasks.Task.Yield();
      int code = value;
      try
      {
        if (code < 0)
        {
          throw new System.InvalidOperationException();
        }
      }
      catch (System.InvalidOperationException)
      {
        code = 1;
      }

      switch (code)
      {
        case 1: return 10;
        case 2: return 20;
        case 3: return 30;
        default: return 0;
      }
    }
  }
}
