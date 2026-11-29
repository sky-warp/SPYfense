using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Project.Code.App._Project.Code.App.Infra.Initialization.InitSteps
{
    public class PlaceholderInitStep : InitStep
    { 
        public override InitOrder Order => InitOrder.Bootstrap;
        
        public override async UniTask ExecuteInitStep()
        {
            await UniTask.Delay(2000);
            Debug.Log("PlaceholderInitStep ExecuteInitStep()");
        }
    }
}