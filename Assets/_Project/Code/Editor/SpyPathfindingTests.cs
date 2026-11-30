using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace _Project.Code.Editor.Tests
{
    public sealed class SpyPathfindingTests
    {
        private const string PathfinderTypeName = "_Project.Code.App.Game.Spies.Pathfinding.RoutePathfinder";

        [Test]
        public void FindShortestPath_ChoosesRouteWithLowestTotalCost()
        {
            float[,] costs = CreateDisconnectedGraph(4);
            AddEdge(costs, 0, 1, 5f);
            AddEdge(costs, 0, 2, 1f);
            AddEdge(costs, 2, 1, 1f);
            AddEdge(costs, 1, 3, 1f);
            AddEdge(costs, 2, 3, 8f);

            IReadOnlyList<int> path = FindPath(costs, 0, 3);

            CollectionAssert.AreEqual(new[] { 0, 2, 1, 3 }, path);
        }

        [Test]
        public void FindShortestPath_ReturnsEmptyWhenDestinationIsDisconnected()
        {
            float[,] costs = CreateDisconnectedGraph(3);
            AddEdge(costs, 0, 1, 1f);

            IReadOnlyList<int> path = FindPath(costs, 0, 2);

            Assert.That(path, Is.Empty);
        }

        [Test]
        public void FindShortestPath_ReturnsSingleNodeWhenStartIsDestination()
        {
            float[,] costs = CreateDisconnectedGraph(2);

            IReadOnlyList<int> path = FindPath(costs, 1, 1);

            CollectionAssert.AreEqual(new[] { 1 }, path);
        }

        [Test]
        public void FindAllSimplePaths_ReturnsEveryLoopFreePathSortedByCost()
        {
            float[,] costs = CreateDisconnectedGraph(5);
            AddEdge(costs, 0, 1, 1f);
            AddEdge(costs, 1, 4, 1f);
            AddEdge(costs, 0, 2, 1f);
            AddEdge(costs, 2, 3, 1f);
            AddEdge(costs, 3, 4, 1f);
            AddEdge(costs, 1, 2, 0.5f);

            IReadOnlyList<int[]> paths = FindAllPaths(costs, 0, 4);

            Assert.That(paths, Has.Count.EqualTo(4));
            CollectionAssert.AreEqual(new[] { 0, 1, 4 }, paths[0]);
            CollectionAssert.AreEqual(new[] { 0, 2, 1, 4 }, paths[1]);
            CollectionAssert.AreEqual(new[] { 0, 2, 3, 4 }, paths[2]);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, paths[3]);
        }

        [Test]
        public void FindAllSimplePaths_StopsAtTheFirstReachedDestination()
        {
            float[,] costs = CreateDisconnectedGraph(5);
            AddEdge(costs, 0, 1, 1f);
            AddEdge(costs, 1, 3, 1f);
            AddEdge(costs, 3, 4, 1f);
            AddEdge(costs, 0, 2, 1f);
            AddEdge(costs, 2, 4, 1f);

            IReadOnlyList<int[]> paths = FindAllPaths(costs, 0, 3, 4);

            Assert.That(paths, Has.Count.EqualTo(2));
            CollectionAssert.AreEqual(new[] { 0, 1, 3 }, paths[0]);
            CollectionAssert.AreEqual(new[] { 0, 2, 4 }, paths[1]);
        }

        [Test]
        public void FindAllSimplePaths_ReturnsEmptyWhenAllDestinationsAreDisconnected()
        {
            float[,] costs = CreateDisconnectedGraph(3);
            AddEdge(costs, 0, 1, 1f);

            IReadOnlyList<int[]> paths = FindAllPaths(costs, 0, 2);

            Assert.That(paths, Is.Empty);
        }

        private static IReadOnlyList<int> FindPath(float[,] costs, int start, int destination)
        {
            Type pathfinderType = null;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                pathfinderType = assembly.GetType(PathfinderTypeName, false);
                if (pathfinderType != null)
                    break;
            }

            Assert.That(pathfinderType, Is.Not.Null, "The route pathfinder should be available in the runtime assembly.");

            MethodInfo method = pathfinderType.GetMethod("FindShortestPath", BindingFlags.Public | BindingFlags.Static);
            Assert.That(method, Is.Not.Null, "The route pathfinder should expose FindShortestPath.");

            return (IReadOnlyList<int>)method.Invoke(null, new object[] { costs, start, destination });
        }

        private static IReadOnlyList<int[]> FindAllPaths(float[,] costs, int start, params int[] destinations)
        {
            Type pathfinderType = FindPathfinderType();
            Assert.That(pathfinderType, Is.Not.Null, "The route pathfinder should be available in the runtime assembly.");

            MethodInfo method = pathfinderType.GetMethod(
                "FindAllSimplePaths",
                BindingFlags.Public | BindingFlags.Static,
                null,
                new[] { typeof(float[,]), typeof(int), typeof(IReadOnlyList<int>) },
                null);
            Assert.That(method, Is.Not.Null, "The route pathfinder should expose FindAllSimplePaths.");

            IEnumerable rawPaths = (IEnumerable)method.Invoke(null, new object[] { costs, start, destinations });
            List<int[]> paths = new List<int[]>();
            foreach (IEnumerable rawPath in rawPaths)
            {
                List<int> path = new List<int>();
                foreach (object index in rawPath)
                    path.Add((int)index);
                paths.Add(path.ToArray());
            }

            return paths;
        }

        private static Type FindPathfinderType()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type pathfinderType = assembly.GetType(PathfinderTypeName, false);
                if (pathfinderType != null)
                    return pathfinderType;
            }

            return null;
        }

        private static float[,] CreateDisconnectedGraph(int nodeCount)
        {
            float[,] costs = new float[nodeCount, nodeCount];
            for (int row = 0; row < nodeCount; row++)
            {
                for (int column = 0; column < nodeCount; column++)
                    costs[row, column] = row == column ? 0f : float.PositiveInfinity;
            }

            return costs;
        }

        private static void AddEdge(float[,] costs, int from, int to, float cost)
        {
            costs[from, to] = cost;
            costs[to, from] = cost;
        }
    }
}
