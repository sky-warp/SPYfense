using _Project.Code.App.Infra.Initialization;
using _Project.Code.App.Infra.Initialization.InitSteps;
using VContainer;
using VContainer.Unity;

namespace _Project.Code.App.Infra.Installers
{
    public class InitializationSystemInstaller : IInstaller
    {
        public void Install(IContainerBuilder builder)
        {
            BindInitSteps(builder);

            builder
                .Register<InitStepProvider>(Lifetime.Singleton);

            builder
                .Register<InitializationSystem>(Lifetime.Singleton);
        }

        private void BindInitSteps(IContainerBuilder builder)
        {
            builder
                .Register<PlaceholderInitStep>(Lifetime.Singleton)
                .As<InitStep>();
        }
    }
}