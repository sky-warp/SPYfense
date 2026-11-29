using System.Collections.Generic;

namespace _Project.Code.App.Infra.StateMachine
{
    public abstract class StateMachineAbstract
    {
        protected IReadOnlyList<IStateable> States;
        
        protected StateMachineAbstract(IReadOnlyList<IStateable> states)
        {
            States = states;
        }
        
        public abstract void EnterState<TState>() where TState : class, IStateable;
    }
}