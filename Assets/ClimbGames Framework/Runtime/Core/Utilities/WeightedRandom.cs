using System;

namespace ClimbGames
{
    public static class WeightedRandom
    {
        /// <summary>
        /// 가중치에 비례해 0 ~ count-1 중 하나를 고른다. 할당 없음.
        /// weight(i, state) 가 0 이하, NaN, 무한대인 항목은 제외한다. 고를 항목이 없으면 -1.
        /// 클로저 할당을 피하려면 state 로 값을 넘기고 static 람다를 쓴다.
        /// </summary>
        public static int Pick<TState>(int count, TState state, Func<int, TState, float> weight)
        {
            if (count <= 0 || weight == null)
                return -1;

            float total = 0f;
            int last = -1;
            for (int i = 0; i < count; ++i)
            {
                float w = weight(i, state);
                if (IsValid(w))
                {
                    total += w;
                    last = i;
                }
            }

            if (last < 0 || IsValid(total) == false)
                return -1;

            float roll = UnityEngine.Random.value * total;
            for (int i = 0; i < count; ++i)
            {
                float w = weight(i, state);
                if (IsValid(w) == false)
                    continue;

                roll -= w;
                if (roll < 0f)
                    return i;
            }

            // 부동소수 오차로 끝까지 온 경우
            return last;
        }

        private static bool IsValid(float w) => w > 0f && float.IsInfinity(w) == false;
    }
}
