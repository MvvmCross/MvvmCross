// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MS-PL license.
// See the LICENSE file in the project root for more information.

using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MvvmCross.Binding;
using MvvmCross.Core;
using MvvmCross.Hosting;

namespace MvvmCross.Tests
{
    /// <summary>
    /// Base class for unit tests that need a configured MvvmCross DI container.
    /// Replaces the old <c>MvxIoCProvider</c>-based setup with Microsoft.Extensions.DependencyInjection.
    /// </summary>
    public class MvxIoCSupportingTest
    {
        // Framework code reads the provider through MvxHost.TestServiceProviderAccessor from any
        // thread, so a background thread can build it while the test thread is registering. Building,
        // invalidating and registering hold this lock, so a build never reads the collection while it
        // changes, and a build made before a registration is never kept after it.
        private readonly object _servicesLock = new();
        private ServiceCollection _serviceCollection = new();
        private IServiceProvider? _serviceProvider;

        /// <summary>
        /// The built service provider. Built lazily on first access after <see cref="ClearAll"/> or <see cref="Setup"/>.
        /// </summary>
        public IServiceProvider Services
        {
            get
            {
                lock (_servicesLock)
                {
                    if (_serviceProvider == null)
                        BuildServices();
                    return _serviceProvider!;
                }
            }
        }

        /// <summary>
        /// The mutable service collection. Add registrations here before any service is resolved.
        /// </summary>
        public IServiceCollection ServiceCollection => _serviceCollection;

        /// <summary>
        /// Compatibility shim — allows test code written against the old <c>IMvxIoCProvider</c> API
        /// to continue working by translating registrations into the underlying <see cref="ServiceCollection"/>.
        /// </summary>
        public MvxTestServiceLocator Ioc { get; private set; } = null!;

        public void Setup()
        {
            ClearAll();
        }

        public void Reset()
        {
            lock (_servicesLock)
            {
                (_serviceProvider as IDisposable)?.Dispose();
                _serviceProvider = null;
                _serviceCollection = new ServiceCollection();
                Ioc = new MvxTestServiceLocator(this);
                MvxHost.ResetForTesting();
                // Expose a lazy service provider accessor so framework code (e.g. MvxBindingSingletonCache)
                // can resolve services even when BuildServices() hasn't been called explicitly yet.
                MvxHost.TestServiceProviderAccessor = () => Services;
            }
        }

        public virtual void ClearAll()
        {
            // Setup adds to the collection directly, so it holds the lock until the registrations are
            // complete; a build on another thread would otherwise see only part of them, or be kept.
            lock (_servicesLock)
            {
                Reset();
                InitializeMvxSettings();
                AdditionalSetup();
            }
        }

        /// <summary>
        /// Explicitly builds the <see cref="Services"/> provider and sets <see cref="MvxHost.Current"/>.
        /// Called automatically on first access to <see cref="Services"/> if not called manually.
        /// </summary>
        public void BuildServices()
        {
            lock (_servicesLock)
            {
                _serviceProvider = _serviceCollection.BuildServiceProvider();
                MvxHost.InitializeForTesting(_serviceProvider);
            }
        }

        /// <summary>
        /// Invalidates the built service provider so it will be rebuilt on next <see cref="Services"/> access.
        /// Called by <see cref="MvxTestServiceLocator"/> when new registrations are added after build.
        /// </summary>
        internal void InvalidateServiceProvider()
        {
            lock (_servicesLock)
            {
                if (_serviceProvider == null) return;
                (_serviceProvider as IDisposable)?.Dispose();
                _serviceProvider = null;
                MvxHost.ResetForTesting();
                MvxHost.TestServiceProviderAccessor = () => Services;
            }
        }

        /// <summary>
        /// Invalidates the built service provider and adds a registration as one step, so no build on
        /// another thread can come between them.
        /// </summary>
        internal void Register(Action<IServiceCollection> register)
        {
            lock (_servicesLock)
            {
                InvalidateServiceProvider();
                register(_serviceCollection);
            }
        }

        protected virtual void InitializeMvxSettings()
        {
            _serviceCollection.TryAddSingleton<IMvxSettings, MvxSettings>();
            // Register binding singleton cache so binding tests work without calling BuildServices() first.
            _serviceCollection.TryAddSingleton<IMvxBindingSingletonCache, MvxBindingSingletonCache>();
        }

        protected virtual void AdditionalSetup()
        {
        }

        public void SetInvariantCulture()
        {
            var invariantCulture = CultureInfo.InvariantCulture;
            CultureInfo.DefaultThreadCurrentCulture = invariantCulture;
            CultureInfo.DefaultThreadCurrentUICulture = invariantCulture;
        }
    }

    /// <summary>
    /// Compatibility shim that translates old <c>IMvxIoCProvider</c>-style registration calls
    /// into <see cref="IServiceCollection"/> registrations.
    /// This allows existing tests to migrate incrementally.
    /// </summary>
    public sealed class MvxTestServiceLocator : IServiceProvider
    {
        private readonly MvxIoCSupportingTest _host;

        internal MvxTestServiceLocator(MvxIoCSupportingTest host)
        {
            _host = host;
        }

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => _host.Services.GetService(serviceType);

        /// <summary>Registers a singleton instance.</summary>
        public void RegisterSingleton<TInterface>(TInterface instance)
            where TInterface : class
        {
            _host.Register(services => services.AddSingleton(instance));
        }

        /// <summary>Registers a singleton factory.</summary>
        public void RegisterSingleton<TInterface>(Func<TInterface> factory)
            where TInterface : class
        {
            _host.Register(services => services.AddSingleton<TInterface>(_ => factory()));
        }

        /// <summary>Registers a transient type mapping.</summary>
        public void RegisterType<TInterface, TImpl>()
            where TInterface : class
            where TImpl : class, TInterface
        {
            _host.Register(services => services.AddTransient<TInterface, TImpl>());
        }

        /// <summary>Resolves a service from the built container.</summary>
        public TInterface Resolve<TInterface>()
            where TInterface : class
        {
            return _host.Services.GetRequiredService<TInterface>();
        }

        /// <summary>Tries to resolve a service. Returns false and sets <paramref name="service"/> to null if not found.</summary>
        public bool TryResolve<TInterface>(out TInterface? service)
            where TInterface : class
        {
            service = _host.Services.GetService<TInterface>();
            return service != null;
        }
    }
}
