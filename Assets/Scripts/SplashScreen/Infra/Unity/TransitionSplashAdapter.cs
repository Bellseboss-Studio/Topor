using System;
using Game.Domain.Interfaces;
using Game.SplashScreen.Domain.Ports;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.SplashScreen.Infra.Unity
{
    public sealed class TransitionSplashAdapter : ISplashTransitionPort, IDisposable
    {
        private readonly ITransitionService _transition;
        public event Action CurtainHidden;
        public TransitionSplashAdapter(ITransitionService transition)
        {
            _transition = transition;
            _transition.OnCargaFinalizada += HandleCargaFinalizada;
        }
        public void HideCurtain() => _transition.OcultarCortinilla();

        public void GoToScene(string sceneName)
        {
            int buildIndex = SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/FinalScenes/" + sceneName + ".unity");
            if (buildIndex < 0)
                buildIndex = SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/" + sceneName + ".unity");
            if (buildIndex < 0)
            {
                Debug.LogError($"[SplashScreen] Scene '{sceneName}' is not in the build settings.");
                return;
            }
            _transition.IniciarCarga(buildIndex);
        }
        public void Dispose() => _transition.OnCargaFinalizada -= HandleCargaFinalizada;

        private void HandleCargaFinalizada() => CurtainHidden?.Invoke();
    }
}
