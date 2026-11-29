using _Project.Code.App.Infra.Initialization;
using _Project.Code.App.Infra.SceneManagment;

namespace _Project.Code.App.Infra.StateMachine.States
{
    public class BootstrapState : IStateable
    {
        private CustomSceneManager _sceneManager;
        private InitializationSystem _initializationSystem;
        private StateMachineAbstract _stateMachineRef;

        StateMachineAbstract IStateable.StateMachineRef
        {
            get => _stateMachineRef;
            set => _stateMachineRef = value;
        }
        
        public BootstrapState(CustomSceneManager sceneSceneManager,
            InitializationSystem initializationSystem)
        {
            _sceneManager = sceneSceneManager;
            _initializationSystem = initializationSystem;
        }

        public async void Enter()
        {
            await _initializationSystem.InitializeGame();
        }

        public void Exit()
        {
            _stateMachineRef.EnterState<PlaceholderState>();
            _sceneManager.LoadMainMenu();
        }
    }

    public class PlaceholderState : IStateable
    {
        private StateMachineAbstract _stateMachineRef;

        StateMachineAbstract IStateable.StateMachineRef
        {
            get => _stateMachineRef;
            set => _stateMachineRef = value;
        }

        public void Enter()
        {
        }
        public void Exit()
        {
        }
    }
}