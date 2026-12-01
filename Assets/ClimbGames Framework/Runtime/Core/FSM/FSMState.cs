using System;
using System.Collections.Generic;

namespace ClimbGames
{
    public abstract partial class FSM
    {
        public abstract class StateBase
        {
            protected FSM _fsm;
            internal IStateParam _param;
            protected List<IDisposable> disposables;

            public virtual string Name => GetType().Name;
            protected IStateParam param => _param;

            /// <summary>
            /// 머신을 받지 않는 생성자. AddState 로 등록할 때 머신이 연결된다 (그 전까지 fsm 은 null 이므로 생성자에서 쓰지 않는다).
            /// </summary>
            protected StateBase()
            {
            }

            public StateBase(FSM fsm)
            {
                _fsm = fsm;
            }

            // AddState 에서 호출. 다른 머신에 이미 연결된 상태면 false
            internal bool Attach(FSM fsm)
            {
                if (_fsm != null && _fsm != fsm)
                    return false;

                _fsm = fsm;
                return true;
            }

            internal void Enter(IStateParam param)
            {
                _param = param;

                Dispose();
                OnEnter();
            }

            internal void Exit()
            {
                OnExit();
                Dispose();
            }

            protected virtual void OnEnter() { }
            protected virtual void OnExit() { }

            internal void Update() => OnUpdate();
            internal void FixedUpdate() => OnFixedUpdate();
            protected virtual void OnUpdate() { }
            protected virtual void OnFixedUpdate() { }

            internal void RegisterTo(IDisposable disposable)
            {
                if (disposables == null)
                    disposables = new List<IDisposable>();

                disposables.Add(disposable);
            }

            void Dispose()
            {
                if (disposables == null)
                    return;

                for (int i = disposables.Count - 1; i >= 0; i--)
                    disposables[i]?.Dispose();

                disposables.Clear();
            }
        }
    }

    public partial class FSM<T>
    {
        public abstract new class StateBase : FSM.StateBase
        {
            protected FSM<T> fsm => _fsm as FSM<T>;

            /// <summary>머신은 AddState 로 등록할 때 연결된다.</summary>
            protected StateBase() : base()
            {
            }

            public StateBase(FSM<T> fsm) : base(fsm)
            {
                _fsm = fsm;
            }
        }

        public abstract class StateBase<TParam> : StateBase where TParam : IStateParam
        {
            /// <summary>머신은 AddState 로 등록할 때 연결된다.</summary>
            protected StateBase() : base()
            {
            }

            protected StateBase(FSM<T> fsm) : base(fsm)
            {

            }

            protected sealed override void OnEnter()
            {
                if (_param is TParam param)
                {
                    OnEnter(param);
                    return;
                }

                Debug.LogError($"[{Name}] Type Dismatched: Expected {typeof(TParam).Name}, but param is {_param?.GetType().Name ?? "null"}");
                OnEnter(default);
            }

            protected virtual void OnEnter(TParam param)
            {

            }
        }
    }
}