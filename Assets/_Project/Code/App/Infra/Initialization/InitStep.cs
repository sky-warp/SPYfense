using Cysharp.Threading.Tasks;

namespace _Project.Code.App._Project.Code.App.Infra.Initialization
{
    public abstract class InitStep
    {
        public virtual InitOrder Order => InitOrder.Bootstrap;

        public abstract UniTask ExecuteInitStep();
    }
}