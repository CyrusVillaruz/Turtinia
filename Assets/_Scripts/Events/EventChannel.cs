using System.Collections.Generic;
using UnityEngine;

public abstract class EventChannel<T> : ScriptableObject
{
    private readonly HashSet<EventListener<T>> _observers = new();

    // Last value sent, so listeners in a scene that loads later still get the current state.
    private T _lastValue;
    private bool _hasLastValue;

    /// <summary>
    /// True for channels that carry state (e.g. health), where a late listener needs the current value.
    /// False for one-shot events, which must not fire again for late listeners.
    /// </summary>
    protected virtual bool ReplayLastValueOnRegister => false;

    // ScriptableObjects can outlive a play session in the editor, so clear the cached value.
    protected virtual void OnEnable()
    {
        _hasLastValue = false;
        _lastValue = default;
    }

    public void Invoke(T value)
    {
        _lastValue = value;
        _hasLastValue = true;

        foreach (EventListener<T> observer in _observers)
        {
            observer.Raise(value);
        }
    }

    public void Register(EventListener<T> observer)
    {
        if (!_observers.Add(observer)) return;

        if (ReplayLastValueOnRegister && _hasLastValue)
        {
            observer.Raise(_lastValue);
        }
    }

    public void Deregister(EventListener<T> observer)
    {
        _observers.Remove(observer);
    }
}

public readonly struct Empty {}

[CreateAssetMenu(menuName = "Events/EventChannel")]
public class EventChannel :  EventChannel<Empty> {}