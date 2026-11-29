using _Project.Code.App.Infra.GameInstance;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace _Project.Code.App.Infra.Installers
{
    public class AppLifeTimeScope : LifetimeScope
    {
        [SerializeField] private Game _gameInstance;
        
        protected override void Awake()
        {
            DontDestroyOnLoad(this);
            base.Awake();
        }

        protected override void Configure(IContainerBuilder builder)
        {
            new MessagePipeInstaller().Install(builder);

            builder
                .RegisterInstance(_gameInstance);
            
            builder
                .Register<StartupController>(Lifetime.Singleton)
                .AsImplementedInterfaces();
        }
    }
}