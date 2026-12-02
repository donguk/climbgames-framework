using UnityEngine;

namespace ClimbGames
{
    // 0~1 입력을 0~1 로 바꾸는 이징 곡선 (입력은 Clamp01)
    public static class Easing
    {
        /// <summary>
        /// t³: 처음엔 천천히, 끝에서 빠르게.
        /// </summary>
        public static float InCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t;
        }

        /// <summary>
        /// 1 − (1 − t)³: 처음엔 빠르게, 끝에서 천천히.
        /// </summary>
        public static float OutCubic(float t)
        {
            float u = 1f - Mathf.Clamp01(t);
            return 1f - u * u * u;
        }
    }
}
