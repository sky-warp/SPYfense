using _Project.Code.App.Infra.StateMachine;
using _Project.Code.App.Infra.StateMachine.States;
using IInitializable = VContainer.Unity.IInitializable;

namespace _Project.Code.App.Infra.Startup
{
    public class StartupController : IInitializable
    {
        private StateMachineAbstract _stateMachine;
        
        public StartupController(StateMachineAbstract stateMachine)
        {
            _stateMachine = stateMachine;
        }

        public void Initialize()
        {
            _stateMachine.EnterState<BootstrapState>();
        }
    }
}