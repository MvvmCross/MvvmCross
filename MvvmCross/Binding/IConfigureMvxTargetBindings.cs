// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MS-PL license.
// See the LICENSE file in the project root for more information.
#nullable enable

using MvvmCross.Binding.Bindings.Target.Construction;

namespace MvvmCross.Binding;

/// <summary>
/// Implement this interface and register it as a service to have target binding factories
/// registered into <see cref="IMvxTargetBindingFactoryRegistry"/> when the binding system initialises.
/// Multiple registrations are supported and all will be applied.
/// </summary>
public interface IConfigureMvxTargetBindings
{
    /// <summary>Called during binding initialisation to register target binding factories.</summary>
    void Register(IMvxTargetBindingFactoryRegistry registry);
}
