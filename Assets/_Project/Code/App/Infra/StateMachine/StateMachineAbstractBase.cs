using System.Collections.Generic;

namespace _Project.Code.App.Infra.StateMachine
{
    public class StateMachineAbstractBase : StateMachineAbstract
    {
        private Dictionary<string, IStateable> _states = new();

        private IStateable _currentState;
        
        public StateMachineAbstractBase(IReadOnlyList<IStateable> states) : base(states)
        {
            PopulateStates();
        }

        public override void EnterState<TState>()
        {
            ChangeState<TState>().Enter();
        }

        private TState ChangeState<TState>() where TState : class, IStateable
        {
            _currentState?.Exit();
            var newState = GetState<TState>();
            _currentState = newState;
            
            return newState;
        }

        private TState GetState<TState>() where TState : class, IStateable
        {
            return (TState)_states[typeof(TState).Name];
        }

        private void PopulateStates()
        {
            foreach (var state in States)
            {
                state.SetStateMachineRef(this);
                _states.Add(state.GetType().Name, state);
            }
        }
    }
}