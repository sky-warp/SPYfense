using System.Collections.Generic;

namespace _Project.Code.App.Infra.Initialization
{
    public class InitStepProvider
    {
        public IReadOnlyList<InitStep> InitStepsDto { get; }
        
        public InitStepProvider(IReadOnlyList<InitStep> initStepsDto)
        {
            InitStepsDto = initStepsDto;
        }
    }
}