using System;
using System.Collections.Generic;

namespace ClimbGames
{
    public abstract partial class FSM : IDisposable
    {
        public interface IStateParam
        {
        }

        protected bool isDisposed = false;

        private bool isRunning = false;
        private int updateOrder = 0;
        private FSM parent;
        private List<FSM> children;
        private FSM[] childBuffer;                      // Tick 중 자식 목록이 바뀌어도 안전하도록 스냅샷
        private List<IDisposable> disposables;          // 머신 수준 구독 (머신이 살아 있는 동안 유지, Dispose 에서 해제)

        public string Name { get; protected set; }
        public StateBase CurrentState { get; protected set; }
        public StateBase BeforeState { get; protected set; }
        public bool IsDisposed => isDisposed;

        /// <summary>Start/Resume 이후 Pause/Stop 전까지 true. 자식 FSM 은 이 값과 부모의 Tick 으로 업데이트된다.</summary>
        public bool IsRunning => isRunning;

        /// <summary>자식이면 부모 FSM. 자식은 FSMUpdater 에 등록되지 않고 부모가 업데이트한 뒤에 업데이트된다.</summary>
        public FSM Parent => parent;

        /// <summary>
        /// 같은 목록(FSMUpdater 의 루트 FSM, 또는 한 부모의 자식들) 안에서 업데이트 순서. 작을수록 먼저, 같은 값은 등록 순.
        /// </summary>
        public int UpdateOrder
        {
            get => updateOrder;
            set
            {
                if (updateOrder == value)
                    return;

                updateOrder = value;

                // 이미 목록에 있으면 새 순서로 다시 넣음
                if (parent != null)
                    parent.ReorderChild(this);
                else if (isRunning && FSMUpdater.IsValid)
                    FSMUpdater.Instance.Reorder(this);
            }
        }

        /// <summary>업데이트를 다시 시작한다. 이미 실행 중이면 아무것도 하지 않는다.</summary>
        public virtual void Resume()
        {
            if (isDisposed || isRunning)
                return;

            isRunning = true;

            // 자식은 부모가 업데이트함
            if (parent == null && FSMUpdater.IsValid)
                FSMUpdater.Instance.Add(this);
        }

        /// <summary>업데이트만 멈춘다 (현재 상태 유지). 이미 멈춰 있으면 아무것도 하지 않는다.</summary>
        public virtual void Pause()
        {
            if (isRunning == false)
                return;

            isRunning = false;

            if (parent == null && FSMUpdater.IsValid)
                FSMUpdater.Instance.Remove(this);
        }

        /// <summary>
        /// 현재 상태를 Exit 하고 정지한다. 등록된 상태 목록은 유지되므로 Start 로 다시 시작할 수 있다.
        /// 자식 FSM 도 먼저 정지한다. 머신 수준 구독(AddTo(fsm))은 유지된다.
        /// </summary>
        public virtual void Stop()
        {
            if (isDisposed)
                return;

            if (children != null)
            {
                for (int i = children.Count - 1; i >= 0; --i)
                    children[i].Stop();
            }

            Pause();

            CurrentState?.Exit();
            CurrentState = null;
            BeforeState = null;
        }

        /// <summary>
        /// 사용을 끝낸다: Stop 에 더해 자식 FSM 을 Dispose 하고, 머신 수준 구독을 해제하고, 부모에서 분리한다 (FSM&lt;T&gt; 는 상태 목록도 해제).
        /// 이후 Start·ChangeState 등 모든 호출은 무시된다. 다시 쓸 머신은 Stop 을 사용한다.
        /// </summary>
        public virtual void Dispose()
        {
            if (isDisposed)
                return;

            if (children != null)
            {
                // 자식 Dispose 가 DetachChild 로 목록을 줄이므로 뒤에서부터
                for (int i = children.Count - 1; i >= 0; --i)
                    children[i].Dispose();

                children.Clear();
            }

            Stop();
            DisposeDisposables();
            parent?.DetachChild(this);
            isDisposed = true;
        }

        // ===== 자식 FSM =====

