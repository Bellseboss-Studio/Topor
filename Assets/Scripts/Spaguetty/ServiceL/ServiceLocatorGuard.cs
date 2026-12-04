using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Null-safe access to <see cref="ServiceLocator"/>.
///
/// The locator throws when a service was never registered, which turns an optional dependency
/// (pause, saved progress) into a hard crash on any entry path that skips the scene registering
/// it — for example the WebGL build entering a level directly, or an installer that no longer
/// sits in any scene. Callers degrade instead of throwing, and the miss is logged once per type
/// so the log stays readable.
/// </summary>
public static class ServiceLocatorGuard
{
    private static readonly HashSet<Type> Warned = new HashSet<Type>();

    public static bool TryGet<T>(out T service) where T : class
    {
        try
        {
            service = ServiceLocator.Instance.GetService<T>();
            return service != null;
        }
        catch (Exception)
        {
            service = null;
            if (Warned.Add(typeof(T)))
            {
                Debug.LogWarning("[ServiceLocator] " + typeof(T).Name + " is not registered; the caller " +
                                 "degrades instead of throwing. Usual cause: the scene that registers it " +
                                 "was never loaded on this entry path.");
            }
            return false;
        }
    }
}
