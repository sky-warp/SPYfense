using _Project.Code.App.Infra.StateMachine;
using _Project.Code.App.Infra.StateMachine.States;
using VContainer;
using VContainer.Unity;

namespace _Project.Code.App.Infra.Installers
{
    public class StateMachineInstaller : IInstaller
    {
        public void Install(IContainerBuilder builder)
        {
            builder
                .Register<GameStateMachine>(Lifetime.Singleton);
            
            BindStates(builder);
        }

        private void BindStates(IContainerBuilder builder)
        {
            builder
                .Register<BootstrapState>(Lifetime.Singleton);
            
            builder
                .Register<MainMenuState>(Lifetime.Singleton);

            builder
                .Register<GameLevelState>(Lifetime.Singleton);
        }
    }
}