// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MS-PL license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using MvvmCross.Binding.Bindings.Source.Construction;
using MvvmCross.Binding.Bindings.SourceSteps;
using MvvmCross.Binding.Bindings.Target.Construction;
using MvvmCross.Logging;

namespace MvvmCross.Binding
{
    public class MvxBindingBuilder : MvxCoreBindingBuilder
    {
        [RequiresUnreferencedCode("This method registers source steps that may not be preserved by trimming")]
        public override void DoRegistration(IServiceCollection services)
        {
            base.DoRegistration(services);
            RegisterBindingFactories(services);
        }

        [RequiresUnreferencedCode("This method registers source steps that may not be preserved by trimming")]
        protected virtual void RegisterBindingFactories(IServiceCollection services)
        {
            RegisterMvxBindingFactories(services);
        }

        [RequiresUnreferencedCode("This method registers source steps that may not be preserved by trimming")]
        protected virtual void RegisterMvxBindingFactories(IServiceCollection services)
        {
            RegisterSourceStepFactory(services);
            RegisterSourceFactory(services);
            RegisterTargetFactory(services);
        }

        protected virtual void RegisterSourceStepFactory(IServiceCollection services)
        {
            var sourceStepFactory = CreateSourceStepFactoryRegistry();
            FillSourceStepFactory(sourceStepFactory);
            services.TryAddSingleton<IMvxSourceStepFactoryRegistry>(sourceStepFactory);
            services.TryAddSingleton<IMvxSourceStepFactory>(sourceStepFactory);
        }

        protected virtual void FillSourceStepFactory(IMvxSourceStepFactoryRegistry registry)
        {
            registry.AddOrOverwrite(typeof(MvxCombinerSourceStepDescription), new MvxCombinerSourceStepFactory());
            registry.AddOrOverwrite(typeof(MvxPathSourceStepDescription), new MvxPathSourceStepFactory());
            registry.AddOrOverwrite(typeof(MvxLiteralSourceStepDescription), new MvxLiteralSourceStepFactory());
        }

        protected virtual IMvxSourceStepFactoryRegistry CreateSourceStepFactoryRegistry()
        {
            return new MvxSourceStepFactory();
        }

        protected virtual void RegisterSourceFactory(IServiceCollection services)
        {
            // Register the source binding factory as a DI-factory singleton so that
            // IMvxSourceBindingFactoryExtension services (registered by plugins) are
            // added to it, after the built-in extensions, when it is first resolved.
            services.TryAddSingleton<IMvxSourceBindingFactory>(sp =>
            {
                var sourceFactory = CreateSourceBindingFactory();
                if (sourceFactory is IMvxSourceBindingFactoryExtensionHost extensionHost)
                {
                    RegisterSourceBindingFactoryExtensions(extensionHost);
                    foreach (var extension in sp.GetServices<IMvxSourceBindingFactoryExtension>())
                        extensionHost.Extensions.Add(extension);
                }
                else
                    MvxLogHost.Default?.Log(LogLevel.Trace, "source binding factory extension host not provided - so no source extensions will be used");
                return sourceFactory;
            });
            services.TryAddSingleton<IMvxSourceBindingFactoryExtensionHost>(
                sp => sp.GetRequiredService<IMvxSourceBindingFactory>() as IMvxSourceBindingFactoryExtensionHost);
        }

        protected virtual void RegisterSourceBindingFactoryExtensions(IMvxSourceBindingFactoryExtensionHost extensionHost)
        {
            extensionHost.Extensions.Add(new MvxPropertySourceBindingFactoryExtension());
        }

        protected virtual IMvxSourceBindingFactory CreateSourceBindingFactory()
        {
            return new MvxSourceBindingFactory();
        }

        [RequiresUnreferencedCode("This method registers target bindings that may not be preserved by trimming")]
        protected virtual void RegisterTargetFactory(IServiceCollection services)
        {
            // Register the target binding registry as a DI-factory singleton so that
            // IConfigureMvxTargetBindings implementations (registered by plugins) are
            // applied when the registry is first resolved from the container.
            services.TryAddSingleton<IMvxTargetBindingFactoryRegistry>(sp =>
            {
                var registry = CreateTargetBindingRegistry();
                FillTargetFactories(registry);
                foreach (var configurator in sp.GetServices<IConfigureMvxTargetBindings>())
                    configurator.Register(registry);
                return registry;
            });
            services.TryAddSingleton<IMvxTargetBindingFactory>(
                sp => sp.GetRequiredService<IMvxTargetBindingFactoryRegistry>());
        }

        protected virtual IMvxTargetBindingFactoryRegistry CreateTargetBindingRegistry()
        {
            return new MvxTargetBindingFactoryRegistry();
        }

        [RequiresUnreferencedCode("This method registers target bindings that may not be preserved by trimming")]
        protected virtual void FillTargetFactories(IMvxTargetBindingFactoryRegistry registry)
        {
            // base class has nothing to register
        }

    }
}
