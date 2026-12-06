using Game.SelectorLevel.Domain.UseCases;
using Game.Audio.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Game.SelectorLevel.Infra.Unity
{
    [RequireComponent(typeof(ScrollRect))]
    public class ScrollSoundController : MonoBehaviour
    {
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField, Range(0f, 1f)] private float minVelocityThreshold = 0.1f;
        [SerializeField] private float maxVelocity = 5000f;
        [SerializeField] private string scrollSoundId = "ui_scroll";

        private IScrollSoundUseCase _logic;
        private IAudioService _audio;
        private bool _isScrolling;

        public void Configure(IAudioService audio)
        {
            _audio = audio;
            _logic = new ScrollSoundLogic(minVelocityThreshold, maxVelocity);
        }

        private void Update()
        {
            if (!_isScrolling || _logic == null) return;
            if (_audio == null) return;

            var currentVelocity = Mathf.Abs(scrollRect.velocity.x);
            if (_logic.ShouldPlay(currentVelocity))
            {
                _audio.PlayUi(scrollSoundId);
            }
        }

        public void OnScrollStart()
        {
            _isScrolling = true;
        }

        public void OnScrollEnd()
        {
            _isScrolling = false;
            _logic?.Reset();
        }
    }
}
