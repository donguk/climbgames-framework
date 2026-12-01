using System;
using System.Collections.Generic;

namespace ClimbGames
{
    // 실행 중인 루트 FSM 을 업데이트한다 (자식 FSM 은 부모가 업데이트).
    // 순서: UpdateOrder 오름차순, 같은 값은 등록 순 (Resume 하면 같은 값 중 맨 뒤로)
    [SingletonConfig(true)]
    public class FSMUpdater : MonoSingleton<FSMUpdater>
    {
        private List<FSM> machines = new List<FSM>();
        private HashSet<FSM> lookup = new HashSet<FSM>();

        // 순회 중 Add/Remove 로 목록이 바뀌어도 안전하도록 프레임마다 스냅샷을 떠서 순회한다.
        private FSM[] buffer = new FSM[16];

        void Update()
        {
            int count = Snapshot();
            for (int i = 0; i < count; ++i)
            {
                var machine = buffer[i];
                buffer[i] = null;

                // 이번 프레임에 Remove 된 머신은 건너뜀
                if (machine != null && lookup.Contains(machine))
                    machine.Tick();
            }
        }

        void FixedUpdate()
        {
            int count = Snapshot();
            for (int i = 0; i < count; ++i)
            {
                var machine = buffer[i];
                buffer[i] = null;

                if (machine != null && lookup.Contains(machine))
                    machine.FixedTick();
            }
        }

        private int Snapshot()
        {
            int count = machines.Count;
            if (buffer.Length < count)
            {
                int size = buffer.Length;
                while (size < count)
                    size *= 2;

                Array.Resize(ref buffer, size);
            }

            machines.CopyTo(buffer);
            return count;
        }

        public void Add(FSM fsm)
        {
            if (lookup.Add(fsm))
                FSM.InsertByOrder(machines, fsm);
        }

        public void Remove(FSM fsm)
        {
            if (lookup.Remove(fsm))
                machines.Remove(fsm);
        }

        // UpdateOrder 가 바뀐 머신을 새 위치로
        internal void Reorder(FSM fsm)
        {
            if (lookup.Contains(fsm) == false)
                return;

            machines.Remove(fsm);
            FSM.InsertByOrder(machines, fsm);
        }
    }
}
