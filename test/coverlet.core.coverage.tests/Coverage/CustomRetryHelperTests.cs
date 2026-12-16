// Copyright (c) Toni Solarin-Sodara
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.IO;
using Coverlet.Core.Tests;
using Xunit;

namespace Coverlet.CoreCoverage.Tests
{
  public class CustomRetryHelperTests
  {
    [Theory]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    public void Do_SuppressesFileAccessFailures_InsideRestoreScope(Type exceptionType)
    {
      var retryHelper = new CustomRetryHelper();
      int attempts = 0;

      using (CustomRetryHelper.EnterRestoreScope())
      {
        string result = retryHelper.Do<string>(() =>
        {
          attempts++;
          throw (Exception)Activator.CreateInstance(exceptionType, "Access to the path is denied.");
        }, () => TimeSpan.Zero, maxAttemptCount: 3);

        Assert.Null(result);
      }

      Assert.Equal(1, attempts);
      Assert.False(CustomRetryHelper.IsRestoring);
    }

    [Fact]
    public void Do_ThrowsAggregateException_OutsideRestoreScope_EvenWhenTraceMentionsRestore()
    {
      var retryHelper = new CustomRetryHelper();
      int attempts = 0;

      AggregateException exception = Assert.Throws<AggregateException>(() => retryHelper.Do<string>(() =>
      {
        attempts++;
        throw new UnauthorizedAccessException("RestoreOriginalModule: access to the path is denied.");
      }, () => TimeSpan.Zero, maxAttemptCount: 3));

      Assert.Equal(3, attempts);
      Assert.Equal(3, exception.InnerExceptions.Count);
    }

    [Fact]
    public void Do_RethrowsDirectoryNotFound_InsideRestoreScope()
    {
      var retryHelper = new CustomRetryHelper();

      using (CustomRetryHelper.EnterRestoreScope())
      {
        Assert.Throws<DirectoryNotFoundException>(() => retryHelper.Do<string>(
          () => throw new DirectoryNotFoundException(), () => TimeSpan.Zero, maxAttemptCount: 3));
      }
    }

    [Fact]
    public void EnterRestoreScope_IsNestedAndScopedToCurrentThread()
    {
      Assert.False(CustomRetryHelper.IsRestoring);

      using (CustomRetryHelper.EnterRestoreScope())
      {
        IDisposable inner = CustomRetryHelper.EnterRestoreScope();
        inner.Dispose();
        inner.Dispose();
        Assert.True(CustomRetryHelper.IsRestoring);

        bool otherThreadRestoring = true;
        var thread = new System.Threading.Thread(() => otherThreadRestoring = CustomRetryHelper.IsRestoring);
        thread.Start();
        thread.Join();
        Assert.False(otherThreadRestoring);
      }

      Assert.False(CustomRetryHelper.IsRestoring);
    }
  }
}
