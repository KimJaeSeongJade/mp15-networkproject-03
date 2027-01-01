using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 게임 진행 단계의 FSM. GameBootstrap만 Start, Tick, Dispose를 부르며 메인 스레드에서만 쓴다.
// 상태는 RequestTransition으로 전환을 예약하고, 전환은 다음 Tick에 시작한다.
public class GameFlowManager : IDisposable
{
    private readonly Dictionary<GameFlow, GameFlowState> _states = new();

    private GameFlowState _currentState;
    private GameFlowState _nextState;
    private CancellationTokenSource _stateCts;
    private UniTask _runTask;
    private bool _isTransitioning;

    public GameFlowManager(params GameFlowState[] states)
    {
        foreach (GameFlowState state in states)
        {
            _states.Add(state.Flow, state);
            state.Bind(RequestTransition);
        }
    }

    // 시작 전과 종료 후에는 null이다.
    public GameFlow? Current => _currentState?.Flow;

    public event Action<GameFlow> FlowChanged;

    public void Start(GameFlow firstFlow)
    {
        EnterState(_states[firstFlow]);
    }

    public void Tick(float deltaTime)
    {
        if (_currentState == null || _isTransitioning)
        {
            return;
        }

        if (_nextState != null)
        {
            TransitionAsync().Forget();
            return;
        }

        _currentState.Tick(deltaTime);
    }

    public void Dispose()
    {
        if (_currentState == null)
        {
            return;
        }

        GameFlowState state = _currentState;
        _currentState = null;
        _nextState = null;
        FlowChanged = null;

        _stateCts.Cancel();
        state.Exit();

        // 전환 중이면 TransitionAsync가 해제한다. RunAsync가 아직 토큰을 쓰고 있으면 취소만 하고 둔다.
        if (!_isTransitioning && _runTask.Status.IsCompleted())
        {
            _stateCts.Dispose();
        }

        _stateCts = null;
        _runTask = default;
    }

    private bool RequestTransition(GameFlowState requester, GameFlow nextFlow)
    {
        if (requester != _currentState || _nextState != null || nextFlow == requester.Flow)
        {
            return false;
        }

        _nextState = _states[nextFlow];
        return true;
    }

    private async UniTaskVoid TransitionAsync()
    {
        _isTransitioning = true;
        CancellationTokenSource stateCts = _stateCts;
        stateCts.Cancel();
        await _runTask;

        // 작업이 다른 스레드나 이벤트 처리 도중에 끝날 수 있다. 메인 스레드에서 그 호출 스택을 벗어난 뒤 전환한다.
        await UniTask.Yield();

        // 기다리는 동안 종료됐으면 다음 상태로 들어가지 않는다.
        if (_currentState == null)
        {
            stateCts.Dispose();
            return;
        }

        _currentState.Exit();
        stateCts.Dispose();
        EnterState(_nextState);
    }

    private void EnterState(GameFlowState state)
    {
        // Enter가 실패하면 true로 남아 Tick과 전환이 멈춘다.
        _isTransitioning = true;
        _currentState = state;
        _nextState = null;
        _stateCts = new CancellationTokenSource();
        state.Enter();

        // Enter가 이미 다음 전환을 요청했으면 작업을 시작하지 않는다.
        _runTask = _nextState == null ? RunStateAsync(state, _stateCts.Token) : UniTask.CompletedTask;
        _isTransitioning = false;

        // 구독자의 오류가 흐름을 막지 않도록 마지막에 알린다.
        FlowChanged?.Invoke(state.Flow);
    }

    // 예외를 여기서 기록하지 않으면 다음 전환 때까지 드러나지 않고 전환도 막힌다.
    private async UniTask RunStateAsync(GameFlowState state, CancellationToken cancellationToken)
    {
        try
        {
            await state.RunAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }
}
