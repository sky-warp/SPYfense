using System;
using System.Collections.Generic;
using System.Threading;
using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Game.PauseSystem;
using _Project.Code.App.Game.Spies.Pathfinding;
using _Project.Code.Data.Gameplay;
using _Project.Code.Data.Spies;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Project.Code.App.Game.Spies
{
    public sealed class SpyWaveSpawner : IPausable
    {
        private readonly LevelConfig _level;
        private readonly LevelBoard _board;
        private readonly LevelGrid _grid;
        private readonly List<SpyAgent> _spies = new();

        private bool _isPaused;

        public event Action<SpyAgent> SpySpawned;

        public SpyWaveSpawner(LevelConfig level, LevelBoard board, LevelGrid grid)
        {
            _level = level;
            _board = board;
            _grid = grid;
        }

        public void Pause()
        {
            _isPaused = true;
            foreach (SpyAgent spy in _spies)
            {
                if (spy != null)
                {
                    spy.Pause();
                }
            }
        }

        public void Resume()
        {
            _isPaused = false;
            foreach (SpyAgent spy in _spies)
            {
                if (spy != null)
                {
                    spy.Resume();
                }
            }
        }

        public async UniTask SpawnWavesAsync(Action<SpyAgent> onSpySpawned, CancellationToken cancellationToken)
        {
            if (!HasValidSpies())
            {
                return;
            }

            foreach (SpyWave wave in _level.Waves)
            {
                await UniTask.WaitUntil(AreAllSpiesDown, cancellationToken: cancellationToken);
                await WaitAsync(wave.StartDelay, cancellationToken);
                await SpawnWaveAsync(wave, onSpySpawned, cancellationToken);
            }

            await UniTask.WaitUntil(AreAllSpiesDown, cancellationToken: cancellationToken);
        }

        private bool HasValidSpies()
        {
            if (_level.Spies == null || _level.Spies.Length == 0)
            {
                Debug.LogError($"'{_level.name}' must list at least one spy to spawn.");
                return false;
            }

            foreach (SpyConfig spyConfig in _level.Spies)
            {
                if (spyConfig == null || spyConfig.Prefab == null)
                {
                    Debug.LogError($"Every spy of '{_level.name}' must be a SpyConfig with a prefab.");
                    return false;
                }

                if (spyConfig.MoveSpeed <= 0f)
                {
                    Debug.LogError("SpyConfig movement speed must be greater than zero.");
                    return false;
                }
            }

            return true;
        }

        private async UniTask SpawnWaveAsync(SpyWave wave, Action<SpyAgent> onSpySpawned,
            CancellationToken cancellationToken)
        {
            if (wave.SpiesPerSpawn < 1)
            {
                Debug.LogError($"Every spy wave of '{_level.name}' must spawn at least one spy at a time.");
                return;
            }

            for (int index = 0; index < wave.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                SpyConfig spyConfig = _level.Spies[UnityEngine.Random.Range(0, _level.Spies.Length)];
                GameObject instance = UnityEngine.Object.Instantiate(spyConfig.Prefab, _board.BoardRoot);

                instance.name = $"Spy {_spies.Count + 1}";

                RectTransform rectTransform = instance.GetComponent<RectTransform>();

                SpyAgent agent = instance.GetComponent<SpyAgent>();

                if (rectTransform == null || agent == null)
                {
                    Debug.LogError("Spy prefab requires a RectTransform and SpyAgent component.", instance);
                    UnityEngine.Object.Destroy(instance);
                    return;
                }

                agent.Initialize(spyConfig, _grid.CellSize);

                if (_isPaused)
                {
                    agent.Pause();
                }

                _spies.Add(agent);

                SpySpawned?.Invoke(agent);
                onSpySpawned?.Invoke(agent);

                bool isGroupSpawned = (index + 1) % wave.SpiesPerSpawn == 0;

                if (isGroupSpawned && index + 1 < wave.Count && wave.SpawnInterval > 0f)
                {
                    await WaitAsync(wave.SpawnInterval, cancellationToken);
                }
            }
        }

        private async UniTask WaitAsync(float seconds, CancellationToken cancellationToken)
        {
            float timeLeft = seconds;

            while (timeLeft > 0f)
            {
                await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
                if (!_isPaused)
                {
                    timeLeft -= Time.deltaTime;
                }
            }
        }

        private bool AreAllSpiesDown()
        {
            foreach (SpyAgent spy in _spies)
            {
                if (spy != null && !spy.IsDead)
                {
                    return false;
                }
            }

            return true;
        }
    }
}