using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Turtinia.SceneManagement
{
    public class SceneLoader : MonoBehaviour
    {
        [SerializeField] private Image _loadingBar;
        [SerializeField] private float _fillSpeed = 0.5f;
        [SerializeField] private Canvas _loadingCanvas;
        [SerializeField] private Camera _loadingCamera;
        [SerializeField] private SceneGroup[]  _sceneGroups;

        [Header("Fade")]
        [Tooltip("Full-screen black overlay drawn above everything else. Leave empty to disable fading.")]
        [SerializeField] private CanvasGroup _fadeGroup;
        [Tooltip("Seconds for each fade (to black before loading, from black after). Placeholder to tune.")]
        [SerializeField, Min(0f)] private float _fadeDuration = 0.5f;

        private float _targetProgress;
        private bool _isLoading;

        public readonly SceneGroupManager Manager = new SceneGroupManager();

        public static SceneLoader Instance { get; private set; }

        public bool IsLoading => _isLoading;

        private void Awake()
        {
            if (Instance && Instance != this)
            {
                Debug.LogWarning("A second SceneLoader was found and destroyed.", this);
                Destroy(gameObject);
                return;
            }
            Instance = this;

            SetFade(1f);

            Manager.OnSceneLoaded += sceneName => Debug.Log("Loaded: " + sceneName);
            Manager.OnSceneUnloaded += sceneName => Debug.Log("Unloaded: " + sceneName);
            Manager.OnSceneGroupLoaded += () => Debug.Log("Scene group loaded");
        }

        private async void Start()
        {
            await LoadSceneGroup(0);
        }

        private void Update()
        {
            if (!_isLoading) return;
            
            float currentFillAmount = _loadingBar.fillAmount;
            float progressDifference = Mathf.Abs(currentFillAmount - _targetProgress);
            
            float dynamicFillSpeed = progressDifference * _fillSpeed;
            
            _loadingBar.fillAmount = Mathf.Lerp(currentFillAmount, _targetProgress, Time.unscaledDeltaTime * dynamicFillSpeed);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool TryLoadSceneGroup(string groupName)
        {
            int index = Array.FindIndex(_sceneGroups, group => group.GroupName == groupName);
            if (index < 0)
            {
                Debug.LogError($"No scene group named '{groupName}' on the SceneLoader.", this);
                return false;
            }
            if (_isLoading) return false;

            LoadSceneGroupAndForget(index);
            return true;
        }

        private async void LoadSceneGroupAndForget(int index) => await LoadSceneGroup(index);

        public async Task LoadSceneGroup(int index)
        {
            if (index < 0 || index >= _sceneGroups.Length)
            {
                Debug.LogError("Invalid scene group index: " + index);
                return;
            }
            if (_isLoading)
            {
                Debug.LogWarning("A scene group is already loading. Ignored request for index " + index);
                return;
            }

            _isLoading = true;

            // Freeze gameplay during transitions, preventing player from falling or regenerating while loading next stage.
            float previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            try
            {
                await FadeTo(1f);

                _loadingBar.fillAmount = 0.0f;
                _targetProgress = 0.0f;

                LoadingProgress progress = new LoadingProgress();
                progress.OnProgressed += target => _targetProgress = Mathf.Max(target, _targetProgress);

                SetLoadingScreen(true);
                SetFade(0f);
                await Manager.LoadScenes(_sceneGroups[index], progress);
                SetFade(1f);
                SetLoadingScreen(false);
            }
            finally
            {
                Time.timeScale = previousTimeScale;
            }

            try
            {
                await FadeTo(0f);
            }
            finally
            {
                SetFade(0f);
                _isLoading = false;
            }
        }

        private void SetLoadingScreen(bool isEnabled)
        {
            _loadingCanvas.gameObject.SetActive(isEnabled);
            _loadingCamera.gameObject.SetActive(isEnabled);
        }

        private void SetFade(float alpha)
        {
            if (!_fadeGroup) return;
            _fadeGroup.alpha = alpha;
            _fadeGroup.blocksRaycasts = alpha > 0f;
        }

        private async Task FadeTo(float targetAlpha)
        {
            if (!_fadeGroup) return;

            if (_fadeDuration <= 0f)
            {
                SetFade(targetAlpha);
                return;
            }

            float speed = 1f / _fadeDuration;
            while (!Mathf.Approximately(_fadeGroup.alpha, targetAlpha))
            {
                SetFade(Mathf.MoveTowards(_fadeGroup.alpha, targetAlpha, speed * Time.unscaledDeltaTime));
                await Awaitable.NextFrameAsync();
            }
            SetFade(targetAlpha);
        }
        
        
    }
}