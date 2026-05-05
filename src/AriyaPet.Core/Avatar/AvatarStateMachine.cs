using System;
using System.Threading;

namespace AriyaPet.Core.Avatar;

public sealed class AvatarStateMachine : IDisposable
{
    private static readonly TimeSpan IdleToSleepDelay = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan TransientStateDuration = TimeSpan.FromSeconds(3);

    private readonly object _lock = new();
    private readonly Timer _idleTimer;
    private readonly Timer _transientTimer;

    private AvatarState _state = AvatarState.Idle;
    private bool _runActive;
    private bool _disposed;

    public AvatarStateMachine()
    {
        _idleTimer = new Timer(OnIdleTimeout, null, Timeout.Infinite, Timeout.Infinite);
        _transientTimer = new Timer(OnTransientTimeout, null, Timeout.Infinite, Timeout.Infinite);
        ScheduleIdleTimer();
    }

    public event EventHandler<AvatarState>? StateChanged;

    public AvatarState Current
    {
        get { lock (_lock) return _state; }
    }

    public void OnUserActivity()
    {
        ScheduleIdleTimer();
        if (Current == AvatarState.Sleep)
        {
            TransitionTo(AvatarState.Idle, force: true);
        }
    }

    public void OnUserSubmit()
    {
        lock (_lock) _runActive = true;
        ScheduleIdleTimer();
        TransitionTo(AvatarState.Thinking, force: true);
    }

    public void OnReasoningAvailable()
    {
        TransitionTo(AvatarState.ThinkingDeep);
    }

    public void OnToolStarted(string? toolName)
    {
        var s = ToolAnimationMap.Resolve(toolName);
        TransitionTo(s, force: true);
    }

    public void OnToolCompleted(bool toolErrored = false, string? errorText = null)
    {
        if (toolErrored)
        {
            TransitionTo(AvatarState.Error, force: true);
            ScheduleTransient(AvatarState.Idle);
            return;
        }

        if (Current is AvatarState.WebSearch or AvatarState.Terminal or AvatarState.ReadFile or AvatarState.SpeakingPrepare)
        {
            TransitionTo(AvatarState.Thinking, force: true);
        }
    }

    public void OnMessageDelta()
    {
        TransitionTo(AvatarState.Speaking);
    }

    public void OnRunCompleted()
    {
        lock (_lock) _runActive = false;
        ScheduleIdleTimer();
        TransitionTo(AvatarState.TaskSucceedHappy, force: true);
        ScheduleTransient(AvatarState.Idle);
    }

    public void OnRunFailed(string? error)
    {
        lock (_lock) _runActive = false;
        ScheduleIdleTimer();
        TransitionTo(AvatarState.Error, force: true);
        ScheduleTransient(AvatarState.Idle);
    }

    public void OnCancelled()
    {
        lock (_lock) _runActive = false;
        ScheduleIdleTimer();
        TransitionTo(AvatarState.Annoyed, force: true);
        ScheduleTransient(AvatarState.Idle);
    }

    private void TransitionTo(AvatarState next, bool force = false)
    {
        AvatarState? toFire = null;
        lock (_lock)
        {
            if (_disposed) return;
            if (next == _state) return;
            if (!force && !StatePriority.CanInterrupt(_state, next)) return;
            _state = next;
            toFire = next;
        }
        if (toFire is { } s)
        {
            StateChanged?.Invoke(this, s);
        }
    }

    private void ScheduleIdleTimer()
    {
        try
        {
            _idleTimer.Change(IdleToSleepDelay, Timeout.InfiniteTimeSpan);
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private void ScheduleTransient(AvatarState fallback)
    {
        try
        {
            _transientTimer.Change(TransientStateDuration, Timeout.InfiniteTimeSpan);
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private void OnIdleTimeout(object? _)
    {
        lock (_lock)
        {
            if (_runActive)
            {
                ScheduleIdleTimer();
                return;
            }
        }
        TransitionTo(AvatarState.Sleep, force: true);
    }

    private void OnTransientTimeout(object? _)
    {
        lock (_lock)
        {
            if (_runActive) return;
        }
        TransitionTo(AvatarState.Idle, force: true);
        ScheduleIdleTimer();
    }

    public void Dispose()
    {
        lock (_lock) _disposed = true;
        _idleTimer.Dispose();
        _transientTimer.Dispose();
    }
}
