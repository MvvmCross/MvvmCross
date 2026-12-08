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
/// <remarks>
/// Configurators run when the registry is first resolved, after the binding builder's
/// <c>FillTargetFactories</c> (including any callback passed to <c>AddMvxBindings</c>), in the
/// order they were registered. A factory registered for the same target type and name replaces
/// the earlier one, so to override a plugin's binding, register a configurator after the plugin.
/// </remarks>
public interface IConfigureMvxTargetBindings
{
    /// <summary>Called during binding initialisation to register target binding factories.</summary>
    void Register(IMvxTargetBindingFactoryRegistry registry);
}
