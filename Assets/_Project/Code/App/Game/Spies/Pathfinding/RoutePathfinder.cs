using System;
using System.Collections.Generic;

namespace _Project.Code.App.Game.Spies.Pathfinding
{
    public static class RoutePathfinder
    {
        public static IReadOnlyList<int> FindShortestPath(float[,] edgeCosts, int startIndex, int destinationIndex)
        {
            return FindShortestPath(edgeCosts, startIndex, destinationIndex, null);
        }

        public static IReadOnlyList<int> FindShortestPath(
            float[,] edgeCosts,
            int startIndex,
            int destinationIndex,
            IReadOnlyList<int> blockedIntermediateNodeIndices)
        {
            ValidateGraph(edgeCosts, startIndex, destinationIndex);

            int nodeCount = edgeCosts.GetLength(0);
            bool[] blockedNodes = new bool[nodeCount];
            if (blockedIntermediateNodeIndices != null)
            {
                foreach (int blockedNodeIndex in blockedIntermediateNodeIndices)
                {
                    if (blockedNodeIndex < 0 || blockedNodeIndex >= nodeCount)
                        throw new ArgumentOutOfRangeException(nameof(blockedIntermediateNodeIndices));

                    blockedNodes[blockedNodeIndex] = true;
                }
            }

            blockedNodes[destinationIndex] = false;
            bool[] destinations = new bool[nodeCount];
            destinations[destinationIndex] = true;

            return FindShortestPathToAny(edgeCosts, startIndex, destinations, blockedNodes,
                new List<(int From, int To)>());
        }

        public static IReadOnlyList<IReadOnlyList<int>> FindShortestPaths(
            float[,] edgeCosts,
            int startIndex,
            IReadOnlyList<int> destinationIndices,
            int maxPathCount)
        {
            ValidateGraph(edgeCosts, startIndex, startIndex);
            if (destinationIndices == null)
                throw new ArgumentNullException(nameof(destinationIndices));

            if (maxPathCount < 1)
                throw new ArgumentOutOfRangeException(nameof(maxPathCount));

            int nodeCount = edgeCosts.GetLength(0);
            bool[] destinations = new bool[nodeCount];
            foreach (int destinationIndex in destinationIndices)
            {
                if (destinationIndex < 0 || destinationIndex >= nodeCount)
                    throw new ArgumentOutOfRangeException(nameof(destinationIndices));

                destinations[destinationIndex] = true;
            }

            List<IReadOnlyList<int>> paths = new();
            bool[] blockedNodes = new bool[nodeCount];
            List<(int From, int To)> blockedEdges = new();

            IReadOnlyList<int> shortestPath =
                FindShortestPathToAny(edgeCosts, startIndex, destinations, blockedNodes, blockedEdges);
            if (shortestPath.Count == 0)
                return paths;

            paths.Add(shortestPath);
            List<IReadOnlyList<int>> candidates = new();

            while (paths.Count < maxPathCount)
            {
                IReadOnlyList<int> previousPath = paths[paths.Count - 1];
                for (int spurIndex = 0; spurIndex < previousPath.Count - 1; spurIndex++)
                {
                    BlockTakenBranches(paths, previousPath, spurIndex, blockedNodes, blockedEdges);
                    IReadOnlyList<int> spurPath = FindShortestPathToAny(
                        edgeCosts, previousPath[spurIndex], destinations, blockedNodes, blockedEdges);

                    if (spurPath.Count > 0)
                        AddIfNew(candidates, JoinPath(previousPath, spurIndex, spurPath));
                }

                if (candidates.Count == 0)
                    break;

                int cheapestIndex = FindCheapestPathIndex(edgeCosts, candidates);
                paths.Add(candidates[cheapestIndex]);
                candidates.RemoveAt(cheapestIndex);
            }

            return paths;
        }

        private static IReadOnlyList<int> FindShortestPathToAny(
            float[,] edgeCosts,
            int startIndex,
            bool[] destinations,
            bool[] blockedNodes,
            List<(int From, int To)> blockedEdges)
        {
            int nodeCount = edgeCosts.GetLength(0);
            float[] distances = new float[nodeCount];
            int[] previousNodes = new int[nodeCount];
            bool[] visited = new bool[nodeCount];

            for (int node = 0; node < nodeCount; node++)
            {
                distances[node] = float.PositiveInfinity;
                previousNodes[node] = -1;
            }

            distances[startIndex] = 0f;

            for (int iteration = 0; iteration < nodeCount; iteration++)
            {
                int currentNode = FindClosestUnvisitedNode(distances, visited);
                if (currentNode < 0 || float.IsPositiveInfinity(distances[currentNode]))
                    break;

                if (destinations[currentNode])
                    return ReconstructPath(previousNodes, startIndex, currentNode);

                visited[currentNode] = true;

                for (int neighbor = 0; neighbor < nodeCount; neighbor++)
                {
                    if (visited[neighbor] || neighbor == currentNode || blockedNodes[neighbor])
                        continue;

                    float edgeCost = edgeCosts[currentNode, neighbor];
                    if (float.IsPositiveInfinity(edgeCost) || IsBlocked(blockedEdges, currentNode, neighbor))
                        continue;

                    float nextDistance = distances[currentNode] + edgeCost;
                    if (nextDistance >= distances[neighbor])
                        continue;

                    distances[neighbor] = nextDistance;
                    previousNodes[neighbor] = currentNode;
                }
            }

            return Array.Empty<int>();
        }

