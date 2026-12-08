// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MS-PL license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using MvvmCross.Binding;
using MvvmCross.Binding.Bindings.Target;
using MvvmCross.Binding.Bindings.Target.Construction;
using NSubstitute;

namespace MvvmCross.UnitTest.Binding;

public class MvxBindingBuilderTests
{
    private const string CustomTargetName = "Shade";

    [Test]
    [RequiresUnreferencedCode("Registers the binding services, which use reflection.")]
    public async Task ResolvedTargetRegistryHasTheBindingsOfEveryRegisteredConfigurator()
    {
        var binding = Substitute.For<IMvxTargetBinding>();
        var services = new ServiceCollection();
        services.AddSingleton<IConfigureMvxTargetBindings>(new CustomBindingRegistration(binding));
        services.AddSingleton<IConfigureMvxTargetBindings>(new CustomBindingRegistration(binding, "Tint"));
        new MvxBindingBuilder().DoRegistration(services);
        using var provider = services.BuildServiceProvider();

        var registry = provider.GetRequiredService<IMvxTargetBindingFactoryRegistry>();

        await Assert.That(registry.CreateBinding(new object(), CustomTargetName)).IsSameReferenceAs(binding);
        await Assert.That(registry.CreateBinding(new object(), "Tint")).IsSameReferenceAs(binding);
    }

    [Test]
    [RequiresUnreferencedCode("Registers the binding services, which use reflection.")]
    public async Task TargetBindingFactoryIsTheConfiguredRegistry()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfigureMvxTargetBindings>(
            new CustomBindingRegistration(Substitute.For<IMvxTargetBinding>()));
        new MvxBindingBuilder().DoRegistration(services);
        using var provider = services.BuildServiceProvider();

        var factory = provider.GetRequiredService<IMvxTargetBindingFactory>();

        await Assert.That(factory).IsSameReferenceAs(provider.GetRequiredService<IMvxTargetBindingFactoryRegistry>());
    }

    private sealed class CustomBindingRegistration(IMvxTargetBinding binding, string targetName = CustomTargetName)
        : IConfigureMvxTargetBindings
    {
        public void Register(IMvxTargetBindingFactoryRegistry registry)
            => registry.RegisterFactory(new MvxCustomBindingFactory<object>(targetName, _ => binding));
    }
}
