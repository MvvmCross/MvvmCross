// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MS-PL license.
// See the LICENSE file in the project root for more information.

#nullable enable

using MvvmCross.Hosting;
using MvvmCross.Tests;

namespace MvvmCross.UnitTest.Testing;

[NotInParallel]
public class MvxIoCSupportingTestTests
{
    private interface IFirst;
    private interface ISecond;
    private sealed class First : IFirst;
    private sealed class Second : ISecond;

    [Test]
    public async Task A_registration_is_resolvable_while_another_thread_reads_the_host()
    {
        var test = new MvxIoCSupportingTest();
        using var stop = new CancellationTokenSource();
        var reader = Task.Run(() =>
        {
            while (!stop.IsCancellationRequested)
            {
                try
                {
                    MvxHost.Current?.Services.GetService(typeof(IFirst));
                }
                catch (ObjectDisposedException)
                {
                    // The test thread disposes a provider this thread may still be using.
                }
            }
        });

        var missing = 0;
        for (var i = 0; i < 100_000; i++)
        {
            test.ClearAll();
            test.Ioc.RegisterSingleton<IFirst>(new First());
            test.Ioc.RegisterSingleton<ISecond>(new Second());
            if (test.Ioc.GetService(typeof(ISecond)) == null)
                missing++;
        }

        await stop.CancelAsync();
        await reader;
        test.Reset();

        await Assert.That(missing).IsEqualTo(0);
    }
}
