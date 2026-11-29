namespace _Project.Code.App.Infra.StateMachine
{
    public interface IStateable
    {
        public StateMachineAbstract StateMachineRef { get; protected set; }

        public void SetStateMachineRef(StateMachineAbstract stateMachine)
        {
            StateMachineRef = stateMachine;
        }

        void Enter();
        void Exit();
    }
}