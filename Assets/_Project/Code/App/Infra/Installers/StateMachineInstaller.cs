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
                .Register<StateMachineAbstractBase>(Lifetime.Singleton)
                .As<StateMachineAbstract>();
            
            BindStates(builder);
        }

        private void BindStates(IContainerBuilder builder)
        {
            builder
                .Register<BootstrapState>(Lifetime.Singleton)
                .As<IStateable>();
            
            builder
                .Register<MainMenuState>(Lifetime.Singleton)
                .As<IStateable>();
        }
    }
}