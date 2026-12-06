using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Game.TransitionService.Bootstrap;

namespace Game.MainMenu.Infra.Unity
{
    public class MainMenuUIController : MonoBehaviour
    {
        [Header("UI References")] [SerializeField]
        private Button startButton;

        [SerializeField] private Button optionsButton;

        [Header("Scene Info")] [SerializeField]
        private int nextSceneIndex = 1;

        [SerializeField] private MainMenuAnimatorController[] animatorController;


        private ITransitionServiceBoostrap TransitionBoostrap;

        public void Configure(ITransitionServiceBoostrap transition)
        {
            TransitionBoostrap = transition;

            startButton.onClick.AddListener(OnStartClicked);
            optionsButton.onClick.AddListener(OnOptionsClicked);

            TransitionBoostrap.OcultarCortinilla();
        }

        private void OnDestroy()
        {
            startButton.onClick.RemoveListener(OnStartClicked);
            optionsButton.onClick.RemoveListener(OnOptionsClicked);
        }

        private void OnStartClicked()
        {
            // Deshabilitar botones
            startButton.interactable = false;
            optionsButton.interactable = false;

            // Animación (si existe)

            if (animatorController != null || animatorController?.Length > 0)
            {
                foreach (var controller in animatorController)
                {
                    controller.PlayIntro();
                }
            }

            // Esperar 1 segundo y luego hacer la transición
            StartCoroutine(LoadAfterDelay(1f));
        }

        private void OnOptionsClicked()
        {
            // El servicio de opciones se fue con MainMenu.Domain: el botón queda como no-op.
        }

        private IEnumerator LoadAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            TransitionBoostrap.IniciarCarga(nextSceneIndex, 0f);
        }
    }
}