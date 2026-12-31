using System;
using System.Threading;
using Cysharp.Threading.Tasks;

// 게임 진행 단계 하나의 동작. 필요한 메서드만 재정의하며, 아무것도 재정의하지 않아도 상태는 유지된다.
// 상태는 전환을 요청만 하고, 실제 전환과 호출 순서는 GameFlowManager가 관리한다.
public abstract class GameFlowState
{
    private Func<GameFlowState, GameFlow, bool> _requestTransition;

    public abstract GameFlow Flow { get; }

    // 이벤트를 구독하고 한 번만 할 동기 작업을 한다. 전환 중에 놓친 이벤트가 있을 수 있으므로 구독한 뒤 현재 값도 확인한다.
    public virtual void Enter()
    {
    }

    // Enter 뒤에 한 번 실행하는 비동기 작업. 끝나도 상태는 바뀌지 않는다.
    // 취소를 무시하면 작업이 끝날 때까지 다음 상태로 넘어가지 못하므로 토큰을 반드시 따른다.
    public virtual UniTask RunAsync(CancellationToken cancellationToken)
    {
        return UniTask.CompletedTask;
    }

    // 상태가 활성인 동안 매 프레임 실행한다. RunAsync가 기다리는 중에도 실행된다.
    public virtual void Tick(float deltaTime)
    {
    }

    // Enter에서 구독한 이벤트를 해제한다.
    public virtual void Exit()
    {
    }

    // GameFlowManager가 상태를 등록할 때 한 번만 부른다.
    internal void Bind(Func<GameFlowState, GameFlow, bool> requestTransition)
    {
        if (requestTransition == null)
        {
            throw new ArgumentNullException(nameof(requestTransition));
        }

        if (_requestTransition != null)
        {
            throw new InvalidOperationException($"{GetType().Name}은(는) 이미 GameFlowManager에 등록되어 있다.");
        }

        _requestTransition = requestTransition;
    }

    // 전환을 예약한다. 현재 상태가 아니거나 이미 예약된 전환이 있으면 false를 돌려준다.
    protected bool RequestTransition(GameFlow nextFlow)
    {
        if (_requestTransition == null)
        {
            throw new InvalidOperationException($"{GetType().Name}이(가) GameFlowManager에 등록되지 않았다.");
        }

        return _requestTransition(this, nextFlow);
    }
}
