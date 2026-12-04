using System.Collections.Generic;
using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Game.Spies;
using _Project.Code.App.Game.Spies.Pathfinding;
using _Project.Code.Data.Gameplay;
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
        [SerializeField] private ProjectileConfig _projectileConfig;
        [SerializeField] private GameOverView _gameOverView;
        [SerializeField] private LevelConfig _levelConfig;
        [SerializeField] private LevelView _levelView;
        [SerializeField] private ToolSlotView[] _toolSlots;
        [SerializeField] private PrepHudView _prepHudView;
        [SerializeField] private CoreAvatarView _coreAvatarView;
        [SerializeField] private LastKnownPositionView _lastKnownPositionView;
        [SerializeField] private FogOfWarView _fogOfWarView;
        [SerializeField] private RestartButtonView _restartButtonView;
        [SerializeField] private AbilityBarView _abilityBarView;
        [SerializeField] private CheatsView _cheatsView;
        [SerializeField] private TargetItem _targetItem;

        protected override void Configure(IContainerBuilder builder)
        {
            _levelBoard.Load(_levelConfig.Environment);

            builder
                .RegisterComponent(_transitionImage);

            builder.RegisterComponent(_levelStartButtonView);

            builder.RegisterComponent(_levelBoard);
            builder.RegisterComponent(_gameOverView);
            builder.RegisterInstance(_projectileConfig);
            builder.RegisterInstance(_levelConfig);
            builder.Register<GameplaySession>(Lifetime.Scoped);
            builder.Register<SpyWaveSpawner>(Lifetime.Scoped);
            builder.Register<SpyRouteSelector>(Lifetime.Scoped);
            builder.RegisterComponent(_targetItem);
            builder.RegisterEntryPoint<SpySquadController>(Lifetime.Scoped).AsSelf();
            builder.RegisterEntryPoint<GameOverController>(Lifetime.Scoped);

            BindPrepPhase(builder);
        }

        private void BindPrepPhase(IContainerBuilder builder)
        {
            builder
                .RegisterComponent(_levelView);

            builder
                .Register<LevelGrid>(CreateLevelGrid, Lifetime.Scoped);

            builder
                .Register<PrepPhase>(Lifetime.Scoped)
                .WithParameter<IReadOnlyList<ToolStock>>(_levelConfig.Stock);

            builder.RegisterComponent(_prepHudView);
            builder.RegisterComponent(_coreAvatarView);
            builder.RegisterBuildCallback(InjectToolSlots);

            builder.RegisterComponent(_lastKnownPositionView);
            builder.RegisterComponent(_fogOfWarView);
            builder.RegisterComponent(_restartButtonView);
            builder.Register<ProjectileSystem>(Lifetime.Scoped);
            builder.RegisterEntryPoint<SurveillanceSystem>(Lifetime.Scoped).AsSelf();
            builder.RegisterComponent(_cheatsView);

            builder.RegisterComponent(_abilityBarView);
            builder.RegisterEntryPoint<CoreAbilities>(Lifetime.Scoped);
        }

        private void InjectToolSlots(IObjectResolver resolver)
        {
            foreach (ToolSlotView toolSlot in _toolSlots)
            {
                resolver.Inject(toolSlot);
            }
        }

        private LevelGrid CreateLevelGrid(IObjectResolver resolver)
        {
            GameplayConfig gameplayConfig = resolver.Resolve<GameplayConfig>();
            return new LevelGrid(gameplayConfig.CellSize, _levelBoard.QueryTileCenters(), _levelBoard.QueryRoomRect());
        }
    }
}