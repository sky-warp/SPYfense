using _Project.Code.App.Game.GameLevel;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace _Project.Code.App.Infra.Installers.LifetimeScopes
{
    public class LevelLifeTimeScope : LifetimeScope
    {
        [SerializeField] private GameStartTransition _transitionImage;
        
        protected override void Configure(IContainerBuilder builder)
        {
            builder
                .RegisterComponent(_transitionImage);
        }
    }
}
