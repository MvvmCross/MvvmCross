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
    /// A scope that produced a context is never disposed, since that would dispose the
    /// context with it, and nothing tells the factory when a view is done with its context.
    /// The container therefore does not dispose binding contexts when it is disposed itself;
    /// their owners clear the bindings, as views do when they are disposed. The same holds
    /// for disposable services an app-registered context takes from the container: they
    /// belong to that scope, so such a context releases them itself.
    /// </para>
    /// </remarks>
    internal static class MvxBindingContextFactory
    {
        public static IMvxBindingContext Create(IServiceProvider services) =>
            Resolve(services, static owner => owner.GetRequiredService<IMvxBindingContext>())!;

        public static IMvxBindingContext? CreateOrDefault(IServiceProvider services) =>
            Resolve(services, static owner => owner.GetService<IMvxBindingContext>());

        private static IMvxBindingContext? Resolve(
            IServiceProvider services,
            Func<IServiceProvider, IMvxBindingContext?> resolve)
        {
            // Services that cannot create scopes, such as a test double, are used as they are.
            var scope = services.GetService<IServiceScopeFactory>()?.CreateScope();
            if (scope == null)
                return resolve(services);

            IMvxBindingContext? context = null;
            try
            {
                context = resolve(scope.ServiceProvider);
                return context;
            }
            finally
            {
                // A scope that produced no context has nothing a view will keep, so it is
                // disposed with whatever it created on the way.
                if (context == null)
                    scope.Dispose();
            }
        }
    }
}
