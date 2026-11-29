using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Project.Code.App._Project.Code.App.Infra.Initialization
{
    public sealed class InitializationSystem
    {
        private readonly IReadOnlyList<InitStep> _initSteps;

        public InitializationSystem(IReadOnlyList<InitStep> initSteps)
        {
            _initSteps = initSteps.OrderBy(initStep => initStep.Order).ToArray();
        }

        public async UniTask InitializeGame()
        {
            foreach (InitStep initStep in _initSteps)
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