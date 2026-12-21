// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MS-PL license.
// See the LICENSE file in the project root for more information.

#nullable enable

using System.Diagnostics.CodeAnalysis;
using Android.Runtime;
using Android.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MvvmCross.Hosting;
using MvvmCross.Logging;
using MvvmCross.ViewModels;

namespace MvvmCross.Platforms.Android.Views;

[Register("mvvmcross.platforms.android.views.MvxStartActivity")]
[RequiresUnreferencedCode("MvxBindings require unreferenced code")]
public abstract class MvxStartActivity
    : MvxActivity
{
    protected const int NoContent = 0;

    // Static, as the activity can be recreated while the app start it began is still running.
    private static Task? _runningStart;

    private readonly int _resourceId;

    private Bundle? _bundle;

    public new MvxNullViewModel? ViewModel
    {
        get { return base.ViewModel as MvxNullViewModel; }
        set { base.ViewModel = value; }
    }

    protected MvxStartActivity(int resourceId = NoContent)
    {
        RegisterSetup();
        _resourceId = resourceId;
    }

    protected MvxStartActivity(IntPtr javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer)
    {
    }

    protected virtual void RequestWindowFeatures()
    {
        RequestWindowFeature(WindowFeatures.NoTitle);
    }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        RequestWindowFeatures();

        _bundle = savedInstanceState;

        base.OnCreate(savedInstanceState);

        if (_resourceId != NoContent)
        {
            // Set our view from the "splash" layout resource
            // Be careful to use non-binding inflation
            var content = LayoutInflater.Inflate(_resourceId, null);
            SetContentView(content);
        }
    }

#pragma warning disable AsyncFixer01, AsyncFixer03
    protected override async void OnResume()
    {
        base.OnResume();
        try
        {
            await RunAppStartAsync(_bundle);
        }
        catch (Exception ex)
        {
            MvxLogHost.Default?.Log(LogLevel.Critical,
                ex, "Unhandled exception during MvvmCross app startup");
            throw;
        }
    }
#pragma warning restore AsyncFixer01, AsyncFixer03

    protected virtual async Task RunAppStartAsync(Bundle? bundle)
    {
        IMvxAppStart? startup;
        if ((startup = MvxHost.Current?.Services.GetService<IMvxAppStart>()) != null)
        {
            if (!startup.IsStarted)
            {
                await BeginStart(startup, GetAppStartHint(bundle));
            }
            else
            {
                if (_runningStart is { IsCompleted: false } runningStart)
                {
                    // Finishing while the start is still running would leave the app without an
                    // activity to show the first view model from. WhenAny does not rethrow a
                    // failed start, which the activity that began it reports.
                    await Task.WhenAny(runningStart);
                }

                // An instance recreated or closed while it waited is already gone.
                if (!IsFinishing && !IsDestroyed)
                {
                    Finish();
                }
            }
        }
    }

    private static Task BeginStart(IMvxAppStart startup, object? hint)
    {
        return _runningStart = startup.StartAsync(hint);
    }

    protected virtual object? GetAppStartHint(object? hint = null)
    {
        return hint;
    }

    protected virtual void RegisterSetup()
    {
    }
}
