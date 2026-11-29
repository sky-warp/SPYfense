using System.Threading;
using _Project.Code.App._Project.Code.App.Infra.StateMachine;
using _Project.Code.App._Project.Code.App.Infra.StateMachine.States;
using Cysharp.Threading.Tasks;
using VContainer.Unity;

namespace _Project.Code.App._Project.Code.App.Infra.Startup
{
    public sealed class StartupController : IAsyncStartable
    {
        private readonly GameStateMachine _stateMachine;

        public StartupController(GameStateMachine stateMachine)
        {
            _stateMachine = stateMachine;
        }

        public async UniTask StartAsync(CancellationToken cancellation)
        {
            await _stateMachine.EnterState<BootstrapState>();
        }
    }
}