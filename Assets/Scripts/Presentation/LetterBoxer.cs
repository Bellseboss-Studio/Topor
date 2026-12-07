using UnityEngine;
using UnityEngine.SceneManagement;

namespace Topor.Presentation
{
    /// <summary>
    /// Enforces a fixed design aspect ratio (9:16 by default) on the main camera, drawing matte
    /// bars outside it, and confines root uGUI canvases to the same viewport so the HUD frames
    /// with the game instead of stretching across the whole screen.
    ///
    /// Created automatically on scene load (see <see cref="EnsureInstalled"/>), so no scene needs
    /// the component wired by hand. Delete the static entry point to opt out.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class LetterBoxer : MonoBehaviour
    {
        private const float DesignAspectX = 9f;
        private const float DesignAspectY = 16f;

        private static LetterBoxer _instance;

        [SerializeField] private Color _matteColor = Color.black;
        [SerializeField] private float _aspectX = DesignAspectX;
        [SerializeField] private float _aspectY = DesignAspectY;
        [SerializeField] private bool _fitCanvases = true;

        private Camera _camera;
        private Camera _matteCamera;
        private int _lastWidth;
        private int _lastHeight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureInstalled()
        {
            if (_instance != null) return;
            var go = new GameObject("[LetterBoxer]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<LetterBoxer>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
            CreateMatteCamera();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_matteCamera != null) Destroy(_matteCamera.gameObject);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _camera = Camera.main;
            ApplyViewport();
        }

        private void Update()
        {
            if (Screen.width == _lastWidth && Screen.height == _lastHeight) return;

            // Camera.main can be null right after a scene swap; pick it up on the next frame.
            if (_camera == null) _camera = Camera.main;
            ApplyViewport();
        }

        private void CreateMatteCamera()
        {
            if (_matteCamera != null) return;

            var go = new GameObject("[LetterBoxer Matte]");
            go.transform.SetParent(transform, false);

            _matteCamera = go.AddComponent<Camera>();
            _matteCamera.clearFlags = CameraClearFlags.SolidColor;
            _matteCamera.backgroundColor = _matteColor;
            _matteCamera.cullingMask = 0;
            _matteCamera.depth = -100f;
            _matteCamera.farClipPlane = 1f;
            _matteCamera.nearClipPlane = 0.01f;
            _matteCamera.useOcclusionCulling = false;
            _matteCamera.allowHDR = false;
            _matteCamera.allowMSAA = false;
            _matteCamera.orthographic = true;
        }

        private void ApplyViewport()
        {
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;

            if (_camera == null) return;

            float targetRatio = _aspectX / _aspectY;
            float windowRatio = (float)Screen.width / Mathf.Max(1, Screen.height);
            float scaleHeight = windowRatio / targetRatio;

            if (scaleHeight < 1f)
            {
                // Window is wider than the design: bars on top and bottom.
                _camera.rect = new Rect(0f, (1f - scaleHeight) * 0.5f, 1f, scaleHeight);
            }
            else
            {
                // Window is taller than the design: bars on the sides.
                float scaleWidth = 1f / scaleHeight;
                _camera.rect = new Rect((1f - scaleWidth) * 0.5f, 0f, scaleWidth, 1f);
            }

            if (_fitCanvases) FitRootCanvases();
        }

        private void FitRootCanvases()
        {
            var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var canvas in canvases)
            {
                if (canvas == null || !canvas.isRootCanvas) continue;
                if (canvas.renderMode == RenderMode.WorldSpace) continue;

                // Screen Space - Camera puts the canvas inside the letterboxed viewport.
                // Keep it just in front of the near plane: a plane further than the scene
                // sprites lets world geometry occlude the HUD.
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = _camera;
                canvas.planeDistance = _camera.nearClipPlane + 0.1f;
            }
        }
    }
}
