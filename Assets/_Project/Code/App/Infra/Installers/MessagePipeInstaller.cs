using _Project.Code.App.Game.MainMenu;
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
        }
    }
}