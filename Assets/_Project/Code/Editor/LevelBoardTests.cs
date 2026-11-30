using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using _Project.Code.App.Game.Spies.Pathfinding;
using _Project.Code.App.Game.Spies;
using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Infra.Installers.LifetimeScopes;
using _Project.Code.Data.Spies;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace _Project.Code.Editor.Tests
{
    public sealed class LevelBoardTests
    {
        private const string LevelScenePath = "Assets/_Project/Content/Scenes/LevelScene.unity";

        [Test]
        public void LevelScene_BuildsConnectedRoutesFromSpawnToTargetAndBackToEntrance()
        {
            Scene scene = EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Additive);

            try
            {
                LevelBoard board = FindComponent<LevelBoard>(scene);
                LevelLifeTimeScope scope = FindComponent<LevelLifeTimeScope>(scene);
                GameStartTransition transition = FindComponent<GameStartTransition>(scene);

                Assert.That(board, Is.Not.Null, "LevelScene should contain a configured LevelBoard.");
                Assert.That(transition, Is.Not.Null);
                Assert.That(transition.gameObject.activeSelf, Is.True, "The level fade must run before the spy wave starts.");
                Assert.That(scope, Is.Not.Null, "LevelScene should register the spy gameplay services.");
                SerializedObject scopeData = new SerializedObject(scope);
                Assert.That(scopeData.FindProperty("_levelBoard").objectReferenceValue, Is.SameAs(board));
                Assert.That(scopeData.FindProperty("_spyConfig").objectReferenceValue, Is.Not.Null);
                Assert.That(scopeData.FindProperty("_spySpawnConfig").objectReferenceValue, Is.Not.Null);
                Assert.That(scopeData.FindProperty("_gameOverView").objectReferenceValue, Is.Not.Null);

                SpyConfig spyConfig = (SpyConfig)scopeData.FindProperty("_spyConfig").objectReferenceValue;
                SpySpawnConfig spawnConfig = (SpySpawnConfig)scopeData.FindProperty("_spySpawnConfig").objectReferenceValue;
                Assert.That(spyConfig.MoveSpeed, Is.EqualTo(200f));
                Assert.That(spawnConfig.SpyConfig, Is.SameAs(spyConfig));
                Assert.That(spawnConfig.SpyCount, Is.EqualTo(5));
                Assert.That(spawnConfig.SpawnInterval, Is.EqualTo(0.75f));
                Assert.That(board.TryBuildRouteGraph(out string error), Is.True, error);
                Assert.That(board.TryGetOutboundRoute(out var outboundRoute, out error), Is.True, error);
                Assert.That(outboundRoute.Count, Is.GreaterThan(1));
                Assert.That(board.TryGetNearestExitRoute(out var exit, out var returnRoute, out error), Is.True, error);
                Assert.That(exit, Is.Not.Null);
                Assert.That(exit.IsSpawnEntrance, Is.False, "The route should choose the entrance with the lower total travel cost.");
                Assert.That(returnRoute.Count, Is.GreaterThan(1));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void LevelScene_EnumeratesAllOutboundRoutesAndAssignsRankWeights()
        {
            Scene scene = EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Additive);

            try
            {
                LevelBoard board = FindComponent<LevelBoard>(scene);
                Assert.That(board.TryBuildRouteGraph(out string error), Is.True, error);

                IList routes = GetOutboundRoutes(board, 200f);

                Assert.That(routes, Has.Count.EqualTo(5));
                float previousTravelTime = float.NegativeInfinity;
                for (int index = 0; index < routes.Count; index++)
                {
                    object route = routes[index];
                    float travelTime = (float)route.GetType().GetProperty("TravelTimeSeconds").GetValue(route, null);
                    float weight = (float)route.GetType().GetProperty("SelectionWeight").GetValue(route, null);
                    Assert.That(travelTime, Is.GreaterThanOrEqualTo(previousTravelTime));
                    Assert.That(weight, Is.EqualTo(index + 1f));

                    IList tileSequence = (IList)route.GetType().GetProperty("TileSequence").GetValue(route, null);
                    HashSet<WalkableTile> visitedTiles = new HashSet<WalkableTile>();
                    foreach (object tile in tileSequence)
                        visitedTiles.Add((WalkableTile)tile);
                    Assert.That(visitedTiles, Has.Count.EqualTo(tileSequence.Count), "A route must not revisit a tile.");
                    previousTravelTime = travelTime;
                }

                Assert.That(GetOutboundRoutes(board, 200f), Is.SameAs(routes), "The board should cache route candidates for the level.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void SpyRouteSelector_UsesWeightsAndAvoidsImmediateRepeats()
        {
            Scene scene = EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Additive);

            try
            {
                LevelBoard board = FindComponent<LevelBoard>(scene);
                Assert.That(board.TryBuildRouteGraph(out string error), Is.True, error);
                IList routes = GetOutboundRoutes(board, 200f);
                Type selectorType = typeof(SpySquadController).Assembly.GetType("_Project.Code.App.Game.Spies.SpyRouteSelector");
                Assert.That(selectorType, Is.Not.Null, "A scoped spy route selector should be available.");

                object fastestSelector = Activator.CreateInstance(selectorType);
                Assert.That(SelectRoute(selectorType, fastestSelector, routes, 0f), Is.SameAs(routes[0]));

                object nextRankSelector = Activator.CreateInstance(selectorType);
                Assert.That(SelectRoute(selectorType, nextRankSelector, routes, 0.1f), Is.SameAs(routes[1]));

                object slowestSelector = Activator.CreateInstance(selectorType);
                Assert.That(SelectRoute(selectorType, slowestSelector, routes, 0.999f), Is.SameAs(routes[routes.Count - 1]));

                object repeatSelector = Activator.CreateInstance(selectorType);
                object firstSelection = SelectRoute(selectorType, repeatSelector, routes, 0f);
                object secondSelection = SelectRoute(selectorType, repeatSelector, routes, 0f);
                Assert.That(secondSelection, Is.Not.SameAs(firstSelection));

                Array singleRoute = Array.CreateInstance(routes[0].GetType(), 1);
                singleRoute.SetValue(routes[0], 0);
                object singleRouteSelector = Activator.CreateInstance(selectorType);
                Assert.That(SelectRoute(selectorType, singleRouteSelector, singleRoute, 0f), Is.SameAs(routes[0]));
                Assert.That(SelectRoute(selectorType, singleRouteSelector, singleRoute, 0f), Is.SameAs(routes[0]));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void LevelScene_FailsWhenTargetRoomAccessTileIsUnreachable()
        {
            Scene scene = EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Additive);
            GameObject unreachableObject = null;

            try
            {
                LevelBoard board = FindComponent<LevelBoard>(scene);
                RectTransform tileContainer = board.transform.Find("TileContainer") as RectTransform;
                Assert.That(tileContainer, Is.Not.Null);

                unreachableObject = new GameObject("Unreachable Access Tile", typeof(RectTransform));
                unreachableObject.transform.SetParent(tileContainer, false);
                RectTransform unreachableRect = (RectTransform)unreachableObject.transform;
                unreachableRect.anchorMin = new Vector2(0.5f, 0.5f);
                unreachableRect.anchorMax = new Vector2(0.5f, 0.5f);
                unreachableRect.sizeDelta = new Vector2(100f, 100f);
                unreachableRect.anchoredPosition = new Vector2(5000f, 5000f);
                WalkableTile unreachableTile = unreachableObject.AddComponent<WalkableTile>();

                SerializedObject room = new SerializedObject(board.TargetRoom);
                SerializedProperty accessTiles = room.FindProperty("_accessTiles");
                accessTiles.arraySize = 1;
                accessTiles.GetArrayElementAtIndex(0).objectReferenceValue = unreachableTile;
                room.ApplyModifiedPropertiesWithoutUndo();

                Assert.That(board.TryBuildRouteGraph(out string error), Is.False);
                Assert.That(error, Does.Contain("cannot reach TargetRoom"));
            }
            finally
            {
                if (unreachableObject != null)
                    UnityEngine.Object.DestroyImmediate(unreachableObject);

                EditorSceneManager.CloseScene(scene, true);
            }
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

        private static IList GetOutboundRoutes(LevelBoard board, float moveSpeed)
        {
            MethodInfo method = typeof(LevelBoard).GetMethod("TryGetOutboundRoutes", BindingFlags.Instance | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, "LevelBoard should expose TryGetOutboundRoutes.");

            object[] arguments = { moveSpeed, null, null };
            bool succeeded = (bool)method.Invoke(board, arguments);
            Assert.That(succeeded, Is.True, arguments[2] as string);
            return (IList)arguments[1];
        }

        private static object SelectRoute(Type selectorType, object selector, object routes, float randomValue)
        {
            MethodInfo method = null;
            foreach (MethodInfo candidate in selectorType.GetMethods(BindingFlags.Instance | BindingFlags.Public))
            {
                ParameterInfo[] parameters = candidate.GetParameters();
                if (candidate.Name == "SelectNext" && parameters.Length == 2 && parameters[1].ParameterType == typeof(float))
                {
                    method = candidate;
                    break;
                }
            }

            Assert.That(method, Is.Not.Null, "SpyRouteSelector should expose deterministic weighted selection for a normalized random value.");
            return method.Invoke(selector, new[] { routes, (object)randomValue });
        }
    }
}