        private static void BlockTakenBranches(
            IReadOnlyList<IReadOnlyList<int>> paths,
            IReadOnlyList<int> previousPath,
            int spurIndex,
            bool[] blockedNodes,
            List<(int From, int To)> blockedEdges)
        {
            Array.Clear(blockedNodes, 0, blockedNodes.Length);
            blockedEdges.Clear();

            for (int index = 0; index < spurIndex; index++)
                blockedNodes[previousPath[index]] = true;

            foreach (IReadOnlyList<int> path in paths)
            {
                if (path.Count > spurIndex + 1 && StartsWith(path, previousPath, spurIndex + 1))
                    blockedEdges.Add((path[spurIndex], path[spurIndex + 1]));
            }
        }

        private static bool IsBlocked(List<(int From, int To)> blockedEdges, int from, int to)
        {
            foreach ((int blockedFrom, int blockedTo) in blockedEdges)
            {
                if (blockedFrom == from && blockedTo == to)
                    return true;
            }

            return false;
        }

        private static int[] JoinPath(IReadOnlyList<int> rootSource, int spurIndex, IReadOnlyList<int> spurPath)
        {
            int[] path = new int[spurIndex + spurPath.Count];
            for (int index = 0; index < spurIndex; index++)
                path[index] = rootSource[index];

            for (int index = 0; index < spurPath.Count; index++)
                path[spurIndex + index] = spurPath[index];

            return path;
        }

        private static void AddIfNew(List<IReadOnlyList<int>> paths, IReadOnlyList<int> path)
        {
            foreach (IReadOnlyList<int> existingPath in paths)
            {
                if (existingPath.Count == path.Count && StartsWith(existingPath, path, path.Count))
                    return;
            }

            paths.Add(path);
        }

        private static bool StartsWith(IReadOnlyList<int> path, IReadOnlyList<int> prefixSource, int prefixLength)
        {
            for (int index = 0; index < prefixLength; index++)
            {
                if (path[index] != prefixSource[index])
                    return false;
            }

            return true;
        }

        private static int FindCheapestPathIndex(float[,] edgeCosts, IReadOnlyList<IReadOnlyList<int>> paths)
        {
            int cheapestIndex = 0;
            for (int index = 1; index < paths.Count; index++)
            {
                if (ComparePathsByCost(edgeCosts, paths[index], paths[cheapestIndex]) < 0)
                    cheapestIndex = index;
            }

            return cheapestIndex;
        }

        private static void ValidateGraph(float[,] edgeCosts, int startIndex, int destinationIndex)
        {
            if (edgeCosts == null)
                throw new ArgumentNullException(nameof(edgeCosts));

            int nodeCount = edgeCosts.GetLength(0);
            if (nodeCount == 0 || edgeCosts.GetLength(1) != nodeCount)
                throw new ArgumentException("Route cost matrix must be a non-empty square matrix.", nameof(edgeCosts));

            if (startIndex < 0 || startIndex >= nodeCount)
                throw new ArgumentOutOfRangeException(nameof(startIndex));

            if (destinationIndex < 0 || destinationIndex >= nodeCount)
                throw new ArgumentOutOfRangeException(nameof(destinationIndex));

            for (int row = 0; row < nodeCount; row++)
            {
                for (int column = 0; column < nodeCount; column++)
                {
                    float cost = edgeCosts[row, column];
                    if (float.IsNaN(cost) || float.IsNegativeInfinity(cost) || cost < 0f)
                        throw new ArgumentException(
                            "Route edge costs must be non-negative finite values or positive infinity for no edge.",
                            nameof(edgeCosts));
                }
            }
        }

        private static int FindClosestUnvisitedNode(float[] distances, bool[] visited)
        {
            int closestNode = -1;
            float closestDistance = float.PositiveInfinity;

            for (int node = 0; node < distances.Length; node++)
            {
                if (visited[node] || distances[node] >= closestDistance)
                    continue;

                closestNode = node;
                closestDistance = distances[node];
            }

            return closestNode;
        }

        private static int ComparePathsByCost(float[,] edgeCosts, IReadOnlyList<int> first, IReadOnlyList<int> second)
        {
            float firstCost = GetPathCost(edgeCosts, first);
            float secondCost = GetPathCost(edgeCosts, second);
            int costComparison = firstCost.CompareTo(secondCost);
            if (costComparison != 0)
                return costComparison;

            int sharedLength = Math.Min(first.Count, second.Count);
            for (int index = 0; index < sharedLength; index++)
            {
                int nodeComparison = first[index].CompareTo(second[index]);
                if (nodeComparison != 0)
                    return nodeComparison;
            }

            return first.Count.CompareTo(second.Count);
        }

        private static float GetPathCost(float[,] edgeCosts, IReadOnlyList<int> path)
        {
            float cost = 0f;
            for (int index = 1; index < path.Count; index++)
                cost += edgeCosts[path[index - 1], path[index]];

            return cost;
        }

        private static IReadOnlyList<int> ReconstructPath(int[] previousNodes, int startIndex, int destinationIndex)
        {
            Stack<int> reversePath = new Stack<int>();
            int currentNode = destinationIndex;

            while (currentNode >= 0)
            {
                reversePath.Push(currentNode);
                if (currentNode == startIndex)
                {
                    int[] path = new int[reversePath.Count];
                    for (int index = 0; index < path.Length; index++)
                        path[index] = reversePath.Pop();
                    return path;
                }

                currentNode = previousNodes[currentNode];
            }

            return Array.Empty<int>();
        }
    }
}