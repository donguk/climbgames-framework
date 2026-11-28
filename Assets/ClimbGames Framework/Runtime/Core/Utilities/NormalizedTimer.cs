using System;
using UnityEngine;

namespace ClimbGames
{
    /// <summary>
    /// duration 동안 0 → 1 로 진행하는 타이머. 완료되면 onComplete 를 한 번 호출한다.
    /// duration 이 0 이하이면 Value 는 1, IsCompleted 는 true 이며, onComplete 는 다음 Update 에서 호출된다.
    /// </summary>
    public class NormalizedTimer
    {
        protected float duration;
        private float elapsedTime;
        private Action onComplete;

        public float Duration => duration;
        public virtual float Value => duration > 0f ? Mathf.Clamp01(elapsedTime / duration) : 1f;
        public bool IsCompleted => elapsedTime >= duration;

        public NormalizedTimer() : this(1f)
        {
        }

        public NormalizedTimer(float duration)
        {
            Reset(duration);
        }

        public void Update(float deltaTime)
        {
            if (IsCompleted == false)
                elapsedTime += deltaTime;

            if (IsCompleted && onComplete != null)
            {
                var callback = onComplete;
                onComplete = null;
                callback.Invoke();
            }
        }

        /// <summary>경과 시간을 처음(reverse 면 끝)으로 되돌린다. onComplete 는 유지된다.</summary>
        public void Reset(bool reverse = false)
        {
            elapsedTime = reverse ? duration : 0f;
        }

        public void Reset(float duration, Action onComplete = null)
        {
            this.duration = duration;
            this.onComplete = onComplete;

            Reset();
        }
    }
}
