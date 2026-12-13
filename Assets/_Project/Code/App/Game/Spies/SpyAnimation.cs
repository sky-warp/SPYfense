using _Project.Code.Data.Spies;
using UnityEngine;

namespace _Project.Code.App.Game.Spies
{
    public sealed class SpyAnimation
    {
        private const float MinStepSqr = 0.0001f;
        private const float DiagonalTolerance = 1.01f;

        private readonly SpySprites _facingLeft;
        private readonly SpySprites _facingRight;
        private readonly SpySprites _facingDown;
        private readonly SpySprites _facingUp;
        private readonly float _runFrameRate;

        private SpySprites _facing;
        private float _runTime;

        public Sprite StandingSprite => QueryFrame(_facing.Run, 0);
        public Sprite LastKnownSprite => _facing.LastKnown;
        public Sprite DeadSprite => _facing.Dead;

        public SpyAnimation(SpySprites facingLeft, SpySprites facingRight, SpySprites facingDown, SpySprites facingUp,
            float runFrameRate)
        {
            _facingLeft = facingLeft;
            _facingRight = facingRight;
            _facingDown = facingDown;
            _facingUp = facingUp;
            _runFrameRate = runFrameRate;
            _facing = facingDown;
        }

        public Sprite Advance(Vector2 step, float deltaTime, bool isStunned, bool isStartled, bool isCarrying,
            bool isUsingAbility)
        {
            if (isStunned)
            {
                return _facing.Stunned;
            }

            if (isStartled && !isCarrying && !isUsingAbility)
            {
                return _facing.Spotted;
            }

            if (step.sqrMagnitude <= MinStepSqr)
            {
                _runTime = 0f;
                return QueryFrame(QueryCycle(isCarrying, isUsingAbility), 0);
            }

            _facing = Face(step);
            Sprite frame = QueryFrame(QueryCycle(isCarrying, isUsingAbility), (int)(_runTime * _runFrameRate));
            _runTime += deltaTime;
            return frame;
        }

        private Sprite[] QueryCycle(bool isCarrying, bool isUsingAbility)
        {
            if (isCarrying)
            {
                return _facing.Carry;
            }

            return isUsingAbility ? _facing.Ability : _facing.Run;
        }

        private SpySprites Face(Vector2 step)
        {
            if (Mathf.Abs(step.x) * DiagonalTolerance >= Mathf.Abs(step.y))
            {
                return step.x < 0f ? _facingLeft : _facingRight;
            }

            return step.y < 0f ? _facingDown : _facingUp;
        }

        private static Sprite QueryFrame(Sprite[] cycle, int frame)
        {
            if (cycle == null || cycle.Length == 0)
            {
                return null;
            }

            return cycle[frame % cycle.Length];
        }
    }
}