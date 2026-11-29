using _Project.Code.App._Project.Code.App.Infra.SceneManagment;
using _Project.Code.App._Project.Code.App.Infra.Startup;
using _Project.Code.Data.SceneNames;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace _Project.Code.App._Project.Code.App.Infra.Installers
{
    public class AppLifeTimeScope : LifetimeScope
    {
        [SerializeField] private SceneNamesConfig _sceneNames;
        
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