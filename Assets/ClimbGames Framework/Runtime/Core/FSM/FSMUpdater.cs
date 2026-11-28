using System;
using System.Collections.Generic;

namespace ClimbGames
{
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
            for (int i = count - 1; i >= 0; --i)
            {
                var machine = buffer[i];
                buffer[i] = null;

                // 이번 프레임에 Remove 된 머신은 건너뜀
                if (machine != null && lookup.Contains(machine))
                    machine.CurrentState?.Update();
            }
        }

        void FixedUpdate()
        {
            int count = Snapshot();
            for (int i = count - 1; i >= 0; --i)
            {
                var machine = buffer[i];
                buffer[i] = null;

                if (machine != null && lookup.Contains(machine))
                    machine.CurrentState?.FixedUpdate();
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
                machines.Add(fsm);
        }

        public void Remove(FSM fsm)
        {
            if (lookup.Remove(fsm))
                machines.Remove(fsm);
        }
    }
}
