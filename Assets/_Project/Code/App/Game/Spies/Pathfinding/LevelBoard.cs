using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.App.Game.Spies.Pathfinding
{
    [DisallowMultipleComponent]
    public sealed class LevelBoard : MonoBehaviour
    {
        [SerializeField] private RectTransform _boardRoot;
        [SerializeField] private Transform _tileContainer;
        [SerializeField] private RoomTarget _targetRoom;
        [SerializeField, Min(0f)] private float _adjacencyTolerance = 1f;

        private readonly List<WalkableTile> _tiles = new List<WalkableTile>();
        private readonly List<EntrancePoint> _entrances = new List<EntrancePoint>();
        private readonly Dictionary<WalkableTile, int> _tileIndices = new Dictionary<WalkableTile, int>();
        private float[,] _edgeCosts;
        private Rect _targetRoomInterior;
        private IReadOnlyList<OutboundRouteCandidate> _outboundRoutes;
        private float _outboundRoutesMoveSpeed;

        public RectTransform BoardRoot => _boardRoot;
        public RoomTarget TargetRoom => _targetRoom;
        public IReadOnlyList<EntrancePoint> Entrances => _entrances;
        public EntrancePoint SpawnEntrance { get; private set; }
        public bool IsBuilt { get; private set; }

        public bool TryBuildRouteGraph(out string error)
        {
            IsBuilt = false;
            SpawnEntrance = null;
            _tiles.Clear();
            _entrances.Clear();
            _tileIndices.Clear();
            _edgeCosts = null;
            _outboundRoutes = null;
            _outboundRoutesMoveSpeed = 0f;

            if (_boardRoot == null || _tileContainer == null || _targetRoom == null)
                return Fail("LevelBoard requires a board root, tile container, and target room.", out error);

            _tileContainer.GetComponentsInChildren(true, _tiles);
            _entrances.AddRange(GetComponentsInChildren<EntrancePoint>(true));

            if (_tiles.Count == 0)
                return Fail("LevelBoard has no walkable tiles.", out error);

            if (_targetRoom.AccessTiles == null || _targetRoom.AccessTiles.Count == 0)
                return Fail("TargetRoom must reference at least one walkable access tile.", out error);

            if (_entrances.Count == 0)
                return Fail("LevelBoard has no entrance points.", out error);

            for (int index = 0; index < _tiles.Count; index++)
            {
                if (_tiles[index] == null || _tiles[index].RectTransform == null)
                    return Fail("Every walkable tile must have a RectTransform.", out error);

                _tileIndices[_tiles[index]] = index;
            }

            int spawnEntranceCount = 0;
            foreach (EntrancePoint entrance in _entrances)
            {
                if (entrance.ConnectedTile == null || !_tileIndices.ContainsKey(entrance.ConnectedTile))
                    return Fail($"Entrance '{entrance.name}' must reference a walkable tile in this board.", out error);

                if (!entrance.IsSpawnEntrance)
                    continue;

                SpawnEntrance = entrance;
                spawnEntranceCount++;
            }

            if (spawnEntranceCount != 1)
                return Fail("LevelBoard requires exactly one spawn entrance.", out error);

            foreach (WalkableTile accessTile in _targetRoom.AccessTiles)
            {
                if (accessTile == null || !_tileIndices.ContainsKey(accessTile))
                    return Fail("TargetRoom access tiles must belong to this board.", out error);
            }

            BuildEdgeCosts();
            Rect roomBounds = GetBoardBounds(_targetRoom.RectTransform);
            _targetRoomInterior = Rect.MinMaxRect(
                roomBounds.xMin + _adjacencyTolerance,
                roomBounds.yMin + _adjacencyTolerance,
                roomBounds.xMax - _adjacencyTolerance,
                roomBounds.yMax - _adjacencyTolerance);

            bool spawnCanReachRoom = false;
            foreach (WalkableTile accessTile in _targetRoom.AccessTiles)
            {
                if (!TryGetTilePath(SpawnEntrance.ConnectedTile, accessTile, _targetRoom.AccessTiles, out _))
                    continue;

                spawnCanReachRoom = true;
                break;
            }

            if (!spawnCanReachRoom)
                return Fail("The spawn entrance cannot reach TargetRoom.", out error);

            if (!HasReachableExitFromTarget())
                return Fail("TargetRoom cannot reach any entrance.", out error);

            IsBuilt = true;
            error = null;
            return true;
        }

        public bool TryGetOutboundRoute(out IReadOnlyList<Vector2> route, out string error)
        {
            route = Array.Empty<Vector2>();
            if (!IsBuilt)
                return Fail("LevelBoard route graph has not been built.", out error);

            List<Vector2> bestRoute = null;
            float bestCost = float.PositiveInfinity;

            foreach (WalkableTile accessTile in _targetRoom.AccessTiles)
            {
                if (!TryGetTilePath(SpawnEntrance.ConnectedTile, accessTile, _targetRoom.AccessTiles, out IReadOnlyList<WalkableTile> tiles))
                    continue;

                float cost = GetPathCost(tiles) + Vector2.Distance(GetBoardPosition(SpawnEntrance.RectTransform), GetTilePosition(SpawnEntrance.ConnectedTile)) +
                             Vector2.Distance(GetTilePosition(accessTile), GetBoardPosition(_targetRoom.RectTransform));

                if (cost >= bestCost)
                    continue;

                bestCost = cost;
                bestRoute = CreateRoute(GetBoardPosition(SpawnEntrance.RectTransform), tiles, GetBoardPosition(_targetRoom.RectTransform));
            }

            if (bestRoute == null)
                return Fail("The spawn entrance cannot reach TargetRoom.", out error);

            route = bestRoute;
            error = null;
            return true;
        }

        public bool TryGetOutboundRoutes(
            float moveSpeed,
            out IReadOnlyList<OutboundRouteCandidate> routes,
            out string error)
        {
            routes = Array.Empty<OutboundRouteCandidate>();
            if (!IsBuilt)
                return Fail("LevelBoard route graph has not been built.", out error);

            if (float.IsNaN(moveSpeed) || float.IsInfinity(moveSpeed) || moveSpeed <= 0f)
                return Fail("Spy move speed must be a positive finite value.", out error);

            if (_outboundRoutes != null && Mathf.Approximately(_outboundRoutesMoveSpeed, moveSpeed))
            {
                routes = _outboundRoutes;
                error = null;
                return true;
            }

            List<int> destinationIndices = new List<int>(_targetRoom.AccessTiles.Count);
            HashSet<int> uniqueDestinations = new HashSet<int>();
            foreach (WalkableTile accessTile in _targetRoom.AccessTiles)
            {
                if (!_tileIndices.TryGetValue(accessTile, out int destinationIndex) || !uniqueDestinations.Add(destinationIndex))
                    continue;

                destinationIndices.Add(destinationIndex);
            }

            int startIndex = _tileIndices[SpawnEntrance.ConnectedTile];
            IReadOnlyList<IReadOnlyList<int>> tilePaths = RoutePathfinder.FindAllSimplePaths(_edgeCosts, startIndex, destinationIndices);
            if (tilePaths.Count == 0)
                return Fail("The spawn entrance cannot reach TargetRoom.", out error);

            Vector2 entrancePosition = GetBoardPosition(SpawnEntrance.RectTransform);
            Vector2 targetPosition = GetBoardPosition(_targetRoom.RectTransform);
            List<OutboundRouteData> routeData = new List<OutboundRouteData>(tilePaths.Count);

            foreach (IReadOnlyList<int> tilePath in tilePaths)
            {
                List<WalkableTile> tiles = new List<WalkableTile>(tilePath.Count);
                foreach (int tileIndex in tilePath)
                    tiles.Add(_tiles[tileIndex]);

                WalkableTile firstTile = tiles[0];
                WalkableTile lastTile = tiles[tiles.Count - 1];
                float distance = Vector2.Distance(entrancePosition, GetTilePosition(firstTile)) +
                                 GetPathCost(tiles) +
                                 Vector2.Distance(GetTilePosition(lastTile), targetPosition);
                IReadOnlyList<Vector2> movementPositions = CreateRoute(entrancePosition, tiles, targetPosition);

                routeData.Add(new OutboundRouteData(tiles, movementPositions, distance / moveSpeed));
            }

            routeData.Sort(CompareOutboundRoutes);
            List<OutboundRouteCandidate> candidates = new List<OutboundRouteCandidate>(routeData.Count);
            for (int index = 0; index < routeData.Count; index++)
            {
                OutboundRouteData candidate = routeData[index];
                candidates.Add(new OutboundRouteCandidate(
                    candidate.TileSequence,
                    candidate.MovementPositions,
                    candidate.TravelTimeSeconds,
                    index + 1f));
            }

            _outboundRoutes = Array.AsReadOnly(candidates.ToArray());
            _outboundRoutesMoveSpeed = moveSpeed;
            routes = _outboundRoutes;
            error = null;
            return true;
        }

        public bool TryGetNearestExitRoute(out EntrancePoint entrance, out IReadOnlyList<Vector2> route, out string error)
        {
            entrance = null;
            route = Array.Empty<Vector2>();
            if (!IsBuilt)
                return Fail("LevelBoard route graph has not been built.", out error);

            float bestCost = float.PositiveInfinity;
            List<Vector2> bestRoute = null;
            Vector2 targetPosition = GetBoardPosition(_targetRoom.RectTransform);

            foreach (WalkableTile accessTile in _targetRoom.AccessTiles)
            {
                foreach (EntrancePoint candidate in _entrances)
                {
                    if (!TryGetTilePath(accessTile, candidate.ConnectedTile, _targetRoom.AccessTiles, out IReadOnlyList<WalkableTile> tiles))
                        continue;

                    Vector2 entrancePosition = GetBoardPosition(candidate.RectTransform);
                    float cost = Vector2.Distance(targetPosition, GetTilePosition(accessTile)) + GetPathCost(tiles) +
                                 Vector2.Distance(GetTilePosition(candidate.ConnectedTile), entrancePosition);
                    if (cost >= bestCost)
                        continue;

                    List<Vector2> candidateRoute = CreateRoute(targetPosition, tiles, entrancePosition);
                    if (CrossesTargetRoom(candidateRoute))
                        continue;

                    bestCost = cost;
                    entrance = candidate;
                    bestRoute = candidateRoute;
                }
            }

            if (entrance == null)
                return Fail("TargetRoom cannot reach any entrance.", out error);

            route = bestRoute;
            error = null;
            return true;
        }

        public bool TryGetTilePath(WalkableTile start, WalkableTile destination, out IReadOnlyList<WalkableTile> path)
        {
            return TryGetTilePath(start, destination, null, out path);
        }

        public bool TryGetTilePath(
            WalkableTile start,
            WalkableTile destination,
            IReadOnlyList<WalkableTile> blockedIntermediateTiles,
            out IReadOnlyList<WalkableTile> path)
        {
            path = Array.Empty<WalkableTile>();
            if (_edgeCosts == null || start == null || destination == null ||
                !_tileIndices.TryGetValue(start, out int startIndex) ||
                !_tileIndices.TryGetValue(destination, out int destinationIndex))
                return false;

            List<int> blockedIndices = null;
            if (blockedIntermediateTiles != null)
            {
                blockedIndices = new List<int>(blockedIntermediateTiles.Count);
                foreach (WalkableTile blockedTile in blockedIntermediateTiles)
                {
                    if (blockedTile != null && _tileIndices.TryGetValue(blockedTile, out int blockedIndex))
                        blockedIndices.Add(blockedIndex);
                }
            }

            IReadOnlyList<int> indices = RoutePathfinder.FindShortestPath(
                _edgeCosts,
                startIndex,
                destinationIndex,
                blockedIndices);
            if (indices.Count == 0)
                return false;

            List<WalkableTile> tiles = new List<WalkableTile>(indices.Count);
            foreach (int index in indices)
                tiles.Add(_tiles[index]);

            path = tiles;
            return true;
        }

        public bool TryGetExitRoute(
            Vector2 startPosition,
            WalkableTile startTile,
            EntrancePoint entrance,
            out IReadOnlyList<Vector2> route)
        {
            return TryGetExitRoute(startPosition, startTile, entrance, null, out route);
        }

        public bool TryGetExitRoute(
            Vector2 startPosition,
            WalkableTile startTile,
            EntrancePoint entrance,
            IReadOnlyList<WalkableTile> blockedIntermediateTiles,
            out IReadOnlyList<Vector2> route)
        {
            route = Array.Empty<Vector2>();
            if (!IsBuilt || entrance == null ||
                !TryGetTilePath(startTile, entrance.ConnectedTile, blockedIntermediateTiles, out IReadOnlyList<WalkableTile> tiles))
                return false;

            List<Vector2> exitRoute = CreateRoute(startPosition, tiles, GetBoardPosition(entrance.RectTransform));
            if (CrossesTargetRoom(exitRoute))
                return false;

            route = exitRoute;
            return true;
        }

        public Vector2 GetTilePosition(WalkableTile tile)
        {
            return GetBoardPosition(tile.RectTransform);
        }

        public Vector2 GetBoardPosition(RectTransform rectTransform)
        {
            Vector3 localPosition = _boardRoot.InverseTransformPoint(rectTransform.position);
            return new Vector2(localPosition.x, localPosition.y);
        }

        public WalkableTile FindNearestTile(Vector2 boardPosition)
        {
            WalkableTile nearestTile = null;
            WalkableTile nearestTileAcrossRoom = null;
            float nearestDistance = float.PositiveInfinity;
            float nearestDistanceAcrossRoom = float.PositiveInfinity;

            foreach (WalkableTile tile in _tiles)
            {
                Vector2 tilePosition = GetTilePosition(tile);
                float distance = (tilePosition - boardPosition).sqrMagnitude;
                if (CrossesTargetRoom(boardPosition, tilePosition))
                {
                    if (distance < nearestDistanceAcrossRoom)
                    {
                        nearestDistanceAcrossRoom = distance;
                        nearestTileAcrossRoom = tile;
                    }

                    continue;
                }

                if (distance >= nearestDistance)
                    continue;

                nearestDistance = distance;
                nearestTile = tile;
            }

            return nearestTile != null ? nearestTile : nearestTileAcrossRoom;
        }

        public IReadOnlyList<Vector2> GetTilePathPositions(IReadOnlyList<WalkableTile> tiles)
        {
            List<Vector2> positions = new List<Vector2>(tiles.Count);
            foreach (WalkableTile tile in tiles)
                positions.Add(GetTilePosition(tile));
            return positions;
        }

        private void BuildEdgeCosts()
        {
            int tileCount = _tiles.Count;
            _edgeCosts = new float[tileCount, tileCount];
            Rect[] tileBounds = new Rect[tileCount];
            Vector2[] tilePositions = new Vector2[tileCount];

            for (int index = 0; index < tileCount; index++)
            {
                tileBounds[index] = GetBoardBounds(_tiles[index].RectTransform);
                tilePositions[index] = GetTilePosition(_tiles[index]);

                for (int other = 0; other < tileCount; other++)
                    _edgeCosts[index, other] = index == other ? 0f : float.PositiveInfinity;
            }

            for (int first = 0; first < tileCount; first++)
            {
                for (int second = first + 1; second < tileCount; second++)
                {
                    if (!TileAdjacency.AreAdjacent(tileBounds[first], tileBounds[second], _adjacencyTolerance))
                        continue;

                    float distance = Vector2.Distance(tilePositions[first], tilePositions[second]);
                    _edgeCosts[first, second] = distance;
                    _edgeCosts[second, first] = distance;
                }
            }
        }

        private bool CrossesTargetRoom(IReadOnlyList<Vector2> route)
        {
            for (int index = 0; index + 1 < route.Count; index++)
            {
                if (CrossesTargetRoom(route[index], route[index + 1]))
                    return true;
            }

            return false;
        }

        private bool CrossesTargetRoom(Vector2 from, Vector2 to)
        {
            if (_targetRoomInterior.Contains(from))
                return false;

            Vector2 delta = to - from;
            float enter = 0f;
            float exit = 1f;
            return ClipAxis(from.x, delta.x, _targetRoomInterior.xMin, _targetRoomInterior.xMax, ref enter, ref exit) &&
                   ClipAxis(from.y, delta.y, _targetRoomInterior.yMin, _targetRoomInterior.yMax, ref enter, ref exit);
        }

        private static bool ClipAxis(float origin, float delta, float min, float max, ref float enter, ref float exit)
        {
            if (Mathf.Approximately(delta, 0f))
                return origin > min && origin < max;

            float first = (min - origin) / delta;
            float second = (max - origin) / delta;
            enter = Mathf.Max(enter, Mathf.Min(first, second));
            exit = Mathf.Min(exit, Mathf.Max(first, second));
            return enter < exit;
        }

        private Rect GetBoardBounds(RectTransform rectTransform)
        {
            Vector3[] corners = new Vector3[4];
            rectTransform.GetWorldCorners(corners);

            float minimumX = float.PositiveInfinity;
            float minimumY = float.PositiveInfinity;
            float maximumX = float.NegativeInfinity;
            float maximumY = float.NegativeInfinity;

            foreach (Vector3 corner in corners)
            {
                Vector3 localCorner = _boardRoot.InverseTransformPoint(corner);
                minimumX = Mathf.Min(minimumX, localCorner.x);
                minimumY = Mathf.Min(minimumY, localCorner.y);
                maximumX = Mathf.Max(maximumX, localCorner.x);
                maximumY = Mathf.Max(maximumY, localCorner.y);
            }

            return Rect.MinMaxRect(minimumX, minimumY, maximumX, maximumY);
        }

        private bool HasReachableExitFromTarget()
        {
            foreach (WalkableTile accessTile in _targetRoom.AccessTiles)
            {
                foreach (EntrancePoint entrance in _entrances)
                {
                    if (TryGetTilePath(accessTile, entrance.ConnectedTile, _targetRoom.AccessTiles, out _))
                        return true;
                }
            }

            return false;
        }

        private float GetPathCost(IReadOnlyList<WalkableTile> tiles)
        {
            float cost = 0f;
            for (int index = 1; index < tiles.Count; index++)
            {
                int fromIndex = _tileIndices[tiles[index - 1]];
                int toIndex = _tileIndices[tiles[index]];
                cost += _edgeCosts[fromIndex, toIndex];
            }

            return cost;
        }

        private int CompareOutboundRoutes(OutboundRouteData first, OutboundRouteData second)
        {
            int timeComparison = first.TravelTimeSeconds.CompareTo(second.TravelTimeSeconds);
            if (timeComparison != 0)
                return timeComparison;

            int sharedLength = Mathf.Min(first.TileSequence.Count, second.TileSequence.Count);
            for (int index = 0; index < sharedLength; index++)
            {
                int tileComparison = _tileIndices[first.TileSequence[index]].CompareTo(_tileIndices[second.TileSequence[index]]);
                if (tileComparison != 0)
                    return tileComparison;
            }

            return first.TileSequence.Count.CompareTo(second.TileSequence.Count);
        }

        private List<Vector2> CreateRoute(Vector2 start, IReadOnlyList<WalkableTile> tiles, Vector2 end)
        {
            List<Vector2> route = new List<Vector2>(tiles.Count + 2);
            AddIfDifferent(route, start);

            foreach (WalkableTile tile in tiles)
                AddIfDifferent(route, GetTilePosition(tile));

            AddIfDifferent(route, end);
            return route;
        }

        private static void AddIfDifferent(List<Vector2> route, Vector2 position)
        {
            if (route.Count > 0 && (route[route.Count - 1] - position).sqrMagnitude < 0.01f)
                return;

            route.Add(position);
        }

        private static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }

        private sealed class OutboundRouteData
        {
            public IReadOnlyList<WalkableTile> TileSequence { get; }
            public IReadOnlyList<Vector2> MovementPositions { get; }
            public float TravelTimeSeconds { get; }

            public OutboundRouteData(
                IReadOnlyList<WalkableTile> tileSequence,
                IReadOnlyList<Vector2> movementPositions,
                float travelTimeSeconds)
            {
                TileSequence = tileSequence;
                MovementPositions = movementPositions;
                TravelTimeSeconds = travelTimeSeconds;
            }
        }
    }
}
