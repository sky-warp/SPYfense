using _Project.Code.Data.Spies;
using UnityEngine;

namespace _Project.Code.App.Game.Spies
{
    public sealed class SpyAnimation
    {
        private const float MinStepSqr = 0.0001f;

        private readonly SpySprites _facingLeft;
        private readonly SpySprites _facingRight;
        private readonly SpySprites _facingDown;
        private readonly SpySprites _facingUp;
        private readonly float _runFrameRate;

        private SpySprites _facing;
        private float _runTime;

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

        public Sprite StandingSprite => QueryRunFrame(0);

        public Sprite Advance(Vector2 step, float deltaTime, bool isStunned, bool isStartled)
        {
            if (isStunned)
            {
                return _facing.Stunned;
            }

            if (isStartled)
            {
                return _facing.Spotted;
            }

            if (step.sqrMagnitude <= MinStepSqr)
            {
                _runTime = 0f;
                return StandingSprite;
            }

            _facing = Face(step);
            Sprite frame = QueryRunFrame((int)(_runTime * _runFrameRate));
            _runTime += deltaTime;
            return frame;
        }

        private Sprite QueryRunFrame(int frame)
        {
            Sprite[] run = _facing.Run;
            if (run == null || run.Length == 0)
            {
                return null;
            }

            return run[frame % run.Length];
        }

        private SpySprites Face(Vector2 step)
        {
            if (Mathf.Abs(step.x) >= Mathf.Abs(step.y))
            {
                return step.x < 0f ? _facingLeft : _facingRight;
            }

            return step.y < 0f ? _facingDown : _facingUp;
        }
    }
}