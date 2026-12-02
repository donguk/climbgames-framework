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
        /// 수평 단위 방향을 구함. 수평 길이² 가 minSqrMagnitude 이하거나 유한하지 않으면 false (direction = zero).
        /// 실패했을 때 처리(zero 반환, 건너뜀, 다른 방향)는 호출하는 쪽이 정함.
        /// </summary>
        public static bool TryFlatNormalize(this Vector3 v, out Vector3 direction, float minSqrMagnitude = MinSqrMagnitude)
        {
            Vector3 flat = v.Flatten();
            if (flat.IsFinite() && flat.sqrMagnitude > minSqrMagnitude)
            {
                direction = flat.normalized;
                return true;
            }

            direction = Vector3.zero;
            return false;
        }

        /// <summary>
        /// 수평 단위 방향. 길이가 0 근처거나 유한하지 않으면 fallback 의 수평 단위 방향, 그것도 0 이면 Vector3.forward.
        /// </summary>
        public static Vector3 FlatNormalized(this Vector3 v, Vector3 fallback)
        {
            if (v.TryFlatNormalize(out Vector3 direction))
                return direction;

            if (fallback.TryFlatNormalize(out direction))
                return direction;

            return Vector3.forward;
        }
    }
}
