using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using _Project.Code.App.Game.Spies;
using _Project.Code.App.Game.Spies.Pathfinding;
using _Project.Code.Data.Spies;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _Project.Code.Editor.Tests
{
    public sealed class SpyRuntimeTests
    {
        private const string LevelScenePath = "Assets/_Project/Content/Scenes/LevelScene.unity";
        private const string SpyConfigPath = "Assets/_Project/Content/Configs/Gameplay/Spies/SpyConfig.asset";

        [Test]
        public void SpawnWaveAsync_UsesConfiguredSpyCountAndSpeed()
        {
            Scene scene = EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Additive);
            SpySpawnConfig spawnConfig = null;
            List<SpyAgent> spawnedSpies = new List<SpyAgent>();

            try
            {
                LevelBoard board = FindComponent<LevelBoard>(scene);
                Assert.That(board, Is.Not.Null);
                Assert.That(board.TryBuildRouteGraph(out string error), Is.True, error);

                SpyConfig spyConfig = AssetDatabase.LoadAssetAtPath<SpyConfig>(SpyConfigPath);
                Assert.That(spyConfig, Is.Not.Null);

                spawnConfig = ScriptableObject.CreateInstance<SpySpawnConfig>();
                SerializedObject spawnConfigData = new SerializedObject(spawnConfig);
                spawnConfigData.FindProperty("_spyConfig").objectReferenceValue = spyConfig;
                spawnConfigData.FindProperty("_spyCount").intValue = 5;
                spawnConfigData.FindProperty("_spawnInterval").floatValue = 0f;
                spawnConfigData.ApplyModifiedPropertiesWithoutUndo();

                SpyWaveSpawner spawner = new SpyWaveSpawner(spawnConfig, board);
                spawner.SpawnWaveAsync(spawnedSpies.Add, CancellationToken.None).GetAwaiter().GetResult();

                Assert.That(spawnedSpies, Has.Count.EqualTo(5));
                Assert.That(spyConfig.MoveSpeed, Is.EqualTo(200f));

                Vector2 spawnPosition = board.GetBoardPosition(board.SpawnEntrance.RectTransform);
                foreach (SpyAgent spy in spawnedSpies)
                {
                    Assert.That(spy, Is.Not.Null);
                    Assert.That(spy.transform.parent, Is.SameAs(board.BoardRoot), "Agents should use board-local coordinates directly.");
                    Assert.That(spy.Position, Is.EqualTo(spawnPosition));
                }
            }
            finally
            {
                foreach (SpyAgent spy in spawnedSpies)
                {
                    if (spy != null)
                        Object.DestroyImmediate(spy.gameObject);
                }

                if (spawnConfig != null)
                    Object.DestroyImmediate(spawnConfig);

                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void LeaderElection_PrefersLowestSpawnOrderForSpiesAtTheRoom()
        {
            Scene scene = EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Additive);
            List<GameObject> spyObjects = new List<GameObject>();

            try
            {
                LevelBoard board = FindComponent<LevelBoard>(scene);
                Vector2 targetPosition = board.GetBoardPosition(board.TargetRoom.RectTransform);
                SpyAgent laterSpawned = CreateSpy("Spy 3", board, targetPosition, 2, spyObjects);
                SpyAgent earliestSpawned = CreateSpy("Spy 1", board, targetPosition, 0, spyObjects);
                SpyAgent middleSpawned = CreateSpy("Spy 2", board, targetPosition, 1, spyObjects);

                SpySquadController controller = new SpySquadController(null, null, null, board, null, null, null, null);
                FieldInfo spiesField = typeof(SpySquadController).GetField("_spies", BindingFlags.Instance | BindingFlags.NonPublic);
                List<SpyAgent> spies = (List<SpyAgent>)spiesField.GetValue(controller);
                spies.Add(laterSpawned);
                spies.Add(middleSpawned);
                spies.Add(earliestSpawned);

                MethodInfo election = typeof(SpySquadController).GetMethod("FindEarliestSpyAtTarget", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(election, Is.Not.Null);

                SpyAgent selected = (SpyAgent)election.Invoke(controller, new object[] { laterSpawned });

                Assert.That(selected, Is.SameAs(earliestSpawned));
                Assert.That(typeof(SpyAgent).GetProperty("SpawnOrder"), Is.Not.Null);
            }
            finally
            {
                foreach (GameObject spyObject in spyObjects)
                {
                    if (spyObject != null)
                        Object.DestroyImmediate(spyObject);
                }

                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void GameplaySession_StopCancelsAllLinkedGameplayWork()
        {
            GameplaySession session = new GameplaySession();
            CancellationToken token = session.Token;

            session.Stop();

            Assert.That(token.IsCancellationRequested, Is.True);
            Assert.That(session.IsRunning, Is.False);
            session.Dispose();
        }

        private static T FindComponent<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T component = root.GetComponentInChildren<T>(true);
                if (component != null)
                    return component;
            }

            return null;
        }

        private static SpyAgent CreateSpy(string name, LevelBoard board, Vector2 position, int spawnOrder, List<GameObject> objects)
        {
            GameObject spyObject = new GameObject(name, typeof(RectTransform));
            spyObject.transform.SetParent(board.BoardRoot, false);
            ((RectTransform)spyObject.transform).anchoredPosition = position;
            SpyAgent agent = spyObject.AddComponent<SpyAgent>();
            MethodInfo initialize = typeof(SpyAgent).GetMethod("Initialize", new[] { typeof(float), typeof(int) });
            Assert.That(initialize, Is.Not.Null, "SpyAgent should capture its immutable spawn order during initialization.");
            initialize.Invoke(agent, new object[] { 200f, spawnOrder });
            objects.Add(spyObject);
            return agent;
        }
    }
}
