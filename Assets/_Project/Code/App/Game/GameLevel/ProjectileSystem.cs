using System.Collections.Generic;
using _Project.Code.App.Game.Spies;
using _Project.Code.Data.Gameplay;
using UnityEngine;

namespace _Project.Code.App.Game.GameLevel
{
    public sealed class ProjectileSystem
    {
        private readonly ProjectileConfig _config;
        private readonly LevelGrid _grid;
        private readonly LevelView _levelView;
        private readonly List<RectTransform> _flying = new();
        private readonly Stack<RectTransform> _idle = new();

        public ProjectileSystem(ProjectileConfig config, LevelGrid grid, LevelView levelView)
        {
            _config = config;
            _grid = grid;
            _levelView = levelView;
        }

        public void Fire(Vector2 origin, Vector2 target)
        {
            RectTransform projectile =
                _idle.Count > 0 ? _idle.Pop() : Object.Instantiate(_config.Prefab, _levelView.transform);
            
            Vector2 direction = target - origin;
            
            projectile.localPosition = origin;
            projectile.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            projectile.SetAsLastSibling();
            projectile.gameObject.SetActive(true);
            
            _flying.Add(projectile);
        }

        public void Tick(float deltaTime, IReadOnlyList<SpyAgent> spies)
        {
            float step = _config.Speed * _grid.CellSize * deltaTime;
            
            for (int index = _flying.Count - 1; index >= 0; index--)
            {
                RectTransform projectile = _flying[index];
                
                Vector2 start = projectile.localPosition;
                Vector2 end = start + (Vector2)(projectile.localRotation * Vector3.right) * step;

                if (!_grid.HasLineOfSight(start, end) || TryHit(start, end, spies))
                {
                    Land(index);
                    continue;
                }

                projectile.localPosition = end;
            }
        }

        private bool TryHit(Vector2 start, Vector2 end, IReadOnlyList<SpyAgent> spies)
        {
            float hitRadius = _config.HitRadius * _grid.CellSize;
            
            SpyAgent nearestSpy = null;
            
            float nearestProgress = float.PositiveInfinity;

            for (int index = 0; index < spies.Count; index++)
            {
                SpyAgent spy = spies[index];
                if (spy.IsDead)
                {
                    continue;
                }

                Vector2 spyPosition = _levelView.ToLocal(spy.transform.position);
                
                float progress = QueryProgressAlong(start, end, spyPosition);
                
                Vector2 closestPoint = Vector2.Lerp(start, end, progress);
                
                if ((spyPosition - closestPoint).sqrMagnitude <= hitRadius * hitRadius && progress < nearestProgress)
                {
                    nearestProgress = progress;
                    nearestSpy = spy;
                }
            }

            if (nearestSpy == null)
            {
                return false;
            }

            nearestSpy.TakeShot();
            
            return true;
        }

        private void Land(int index)
        {
            RectTransform projectile = _flying[index];
            
            projectile.gameObject.SetActive(false);
            
            _flying.RemoveAt(index);
            _idle.Push(projectile);
        }

        private static float QueryProgressAlong(Vector2 start, Vector2 end, Vector2 point)
        {
            Vector2 path = end - start;
            
            float sqrLength = path.sqrMagnitude;
            return sqrLength > 0f ? Mathf.Clamp01(Vector2.Dot(point - start, path) / sqrLength) : 0f;
        }
    }
}