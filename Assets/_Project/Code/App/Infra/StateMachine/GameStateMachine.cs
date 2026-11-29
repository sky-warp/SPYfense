using Cysharp.Threading.Tasks;
using VContainer;

namespace _Project.Code.App._Project.Code.App.Infra.StateMachine
{
    public sealed class GameStateMachine
    {
        private readonly IObjectResolver _resolver;

        private IStateable _currentState;

        public GameStateMachine(IObjectResolver resolver)
        {
            _resolver = resolver;
        }

        public async UniTask EnterState<TState>() where TState : class, IStateable
        {
            TState nextState = _resolver.Resolve<TState>();
            _currentState?.Exit();
            _currentState = nextState;
            await nextState.Enter();
        }
    }
}