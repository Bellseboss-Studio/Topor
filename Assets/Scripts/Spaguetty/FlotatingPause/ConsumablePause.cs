using UnityEngine;

public class ConsumablePause : MonoBehaviour
{
    public void Show()
    {
        if (ServiceLocatorGuard.TryGet<IFloatingPause>(out var pause))
        {
            pause.Show();
        }
    }
}
