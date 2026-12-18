// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MS-PL license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using MvvmCross.Binding;
using MvvmCross.Binding.Bindings.Source;
using MvvmCross.Binding.Bindings.Source.Construction;
using MvvmCross.Binding.Parse.PropertyPath.PropertyTokens;

namespace MvvmCross.UnitTest.Binding;

public class MvxBindingBuilderSourceExtensionTests
{
    [Test]
    [RequiresUnreferencedCode("Registers the binding services, which use reflection.")]
    public async Task ResolvedSourceFactoryHasEveryRegisteredExtensionAfterTheBuiltInOnes()
    {
        var first = new Extension();
        var second = new Extension();
        var services = new ServiceCollection();
        new MvxBindingBuilder().DoRegistration(services);
        services.AddSingleton<IMvxSourceBindingFactoryExtension>(first);
        services.AddSingleton<IMvxSourceBindingFactoryExtension>(second);
        using var provider = services.BuildServiceProvider();

        var host = provider.GetRequiredService<IMvxSourceBindingFactoryExtensionHost>();

        await Assert.That(host.Extensions.Count).IsEqualTo(3);
        await Assert.That(host.Extensions[0]).IsTypeOf<MvxPropertySourceBindingFactoryExtension>();
        await Assert.That(host.Extensions[1]).IsSameReferenceAs(first);
        await Assert.That(host.Extensions[2]).IsSameReferenceAs(second);
    }

    [Test]
    [RequiresUnreferencedCode("Registers the binding services, which use reflection.")]
    public async Task SourceFactoryExtensionHostIsTheResolvedSourceFactory()
    {
        var services = new ServiceCollection();
        new MvxBindingBuilder().DoRegistration(services);
        using var provider = services.BuildServiceProvider();

        var host = provider.GetRequiredService<IMvxSourceBindingFactoryExtensionHost>();

        await Assert.That(host).IsSameReferenceAs(provider.GetRequiredService<IMvxSourceBindingFactory>());
    }

    private sealed class Extension : IMvxSourceBindingFactoryExtension
    {
        [RequiresUnreferencedCode("Matches the interface member.")]
        public bool TryCreateBinding(object source, IMvxPropertyToken propertyToken,
                                     List<IMvxPropertyToken> remainingTokens, out IMvxSourceBinding result)
        {
            result = null;
            return false;
        }
    }
}
