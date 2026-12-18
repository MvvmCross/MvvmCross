// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MS-PL license.
// See the LICENSE file in the project root for more information.
#nullable enable

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MvvmCross.Binding;
using MvvmCross.Binding.Bindings.Target.Construction;
using MvvmCross.Plugin.Color.Platforms.Android.BindingTargets;
using MvvmCross.UI;

namespace MvvmCross.Plugin.Color.Platforms.Android;

/// <summary>
/// Extension methods for registering the MvvmCross Color plugin on Android.
/// </summary>
public static class MvxColorAndroidServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="MvxAndroidColor"/> as <see cref="IMvxNativeColor"/>,
    /// adds the common Color value converters and the <c>BackgroundColor</c> and
    /// <c>TextColor</c> target bindings.
    /// </summary>
    public static IServiceCollection AddMvxColor(this IServiceCollection services)
    {
        services.TryAddSingleton<IMvxNativeColor, MvxAndroidColor>();
        services.AddMvxColorConverters();
        services.AddSingleton<IConfigureMvxTargetBindings, MvxColorTargetBindingRegistration>();
        return services;
    }

    private sealed class MvxColorTargetBindingRegistration : IConfigureMvxTargetBindings
    {
        public void Register(IMvxTargetBindingFactoryRegistry registry)
            => MvxDefaultColorBindingSet.RegisterBindings(registry);
    }
}
