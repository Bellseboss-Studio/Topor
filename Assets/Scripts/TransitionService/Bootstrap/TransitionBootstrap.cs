using Game.TransitionService.Infra.Unity;
using UnityEngine;

namespace Game.TransitionService.Bootstrap
{
    public class TransitionBootstrap : MonoBehaviour
    {
        [SerializeField] private SceneTransitionService transitionService;

        private void Awake()
        {
            // Evita duplicados persistentes
            if (FindObjectsByType<TransitionBootstrap>(FindObjectsSortMode.None).Length > 1)
            {
                Destroy(gameObject);
                return;
            }

            DontDestroyOnLoad(gameObject);

            if (transitionService == null)
            {
                Debug.LogError($"[TransitionBootstrap] No se asignó un SceneTransitionService en {name}");
                return;
            }

            ServiceLocator.Instance.RegisterService<Game.Domain.Interfaces.ITransitionService>(transitionService);
        }
    }
}
