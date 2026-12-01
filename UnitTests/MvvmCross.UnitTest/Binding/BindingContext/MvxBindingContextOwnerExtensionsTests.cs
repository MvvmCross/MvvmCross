// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MS-PL license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using MvvmCross.Binding;
using MvvmCross.Binding.BindingContext;
using MvvmCross.Hosting;
using NSubstitute;

namespace MvvmCross.UnitTest.Binding.BindingContext;

public class MvxBindingContextOwnerExtensionsTests
{
    // Shared fixtures set this accessor once, and tests that run later still rely on it.
    private readonly Func<IServiceProvider> _sharedHostServices = MvxHost.TestServiceProviderAccessor;

    [After(Test)]
    public void RestoreSharedHost()
    {
        MvxHost.ResetForTesting();
        MvxHost.TestServiceProviderAccessor = _sharedHostServices;
    }

    [Test]
    [RequiresUnreferencedCode("Registers the binding services, which use reflection.")]
    [SuppressMessage("Major Code Smell", "S1215", Justification = "Verifies that the container does not keep a binding context its owner has dropped.")]
    public async Task CreateBindingContextLeavesTheContextCollectableOnceItsOwnerIsGone()
    {
        using var provider = StartHost(new ServiceCollection());

        var reference = CreateAndDropBindingContext();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        await Assert.That(reference.IsAlive).IsFalse();
    }

    [Test]
    [RequiresUnreferencedCode("Registers the binding services, which use reflection.")]
    public async Task CreateBindingContextGivesEachOwnerItsOwnContext()
    {
        using var provider = StartHost(new ServiceCollection());
        var first = new Owner();
        var second = new Owner();

        first.CreateBindingContext();
        second.CreateBindingContext();

        await Assert.That(first.BindingContext).IsTypeOf<MvxTaskBasedBindingContext>();
        await Assert.That(second.BindingContext).IsNotSameReferenceAs(first.BindingContext);
    }

    [Test]
    [RequiresUnreferencedCode("Registers the binding services, which use reflection.")]
    public async Task CreateBindingContextUsesTheImplementationTheAppRegistered()
    {
        var services = new ServiceCollection();
        services.AddTransient<IMvxBindingContext, MvxBindingContext>();
        using var provider = StartHost(services);
        var owner = new Owner();

        owner.CreateBindingContext();

        await Assert.That(owner.BindingContext).IsTypeOf<MvxBindingContext>();
    }

    [Test]
    public async Task CreateOrDefaultReturnsNothingWhenNoBindingContextIsRegistered()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();

        await Assert.That(MvxBindingContextFactory.CreateOrDefault(provider)).IsNull();
    }

    [Test]
    public async Task CreateUsesServicesThatCannotCreateScopesAsTheyAre()
    {
        var context = new MvxBindingContext();
        var services = Substitute.For<IServiceProvider>();
        services.GetService(typeof(IMvxBindingContext)).Returns(context);

        await Assert.That(MvxBindingContextFactory.Create(services)).IsSameReferenceAs(context);
        await Assert.That(MvxBindingContextFactory.CreateOrDefault(services)).IsSameReferenceAs(context);
    }

    [Test]
    public async Task CreateDisposesWhatAFailedResolutionLeftBehind()
    {
        var dependency = new Dependency();
        var services = new ServiceCollection();
        services.AddTransient(_ => dependency);
        services.AddTransient<IMvxBindingContext, FailingContext>();
        using var provider = services.BuildServiceProvider();

        await Assert.That(() => MvxBindingContextFactory.Create(provider)).Throws<InvalidOperationException>();

        await Assert.That(dependency.IsDisposed).IsTrue();
    }

    [Test]
    public async Task CreateLeavesTheServicesOfALivingContextAlone()
    {
        var dependency = new Dependency();
        var services = new ServiceCollection();
        services.AddTransient(_ => dependency);
        services.AddTransient<IMvxBindingContext, DependentContext>();
        using var provider = services.BuildServiceProvider();

        var context = MvxBindingContextFactory.Create(provider);

        await Assert.That(context).IsTypeOf<DependentContext>();
        await Assert.That(dependency.IsDisposed).IsFalse();
    }

    [RequiresUnreferencedCode("Registers the binding services, which use reflection.")]
    private static ServiceProvider StartHost(ServiceCollection services)
    {
        new MvxCoreBindingBuilder().DoRegistration(services);
        var provider = services.BuildServiceProvider();
        MvxHost.InitializeForTesting(provider);
        return provider;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateAndDropBindingContext()
    {
        var owner = new Owner();
        owner.CreateBindingContext();
        return new WeakReference(owner.BindingContext);
    }

    private sealed class Owner : IMvxBindingContextOwner
    {
        public IMvxBindingContext BindingContext { get; set; }
    }

    private sealed class Dependency : IDisposable
    {
        public bool IsDisposed { get; private set; }

        public void Dispose() => IsDisposed = true;
    }

    private sealed class DependentContext : MvxBindingContext
    {
        public DependentContext(Dependency dependency)
        {
            _ = dependency;
        }
    }

    private sealed class FailingContext : MvxBindingContext
    {
        public FailingContext(Dependency dependency)
        {
            _ = dependency;
            throw new InvalidOperationException("The context could not be created.");
        }
    }
}
