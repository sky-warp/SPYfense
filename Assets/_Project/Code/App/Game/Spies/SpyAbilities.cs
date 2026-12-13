using _Project.Code.App.Game.Guardian;
using _Project.Code.Data.Spies;

namespace _Project.Code.App.Game.Spies
{
    public sealed class SpyAbilities
    {
        public void ReactToGuard(SpyAgent spy, GuardDuty guard)
        {
            if (spy.Type == SpyType.Assassin && spy.TryUseAbility())
            {
                guard.KnockOut(spy.AbilityDuration);
            }
        }
    }
}