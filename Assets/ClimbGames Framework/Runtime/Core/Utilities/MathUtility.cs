using UnityEngine;

namespace ClimbGames
{
    // NaN·무한대를 막는 값 정리
    // 표 데이터나 인스펙터 범위를 거치지 않은 값, 물리 계산 결과를 쓰기 전에 거름 (Mathf.Clamp·Max 는 NaN 을 걸러내지 못함)
    public static class MathUtility
    {
        /// <summary>
        /// NaN·무한대면 fallback, 아니면 그대로.
        /// </summary>
        public static float OrDefault(float value, float fallback = 0f)
        {
            return float.IsFinite(value) ? value : fallback;
        }

        /// <summary>
        /// NaN·무한대면 fallback, 아니면 min ~ max 로 Clamp.
        /// </summary>
        public static float ClampFinite(float value, float min, float max, float fallback)
        {
            return float.IsFinite(value) ? Mathf.Clamp(value, min, max) : fallback;
        }

        /// <summary>
        /// NaN·무한대면 0, 아니면 0 이상.
        /// </summary>
        public static float NonNegative(float value)
        {
            return float.IsFinite(value) ? Mathf.Max(0f, value) : 0f;
        }

        /// <summary>
        /// 유한하고 0 보다 큰지.
        /// </summary>
        public static bool IsPositive(float value)
        {
            return float.IsFinite(value) && value > 0f;
        }

        /// <summary>
        /// 유한하고 0 보다 크면 value, 아니면 fallback.
        /// "적용하거나 무시"는 fallback 에 기존 값을 넘김: field = PositiveOr(input, field)
        /// </summary>
        public static float PositiveOr(float value, float fallback)
        {
            return IsPositive(value) ? value : fallback;
        }
    }
}
