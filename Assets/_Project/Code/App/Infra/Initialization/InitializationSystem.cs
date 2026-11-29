using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Project.Code.App.Infra.Initialization
{
    public class InitializationSystem
    {
        private InitStepProvider _initStepProvider;
        
        public InitializationSystem(InitStepProvider initStepProvider) 
        {
            _initStepProvider = initStepProvider;
        }

        public async UniTask InitializeGame()
        {
            foreach (InitStep initStep in _initStepProvider.InitStepsDto)
            {
                try
                {
                    await initStep.ExecuteInitStep();
                }
                catch
                {
                    Debug.LogError(initStep);
                    throw;
                }
            }
        }
    }
}