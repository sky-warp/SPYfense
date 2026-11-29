using Unity.VisualScripting;

namespace _Project.Code.App.Infra.GameInstance
{
    public class StartupController : IInitializable
    {
        private readonly Game _gameInstance;
        
        public StartupController(Game gameInstance)
        {
            _gameInstance = gameInstance;
        }

        public void Initialize()
        {
            _gameInstance.StartGame();
        }
    }
}