using System;
using System.Threading;
using _Project.Code.App.Game.Spies.Pathfinding;
using _Project.Code.Data.Spies;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Project.Code.App.Game.Spies
{
    public sealed class SpyWaveSpawner
    {
        private readonly SpySpawnConfig _spawnConfig;
        private readonly LevelBoard _board;

        public SpyWaveSpawner(SpySpawnConfig spawnConfig, LevelBoard board)
        {
            _spawnConfig = spawnConfig;
            _board = board;
        }

        public event Action<SpyAgent> SpySpawned;

        public async UniTask SpawnWaveAsync(Action<SpyAgent> onSpySpawned, CancellationToken cancellationToken)
        {
            SpyConfig spyConfig = _spawnConfig.SpyConfig;

            if (spyConfig == null || spyConfig.Prefab == null)
            {
                Debug.LogError("SpySpawnConfig must reference a SpyConfig with a prefab.");
                return;
            }

            if (spyConfig.MoveSpeed <= 0f)
            {
                Debug.LogError("SpyConfig movement speed must be greater than zero.");
                return;
            }

            for (int index = 0; index < _spawnConfig.SpyCount; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                GameObject instance = UnityEngine.Object.Instantiate(spyConfig.Prefab, _board.BoardRoot);
                
                instance.name = $"Spy {index + 1}";
                
                RectTransform rectTransform = instance.GetComponent<RectTransform>();
                
                SpyAgent agent = instance.GetComponent<SpyAgent>();

                if (rectTransform == null || agent == null)
                {
                    Debug.LogError("Spy prefab requires a RectTransform and SpyAgent component.", instance);
                    UnityEngine.Object.Destroy(instance);
                    return;
                }

                rectTransform.anchoredPosition = _board.GetBoardPosition(_board.SpawnEntrance.RectTransform);
                
                agent.Initialize(spyConfig.MoveSpeed, spyConfig.ShotsToKill, spyConfig.WoundedHealthBarColor, index);
                
                SpySpawned?.Invoke(agent);
                onSpySpawned?.Invoke(agent);

                if (index + 1 < _spawnConfig.SpyCount && _spawnConfig.SpawnInterval > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(_spawnConfig.SpawnInterval),
                        cancellationToken: cancellationToken);
            }
        }
    }
}