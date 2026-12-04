using System.Collections.Generic;
using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Infra.SceneManagment;
using _Project.Code.App.Infra.Startup;
using _Project.Code.Data.Gameplay;
using _Project.Code.Data.SceneNames;
using _Project.Code.Data.Transition;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace _Project.Code.App.Infra.Installers.LifetimeScopes
{
    public class AppLifeTimeScope : LifetimeScope
    {
        [SerializeField] private SceneNamesConfig _sceneNames;
        [SerializeField] private TransitionConfig _transitionConfig;
        [SerializeField] private GameplayConfig _gameplayConfig;

        protected override void Awake()
        {
            DontDestroyOnLoad(this);
            base.Awake();
        }

        protected override void Configure(IContainerBuilder builder)
        {
            new MessagePipeInstaller().Install(builder);
            
            builder
                .Register<StartupController>(Lifetime.Singleton)
                .AsImplementedInterfaces();

            builder
                .RegisterInstance(_transitionConfig);

            builder
                .RegisterInstance(_gameplayConfig);

            builder
                .Register<LevelProgress>(Lifetime.Singleton)
                .WithParameter<IReadOnlyList<LevelConfig>>(_gameplayConfig.Levels);

            SceneManagementBind(builder);
            
            new StateMachineInstaller().Install(builder);
            new InitializationSystemInstaller().Install(builder);
        }

        private void SceneManagementBind(IContainerBuilder builder)
        {
            builder
                .Register<CustomSceneManager>(Lifetime.Singleton);

            builder
                .RegisterInstance(_sceneNames);
        }
    }
}