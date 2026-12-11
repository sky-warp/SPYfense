using System.Collections.Generic;
using _Project.Code.App.Game.Audio;
using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Game.PauseSystem;
using _Project.Code.App.Game.Settings;
using _Project.Code.App.Game.Spies;
using _Project.Code.App.Game.Spies.Pathfinding;
using _Project.Code.Data.Gameplay;
using _Project.Code.Data.Transition;
using UnityEngine;
using UnityEngine.UI;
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
        [SerializeField] private GuardConfig _guardConfig;
        [SerializeField] private FinaleConfig _finaleConfig;
        [SerializeField] private RectTransform _finaleSpot;
        [SerializeField] private Image _finaleBanner;
        [SerializeField] private LevelMenuView _levelMenuView;
        [SerializeField] private TutorialView _tutorialView;
        [SerializeField] private SettingsView _settingsView;
        [SerializeField] private LevelView _levelView;
        [SerializeField] private ToolSlotView[] _toolSlots;
        [SerializeField] private PrepHudView _prepHudView;
        [SerializeField] private CoreAvatarView _coreAvatarPrefab;
        [SerializeField] private RectTransform _coreAvatarLayer;
        [SerializeField] private LastKnownPositionView _lastKnownPositionView;
        [SerializeField] private FogOfWarView _fogOfWarView;
        [SerializeField] private AbilityBarView _abilityBarView;
        [SerializeField] private CheatsView _cheatsView;
        [SerializeField] private TargetItem _targetItemPrefab;

        protected override void Configure(IContainerBuilder builder)
        {
            LevelConfig level = Parent.Container.Resolve<LevelProgress>().Current;
            _levelBoard.Load(level.Environment);
            builder.RegisterInstance(level);

            builder
                .RegisterComponent(_transitionImage);

            builder.RegisterComponent(_levelStartButtonView);

            builder.RegisterComponent(_levelBoard);
            builder.RegisterComponent(_levelMenuView);
            builder.RegisterComponent(_tutorialView);
            builder.RegisterComponent(_settingsView);
            builder.RegisterInstance(Parent.Container.Resolve<AudioPlayer>()).As<IPausable>();
            builder.RegisterInstance(_projectileConfig);
            builder.RegisterInstance(_guardConfig);
            builder.RegisterInstance(_finaleConfig);
            builder.Register<GameplaySession>(Lifetime.Scoped);
            builder.Register<PauseController>(Lifetime.Scoped);
            builder.Register<SpyWaveSpawner>(Lifetime.Scoped).As<IPausable>().AsSelf();
            builder.Register<SpyRouteSelector>(Lifetime.Scoped);
            builder.RegisterComponentInNewPrefab(_targetItemPrefab, Lifetime.Scoped).UnderTransform(_levelBoard.BoardRoot);
            builder.RegisterEntryPoint<SpySquadController>(Lifetime.Scoped).AsSelf();
            builder.RegisterEntryPoint<LevelMenuController>(Lifetime.Scoped);
            builder
                .RegisterEntryPoint<GameFinale>(Lifetime.Scoped)
                .WithParameter(_finaleSpot)
                .WithParameter(_finaleBanner);

            BindPrepPhase(builder, level.Stock);
        }

        private void BindPrepPhase(IContainerBuilder builder, IReadOnlyList<ToolStock> stock)
        {
            builder
                .RegisterComponent(_levelView);

            builder
                .Register<LevelGrid>(CreateLevelGrid, Lifetime.Scoped);

            builder
                .Register<PrepPhase>(Lifetime.Scoped)
                .WithParameter(stock);

            builder.RegisterComponent(_prepHudView);
            builder.RegisterComponentInNewPrefab(_coreAvatarPrefab, Lifetime.Scoped).UnderTransform(_coreAvatarLayer)
                .As<IPausable>().AsSelf();
            builder.RegisterBuildCallback(InjectToolSlots);

            builder.RegisterComponent(_lastKnownPositionView).As<IPausable>().AsSelf();
            builder.RegisterComponent(_fogOfWarView);
            builder.Register<ProjectileSystem>(Lifetime.Scoped);
            builder.RegisterEntryPoint<SurveillanceSystem>(Lifetime.Scoped).AsSelf();
            builder.RegisterComponent(_cheatsView);
            builder.RegisterEntryPoint<ToolDrops>(Lifetime.Scoped).AsSelf();

            builder.RegisterComponent(_abilityBarView).As<IPausable>().AsSelf();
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