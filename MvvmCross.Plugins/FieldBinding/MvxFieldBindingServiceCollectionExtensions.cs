// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MS-PL license.
// See the LICENSE file in the project root for more information.
#nullable enable

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using MvvmCross.Binding.Bindings.Source.Construction;

namespace MvvmCross.Plugin.FieldBinding;

/// <summary>
/// Extension methods for registering the MvvmCross FieldBinding plugin.
/// </summary>
public static class MvxFieldBindingServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="MvxFieldSourceBindingFactoryExtension"/> as an
    /// <see cref="IMvxSourceBindingFactoryExtension"/>, which the binding system adds to
    /// <see cref="IMvxSourceBindingFactoryExtensionHost"/> when it initialises.
    /// </summary>
    [RequiresUnreferencedCode("MvxFieldBinding requires unreferenced code")]
    public static IServiceCollection AddMvxFieldBinding(this IServiceCollection services)
    {
        services.AddSingleton<IMvxSourceBindingFactoryExtension, MvxFieldSourceBindingFactoryExtension>();
        return services;
    }
}
