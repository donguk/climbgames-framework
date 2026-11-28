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

        public string Name { get; protected set; }
        public StateBase CurrentState { get; protected set; }
        public StateBase BeforeState { get; protected set; }

        public virtual void Resume()
        {
            if (FSMUpdater.IsValid)
                FSMUpdater.Instance.Add(this);
        }

        public virtual void Pause()
        {
            if (FSMUpdater.IsValid)
                FSMUpdater.Instance.Remove(this);
        }

        /// <summary>
        /// 현재 상태를 Exit 하고 정지한다. 등록된 상태 목록은 유지되므로 Start 로 다시 시작할 수 있다.
        /// </summary>
        public virtual void Stop()
        {
            if (isDisposed)
                return;

            Pause();

            CurrentState?.Exit();
            CurrentState = null;
            BeforeState = null;
        }

        protected virtual void Clear()
        {
            Stop();
        }

        public virtual void Dispose()
        {
            if (isDisposed)
                return;

            Clear();
            isDisposed = true;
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

            Clear();

            foreach (var (type, state) in states)
                AddState(type, state);
        }

        public FSM<T> AddState(T type, StateBase state)
        {
            if (isDisposed)
                return this;

            if (states.ContainsKey(type) == false)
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

        protected override void Clear()
        {
            base.Clear();
            states?.Clear();
        }

        public override void Dispose()
        {
            if (isDisposed)
                return;

            base.Dispose();
            ClearDeferred();
            states = null;
        }
    }
}
