using Cysharp.Threading.Tasks;

namespace _Project.Code.App._Project.Code.App.Infra.StateMachine
{
    public interface IStateable
    {
        UniTask Enter();
        void Exit();
    }
}