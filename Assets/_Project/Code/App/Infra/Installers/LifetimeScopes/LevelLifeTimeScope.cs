using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Game.Spies;
using _Project.Code.App.Game.Spies.Pathfinding;
using _Project.Code.Data.Spies;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace _Project.Code.App.Infra.Installers.LifetimeScopes
{
    public class LevelLifeTimeScope : LifetimeScope
    {
        [SerializeField] private GameStartTransition _transitionImage;
        [SerializeField] private LevelStartButtonView _levelStartButtonView;
        [SerializeField] private LevelBoard _levelBoard;
        [SerializeField] private SpyConfig _spyConfig;
        [SerializeField] private SpySpawnConfig _spySpawnConfig;
        [SerializeField] private GameOverView _gameOverView;
        
        protected override void Configure(IContainerBuilder builder)
        {
            builder
                .RegisterComponent(_transitionImage);

            builder.RegisterComponent(_levelStartButtonView);

            builder.RegisterComponent(_levelBoard);
            builder.RegisterComponent(_gameOverView);
            builder.RegisterInstance(_spyConfig);
            builder.RegisterInstance(_spySpawnConfig);
            builder.Register<GameplaySession>(Lifetime.Scoped);
            builder.Register<SpyWaveSpawner>(Lifetime.Scoped);
            builder.Register<SpyRouteSelector>(Lifetime.Scoped);
            builder.RegisterEntryPoint<SpySquadController>(Lifetime.Scoped);
            builder.RegisterEntryPoint<GameOverController>(Lifetime.Scoped);
        }
    }
}
