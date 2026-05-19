using System;

public static class EventManager
{
    public static event Action OnIPChanged;
    public static void TriggerIPChanged() => OnIPChanged?.Invoke();
}