        /// <summary>
        /// child 를 자식으로 연결한다. 자식은 FSMUpdater 에서 빠지고, 이 FSM 이 업데이트한 뒤(실행 중일 때만) 업데이트된다.
        /// 이 FSM 의 Stop·Dispose 는 자식에도 전해지고, Pause·Resume 은 전하지 않는다 (부모가 멈추면 자식도 업데이트되지 않음).
        /// </summary>
        public void AttachChild(FSM child)
        {
            if (child == null || child == this || isDisposed || child.isDisposed)
                return;

            if (child.parent == this)
                return;

            if (child.parent != null)
            {
                Debug.LogError($"[{Name}] AttachChild ignored: {child.Name} already has parent {child.parent.Name}.");
                return;
            }

            // 순환 방지: child 가 이 FSM 의 조상이면 안 됨
            for (FSM p = parent; p != null; p = p.parent)
            {
                if (p == child)
                {
                    Debug.LogError($"[{Name}] AttachChild ignored: {child.Name} is an ancestor.");
                    return;
                }
            }

            if (FSMUpdater.IsValid)
                FSMUpdater.Instance.Remove(child);

            child.parent = this;
            children ??= new List<FSM>();
            InsertByOrder(children, child);
        }

        /// <summary>자식 연결을 끊는다. 자식이 실행 중이면 다시 FSMUpdater 에 등록된다.</summary>
        public void DetachChild(FSM child)
        {
            if (child == null || child.parent != this)
                return;

            children.Remove(child);
            child.parent = null;

            if (child.isRunning && child.isDisposed == false && FSMUpdater.IsValid)
                FSMUpdater.Instance.Add(child);
        }

        private void ReorderChild(FSM child)
        {
            if (children == null || children.Remove(child) == false)
                return;

            InsertByOrder(children, child);
        }

        // ===== 업데이트 (FSMUpdater → 루트 → 자식 순) =====

        internal void Tick()
        {
            CurrentState?.Update();
            TickChildren(false);
        }

        internal void FixedTick()
        {
            CurrentState?.FixedUpdate();
            TickChildren(true);
        }

        private void TickChildren(bool isFixed)
        {
            // 업데이트 중 이 FSM 이 멈췄으면 자식도 건너뜀
            if (isRunning == false || children == null || children.Count == 0)
                return;

            int count = children.Count;
            if (childBuffer == null || childBuffer.Length < count)
                childBuffer = new FSM[Math.Max(4, count * 2)];

            children.CopyTo(childBuffer);

            for (int i = 0; i < count; ++i)
            {
                var child = childBuffer[i];
                childBuffer[i] = null;

                // 이번 스텝에 정지·분리된 자식은 건너뜀 (부모가 새로 시작한 자식은 바로 업데이트)
                if (child == null || child.parent != this || child.isRunning == false || child.isDisposed)
                    continue;

                if (isFixed)
                    child.FixedTick();
                else
                    child.Tick();
            }
        }

        // UpdateOrder 오름차순, 같은 값은 뒤에 (등록 순 유지)
        internal static void InsertByOrder(List<FSM> list, FSM fsm)
        {
            int index = list.Count;
            for (int i = 0; i < list.Count; ++i)
            {
                if (list[i].updateOrder > fsm.updateOrder)
                {
                    index = i;
                    break;
                }
            }

            list.Insert(index, fsm);
        }

        // ===== 머신 수준 구독 =====

        internal void RegisterTo(IDisposable disposable)
        {
            disposables ??= new List<IDisposable>();
            disposables.Add(disposable);
        }

        private void DisposeDisposables()
        {
            if (disposables == null)
                return;

            for (int i = disposables.Count - 1; i >= 0; i--)
                disposables[i]?.Dispose();

            disposables.Clear();
        }
    }

    public partial class FSM<T> : FSM
    {
        private const int MaxDeferredChain = 8;

        private Dictionary<T, StateBase> states = new Dictionary<T, StateBase>(EqualityComparer<T>.Default);
        private bool isChanging = false;
        private bool showDebug = false;

        // 전환 도중(Exit/Enter/onChange) 들어온 요청. 마지막 요청만 유지한다.
        private bool hasDeferred = false;
        private T deferredType;
        private IStateParam deferredParam;
        private bool deferredRestartIfSame;

        /// <summary>상태 타입이 바뀔 때만 호출된다. 같은 상태 재진입(Restart)에서는 호출되지 않는다.</summary>
        public event Action<T> onChange;

        public new StateBase CurrentState => base.CurrentState as StateBase;
        public new StateBase BeforeState => base.BeforeState as StateBase;
        public T CurrentType { get; private set; }
        public T BeforeType { get; private set; }

        public FSM(string name = default, bool showDebug = false)
        {
            Name = string.IsNullOrEmpty(name) ? $"FSM<{typeof(T).Name}>" : name;
            this.showDebug = showDebug;
        }

        public void Initialize(params (T, StateBase)[] states)
        {
            if (isDisposed)
                return;

            // 지금 상태를 Exit 하고 등록된 상태를 모두 바꿈
            Stop();
            this.states.Clear();

            foreach (var (type, state) in states)
                AddState(type, state);
        }

