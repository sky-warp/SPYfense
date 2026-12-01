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

            if (startIndex == destinationIndex)
                return new[] { startIndex };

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

                if (currentNode == destinationIndex)
                    break;

                visited[currentNode] = true;

                for (int neighbor = 0; neighbor < nodeCount; neighbor++)
                {
                    if (visited[neighbor] || neighbor == currentNode ||
                        (blockedNodes[neighbor] && neighbor != destinationIndex))
                        continue;

                    float edgeCost = edgeCosts[currentNode, neighbor];
                    if (float.IsPositiveInfinity(edgeCost))
                        continue;

                    float nextDistance = distances[currentNode] + edgeCost;
                    if (nextDistance >= distances[neighbor])
                        continue;

                    distances[neighbor] = nextDistance;
                    previousNodes[neighbor] = currentNode;
                }
            }

            if (previousNodes[destinationIndex] < 0)
                return Array.Empty<int>();

            return ReconstructPath(previousNodes, startIndex, destinationIndex);
        }

        public static IReadOnlyList<IReadOnlyList<int>> FindAllSimplePaths(
            float[,] edgeCosts,
            int startIndex,
            IReadOnlyList<int> destinationIndices)
        {
            ValidateGraph(edgeCosts, startIndex, startIndex);
            if (destinationIndices == null)
                throw new ArgumentNullException(nameof(destinationIndices));

            int nodeCount = edgeCosts.GetLength(0);
            bool[] destinations = new bool[nodeCount];
            foreach (int destinationIndex in destinationIndices)
            {
                if (destinationIndex < 0 || destinationIndex >= nodeCount)
                    throw new ArgumentOutOfRangeException(nameof(destinationIndices));

                destinations[destinationIndex] = true;
            }

            if (destinationIndices.Count == 0)
                return Array.Empty<IReadOnlyList<int>>();

            List<IReadOnlyList<int>> paths = new List<IReadOnlyList<int>>();
            List<int> currentPath = new List<int>();
            bool[] visited = new bool[nodeCount];

            Action<int> visit = null;
            visit = node =>
            {
                currentPath.Add(node);
                if (destinations[node])
                {
                    paths.Add(currentPath.ToArray());
                    currentPath.RemoveAt(currentPath.Count - 1);
                    return;
                }

                visited[node] = true;
                for (int neighbor = 0; neighbor < nodeCount; neighbor++)
                {
                    if (visited[neighbor] || float.IsPositiveInfinity(edgeCosts[node, neighbor]))
                        continue;

                    visit(neighbor);
                }

                visited[node] = false;
                currentPath.RemoveAt(currentPath.Count - 1);
            };

            visit(startIndex);
            paths.Sort((first, second) => ComparePathsByCost(edgeCosts, first, second));
            return paths;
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