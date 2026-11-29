using _Project.Code.App.Game.MainMenu;
using VContainer;
using VContainer.Unity;

namespace _Project.Code.App.Infra.Installers.LifetimeScopes
{
    public class MainMenuLifeTimeScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponentInHierarchy<MainMenuView>();
        }
    }
}
