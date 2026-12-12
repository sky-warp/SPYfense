using _Project.Code.App.Game.GameLevel;
using _Project.Code.App.Game.Guardian;
using _Project.Code.Data.Spies;
using UnityEngine;

namespace _Project.Code.App.Game.Spies
{
    public sealed class SpyAbilities
    {
        private const float HalfTurn = 180f;

        private readonly LevelGrid _grid;

        public SpyAbilities(LevelGrid grid)
        {
            _grid = grid;
        }

        public void ReactToGuard(SpyAgent spy, GuardDuty guard)
        {
            if (spy.Type == SpyType.Assassin && spy.TryUseAbility())
            {
                Ambush(spy, guard);
            }
        }

        private void Ambush(SpyAgent spy, GuardDuty guard)
        {
            spy.PlaceAt(QueryBackOf(guard.Guard));
            guard.KnockOut(spy.AbilityDuration);
        }

        private Vector2 QueryBackOf(Watcher guard)
        {
            Vector2Int cell = _grid.CellAt(guard.Position);

            float backFacing = _grid.QueryCorridorFacing(cell, guard.Facing + HalfTurn);

            return _grid.QueryLanding(_grid.CenterOf(cell), VisionCone.ToDirection(backFacing) * _grid.CellSize,
                Vector2.zero);
        }
    }
}