using System;

namespace ClimbGames
{
    public static class FSMExtensions
    {
        public static IDisposable AddTo(this IDisposable disposable, FSM.StateBase stateBase)
        {
            if (stateBase == null)
            {
                disposable.Dispose();
                return disposable;
            }

            stateBase.RegisterTo(disposable);
            return disposable;
        }

        /// <summary>
        /// 머신 수준 구독: 머신이 살아 있는 동안 유지되고(상태 전환·Pause·Stop·Initialize 에서도 유지) Dispose 될 때 해제된다.
        /// 생성자처럼 한 번만 실행되는 곳에서 등록한다 (Initialize 마다 등록하면 중복).
        /// 멈춘 머신에도 이벤트가 올 수 있으므로, 상태를 바꾸는 콜백은 IsRunning 을 확인한다.
        /// </summary>
        public static IDisposable AddTo(this IDisposable disposable, FSM fsm)
        {
            if (fsm == null || fsm.IsDisposed)
            {
                disposable.Dispose();
                return disposable;
            }

            fsm.RegisterTo(disposable);
            return disposable;
        }
    }
}