// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MS-PL license.
// See the LICENSE file in the project root for more information.
#nullable enable

using Microsoft.Extensions.DependencyInjection;

namespace MvvmCross.Binding.BindingContext
{
    /// <summary>
    /// Creates the binding contexts of views from the registered <see cref="IMvxBindingContext"/>.
    /// </summary>
    /// <remarks>
    /// A container keeps every disposable transient it creates for as long as the scope it
    /// was resolved from lives, and the host's services are the root scope, which lives as
    /// long as the app. A binding context resolved from them would stay alive, with its
    /// bindings and data context, long after its view is gone. Each context is therefore
    /// resolved from a scope of its own: nothing refers to that scope, so it is collected
    /// and leaves the context to the view that owns it.
    /// <para>
    /// The scope is never disposed, since that would dispose the context it just created.
    /// The container therefore does not dispose binding contexts when it is disposed
    /// itself; their owners clear the bindings, as views do when they are disposed.
    /// </para>
    /// </remarks>
    internal static class MvxBindingContextFactory
    {
        public static IMvxBindingContext Create(IServiceProvider services) =>
            OwnScope(services).GetRequiredService<IMvxBindingContext>();

        public static IMvxBindingContext? CreateOrDefault(IServiceProvider services) =>
            OwnScope(services).GetService<IMvxBindingContext>();

        // Services that cannot create scopes, such as a test double, are used as they are.
        private static IServiceProvider OwnScope(IServiceProvider services) =>
            services.GetService<IServiceScopeFactory>()?.CreateScope().ServiceProvider ?? services;
    }
}
