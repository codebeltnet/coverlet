using System;
using System.Threading.Tasks;

namespace Coverlet.Core.Samples.Tests
{
  // Sample for https://github.com/coverlet-coverage/coverlet/issues/2085
  // With three or more catch handlers that await, the compiler picks the handler body
  // with a switch on a generated selector. The default arm of that switch can't be reached.
  public class AwaitedCatchDispatch
  {
    public async Task<int> ThreeHandlers(Exception error)
    {
      try { throw error; }
      catch (ArgumentNullException) { await Task.CompletedTask; return 1; }
      catch (ArgumentOutOfRangeException) { await Task.CompletedTask; return 2; }
      catch (InvalidOperationException) { await Task.CompletedTask; return 3; }
    }

    // A real switch in the same method is still counted.
    public async Task<int> ThreeHandlersAndSwitch(Exception error, int value)
    {
      try { throw error; }
      catch (ArgumentNullException) { await Task.CompletedTask; return 1; }
      catch (ArgumentOutOfRangeException) { await Task.CompletedTask; return 2; }
      catch (InvalidOperationException)
      {
        await Task.CompletedTask;
        switch (value)
        {
          case 0: return 3;
          case 1: return 4;
          case 2: return 5;
          default: return 6;
        }
      }
    }

    // A normal synchronous catch followed immediately by a user-written switch starting at case 1
    // must keep all switch branch points in both Debug and Release.
    public async Task<int> SyncCatchFollowedBySwitch(int value)
    {
      await Task.Yield();
      int code = value;
      try
      {
        if (code < 0)
        {
          throw new InvalidOperationException();
        }
      }
      catch (InvalidOperationException)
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

    // Three normal synchronous catches writing 1..3 to a user local followed by a switch starting at case 1
    // must keep all switch branch points.
    public async Task<int> ThreeSyncCatchesFollowedBySwitch(int value)
    {
      await Task.Yield();
      int code = value;
      try
      {
        if (code == -1) throw new ArgumentNullException();
        if (code == -2) throw new ArgumentOutOfRangeException();
        if (code == -3) throw new InvalidOperationException();
      }
      catch (ArgumentNullException) { code = 1; }
      catch (ArgumentOutOfRangeException) { code = 2; }
      catch (InvalidOperationException) { code = 3; }

      switch (code)
      {
        case 1: return 10;
        case 2: return 20;
        case 3: return 30;
        default: return 0;
      }
    }

    // Three normal synchronous catches writing 1..3 to a hoisted parameter followed by a switch starting at case 1
    // must keep all switch branch points.
    public async Task<int> ThreeSyncCatchesFollowedByParamSwitch(int value)
    {
      await Task.Yield();
      try
      {
        if (value == -1) throw new ArgumentNullException();
        if (value == -2) throw new ArgumentOutOfRangeException();
        if (value == -3) throw new InvalidOperationException();
      }
      catch (ArgumentNullException) { value = 1; }
      catch (ArgumentOutOfRangeException) { value = 2; }
      catch (InvalidOperationException) { value = 3; }

      switch (value)
      {
        case 1: return 10;
        case 2: return 20;
        case 3: return 30;
        default: return 0;
      }
    }
  }
}
