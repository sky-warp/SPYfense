using _Project.Code.App.Infra.Initialization;
using _Project.Code.App.Infra.SceneManagment;
using Unity.VisualScripting;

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
            _stateMachineRef.EnterState<MainMenuState>();
        }

        public void Exit()
        {
            _sceneManager.LoadMainMenu();
        }
    }
}