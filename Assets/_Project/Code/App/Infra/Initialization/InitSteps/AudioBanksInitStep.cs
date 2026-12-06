using Cysharp.Threading.Tasks;
using FMODUnity;

namespace _Project.Code.App.Infra.Initialization.InitSteps
{
    public sealed class AudioBanksInitStep : InitStep
    {
        public override async UniTask ExecuteInitStep()
        {
            await UniTask.WaitUntil(IsAudioLoaded);
        }

        private static bool IsAudioLoaded()
        {
            return RuntimeManager.HaveAllBanksLoaded &&
                   !RuntimeManager.AnySampleDataLoading();
        }
    }
}