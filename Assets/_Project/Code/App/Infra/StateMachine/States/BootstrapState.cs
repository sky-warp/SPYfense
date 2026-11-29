using _Project.Code.App._Project.Code.App.Infra.Initialization;
using Cysharp.Threading.Tasks;

namespace _Project.Code.App._Project.Code.App.Infra.StateMachine.States
{
    public sealed class BootstrapState : IStateable
    {
        private readonly InitializationSystem _initializationSystem;
        private readonly GameStateMachine _stateMachine;

        public BootstrapState(InitializationSystem initializationSystem, GameStateMachine stateMachine)
        {
            _initializationSystem = initializationSystem;
            _stateMachine = stateMachine;
        }

        public async UniTask Enter()
        {
            await _initializationSystem.InitializeGame();
            await _stateMachine.EnterState<MainMenuState>();
        }

        public void Exit()
        {
        }
    }
}