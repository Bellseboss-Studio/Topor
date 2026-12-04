using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadSceneSelectorLevel : MonoBehaviour
{
    private void OnEnable()
    {
        ServiceLocator.Instance.GetService<Game.Domain.Interfaces.ITransitionService>().OnEscenaLista += LoadScene;
    }

    private void LoadScene(int escenaBuildIndex)
    {
        if (escenaBuildIndex == SceneManager.GetActiveScene().buildIndex)
        {
            ServiceLocator.Instance.GetService<Game.Domain.Interfaces.ITransitionService>().OcultarCortinilla();
            ServiceLocator.Instance.GetService<Game.Domain.Interfaces.ITransitionService>().OnEscenaLista -= LoadScene;
        }
    }
}