using _Project.Code.App.Game.MainMenu;
using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Game.GameLevel.Messages;
using _Project.Code.App.Game.Spies;
using _Project.Code.App.Game.Spies.Messages;
using MessagePipe;
using VContainer;
using VContainer.Unity;

namespace _Project.Code.App.Infra.Installers
{
    public class MessagePipeInstaller : IInstaller
    {
        public void Install(IContainerBuilder builder)
        {
            MessagePipeOptions options = builder.RegisterMessagePipe();
            builder.RegisterMessageBroker<StartGameMessage>(options);
            builder.RegisterMessageBroker<StartLevelMessage>(options);
            builder.RegisterMessageBroker<LevelReadyMessage>(options);
            builder.RegisterMessageBroker<LevelLostMessage>(options);
            builder.RegisterMessageBroker<LevelWonMessage>(options);
            builder.RegisterMessageBroker<GameWonMessage>(options);
            builder.RegisterMessageBroker<ExitToMainMenuMessage>(options);
            builder.RegisterMessageBroker<LastKnownPositionMessage>(options);
            builder.RegisterMessageBroker<RestartLevelMessage>(options);
        }
    }
}