        public FSM<T> AddState(T type, StateBase state)
        {
            if (isDisposed)
                return this;

            if (state == null || states.ContainsKey(type))
                return this;

            // 매개변수 없는 생성자로 만든 상태는 여기서 이 머신에 연결됨
            if (state.Attach(this) == false)
            {
                Debug.LogError($"[{Name}] AddState ignored: {state.Name} is already registered to another FSM.");
                return this;
            }

            states[type] = state;
            return this;
        }

        public void Start(T type, IStateParam param = default)
        {
            if (isDisposed)
                return;

            ChangeState(type, param);
            Resume();
        }

        /// <summary>
        /// 현재 상태를 Exit → Enter(param) 으로 다시 진입한다. onChange 는 호출되지 않는다.
        /// Pause 된 머신은 다시 실행된다 (Start 와 같음).
        /// </summary>
        public void Restart(IStateParam param = default)
        {
            if (isDisposed)
                return;

            if (base.CurrentState == null)
            {
                Debug.LogWarning($"[{Name}] Restart ignored: No current state.");
                return;
            }

            ChangeState(CurrentType, param, true);
            Resume();
        }

        /// <summary>
        /// 상태를 전환한다.
        /// 요청한 상태가 현재 상태와 같으면 restartIfSame 가 true 일 때만 재진입(Restart)하고, 기본(false)은 무시한다.
        /// 전환 도중(OnExit/OnEnter/onChange 안)에 호출되면 지금 전환이 끝난 뒤에 실행된다.
        /// </summary>
        public void ChangeState(T type, IStateParam param = default, bool restartIfSame = false)
        {
            if (isDisposed)
                return;

            if (isChanging)
            {
                hasDeferred = true;
                deferredType = type;
                deferredParam = param;
                deferredRestartIfSame = restartIfSame;

                if (showDebug)
                    Debug.Log($"[{Name}] Deferred: {type}");
                return;
            }

            Transition(type, param, restartIfSame);

            int chain = 0;
            while (hasDeferred && isDisposed == false)
            {
                if (++chain > MaxDeferredChain)
                {
                    Debug.LogError($"[{Name}] Deferred change chain exceeded {MaxDeferredChain}. Last request {deferredType} dropped.");
                    ClearDeferred();
                    break;
                }

                T nextType = deferredType;
                IStateParam nextParam = deferredParam;
                bool nextRestartIfSame = deferredRestartIfSame;
                ClearDeferred();

                Transition(nextType, nextParam, nextRestartIfSame);
            }
        }

        private void Transition(T type, IStateParam param, bool restartIfSame)
        {
            if (states.TryGetValue(type, out var state) == false)
            {
                Debug.LogWarning($"[{Name}] State{type.ToString()} is not exist.");
                return;
            }

            if (base.CurrentState == state)
            {
                if (restartIfSame == false)
                    return;

                isChanging = true;
                try
                {
                    if (showDebug)
                        Debug.Log($"[{Name}] Reenter: {state.Name}");

                    state.Exit();
                    state.Enter(param);
                }
                finally
                {
                    isChanging = false;
                }
                return;
            }

            isChanging = true;
            try
            {
                StateBase stateBase = CurrentState;
                T stateType = CurrentType;

                base.CurrentState = state;
                CurrentType = type;

                if (showDebug)
                    Debug.Log($"[{Name}] ChangeState: {stateBase?.Name ?? "None"} > {CurrentState.Name}");

                stateBase?.Exit();
                base.BeforeState = stateBase;
                BeforeType = stateType;
                state.Enter(param);

                // OnEnter 안에서 Stop/Dispose 된 경우 이벤트를 보내지 않는다.
                if (isDisposed == false && base.CurrentState == state)
                    onChange?.Invoke(type);
            }
            finally
            {
                isChanging = false;
            }
        }

        private void ClearDeferred()
        {
            hasDeferred = false;
            deferredType = default;
            deferredParam = default;
            deferredRestartIfSame = default;
        }

        public override void Stop()
        {
            if (isDisposed)
                return;

            // OnExit 안에서 들어온 전환 요청은 정지와 함께 버린다.
            bool wasChanging = isChanging;
            isChanging = true;
            try
            {
                base.Stop();
            }
            finally
            {
                isChanging = wasChanging;
            }

            ClearDeferred();
            CurrentType = default;
            BeforeType = default;
        }

        public override void Dispose()
        {
            if (isDisposed)
                return;

            base.Dispose();
            ClearDeferred();
            states?.Clear();
            states = null;
        }
    }
}
