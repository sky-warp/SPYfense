namespace _Project.Code.App.Infra.StateMachine.States
{
    public class MainMenuState : IStateable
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