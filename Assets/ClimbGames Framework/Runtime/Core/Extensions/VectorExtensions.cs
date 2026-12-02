using UnityEngine;

namespace ClimbGames
{
    public static class VectorExtensions
    {
        private const float MinSqrMagnitude = 1e-6f;

        /// <summary>
        /// 세 성분이 모두 NaN·무한대가 아닌지.
        /// </summary>
        public static bool IsFinite(this Vector3 v)
        {
            return float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
        }

        /// <summary>
        /// y 를 0 으로 (수평 성분만).
        /// </summary>
        public static Vector3 Flatten(this Vector3 v)
        {
            return new Vector3(v.x, 0f, v.z);
        }

        /// <summary>
        /// 수평 단위 방향. 길이가 0 근처거나 유한하지 않으면 fallback 의 수평 단위 방향, 그것도 0 이면 Vector3.forward.
        /// </summary>
        public static Vector3 FlatNormalized(this Vector3 v, Vector3 fallback)
        {
            Vector3 flat = v.Flatten();
            if (flat.IsFinite() && flat.sqrMagnitude > MinSqrMagnitude)
                return flat.normalized;

            flat = fallback.Flatten();
            if (flat.IsFinite() && flat.sqrMagnitude > MinSqrMagnitude)
                return flat.normalized;

            return Vector3.forward;
        }
    }
}
