using MessagePipe;
using VContainer;
using VContainer.Unity;

namespace _Project.Code.App._Project.Code.App.Infra.Installers
{
    public class MessagePipeInstaller : IInstaller
    {
        public void Install(IContainerBuilder builder)
        {
            var options = builder.RegisterMessagePipe();
        }
    }
}