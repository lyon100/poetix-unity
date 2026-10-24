#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using PoetixSDK.UI.Themes;

namespace PoetixSDK.UI
{
    /// <summary>
    /// The theme's motion: opening and closing the dialogue box, the continue prompt's idle animation, and choices
    /// appearing one after another. Driven by <see cref="DialogueBox"/>'s Update with unscaled time; everything is
    /// instant while <see cref="DialogueBox.ReduceMotion"/> is on.
    /// </summary>
    internal sealed class DialogueBoxAnimator
    {
        private const float SlideDistance = 40f;
        private const float PopScale = 0.92f;
        private const float ChoiceFadeTime = 0.12f;

        private GameObject? _panel;
        private RectTransform? _panelRect;
        private CanvasGroup? _panelGroup;
        private GameObject? _dimmer;
        private CanvasGroup? _dimmerGroup;
        private readonly List<CanvasGroup> _fadeWithPanel = new();
        private Vector2 _panelHome;
        private bool _bound;

        private DialogueOpenAnimation _style;
        private float _duration;
        private float _elapsed;
        private bool _closing;
        private bool _running;
        private Action? _onClosed;

        private RectTransform? _prompt;
        private CanvasGroup? _promptGroup;
        private Vector2 _promptHome;
        private ContinuePromptAnimation _promptAnimation;
        private float _promptTime;

        private readonly List<CanvasGroup> _choiceGroups = new();
        private float _choiceStagger;
        private float _choiceTime;

        /// <summary>True while the box is playing its close animation.</summary>
        public bool IsClosing => _running && _closing;

        /// <param name="fadeWithPanel">Parts outside the panel that fade with it (the choice list, the large portrait).</param>
        public void Bind(GameObject? panel, GameObject? dimmer, GameObject? continuePrompt, params GameObject?[] fadeWithPanel)
        {
            if (_bound) return;
            _bound = true;
            _panel = panel;
            if (panel != null)
            {
                _panelRect = panel.transform as RectTransform;
                _panelGroup = GetOrAdd<CanvasGroup>(panel);
                if (_panelRect != null) _panelHome = _panelRect.anchoredPosition;
            }
            _dimmer = dimmer;
            if (dimmer != null) _dimmerGroup = GetOrAdd<CanvasGroup>(dimmer);
            foreach (var part in fadeWithPanel)
            {
                if (part != null && part != panel) _fadeWithPanel.Add(GetOrAdd<CanvasGroup>(part));
            }
            if (continuePrompt != null)
            {
                // Only the symbol moves when the prompt has a Marker (next to a label or key hint); otherwise the whole prompt.
                var marker = continuePrompt.transform.Find("Marker");
                var target = marker != null ? marker.gameObject : continuePrompt;
                _prompt = target.transform as RectTransform;
                _promptGroup = GetOrAdd<CanvasGroup>(target);
                if (_prompt != null) _promptHome = _prompt.anchoredPosition;
            }
        }

        /// <summary>Starts the open animation (also cancels a close in progress).</summary>
        public void Open(DialogueTheme? theme)
        {
            _onClosed = null;
            Start(theme != null ? theme.openAnimation : DialogueOpenAnimation.None, theme != null ? theme.openDuration : 0f, closing: false);
        }

        /// <summary>Starts the close animation and calls <paramref name="onClosed"/> when it ends (right away when there is none).</summary>
        public void Close(DialogueTheme? theme, Action onClosed)
        {
            _onClosed = onClosed;
            Start(theme != null ? theme.openAnimation : DialogueOpenAnimation.None, theme != null ? theme.closeDuration : 0f, closing: true);
        }

        public void SetContinueAnimation(ContinuePromptAnimation animation)
        {
            _promptAnimation = animation;
            _promptTime = 0f;
            ResetPrompt();
        }

        /// <summary>Fades the given choice buttons in one after another.</summary>
        public void RevealChoices(IReadOnlyList<GameObject> buttons, float stagger)
        {
            _choiceGroups.Clear();
            _choiceStagger = DialogueBox.ReduceMotion ? 0f : stagger;
            _choiceTime = 0f;
            foreach (var buttonObj in buttons)
            {
                if (buttonObj == null) continue;
                var group = GetOrAdd<CanvasGroup>(buttonObj);
                group.alpha = _choiceStagger > 0f ? 0f : 1f;
                _choiceGroups.Add(group);
            }
            if (_choiceStagger <= 0f) _choiceGroups.Clear();
        }

        public void Tick(float deltaTime)
        {
            if (_running)
            {
                _elapsed += deltaTime;
                float t = _duration > 0f ? Mathf.Clamp01(_elapsed / _duration) : 1f;
                ApplyOpenProgress(_closing ? 1f - t : t);
                if (t >= 1f) Finish();
            }

            TickPrompt(deltaTime);
            TickChoices(deltaTime);
        }

        private void Start(DialogueOpenAnimation style, float duration, bool closing)
        {
            _style = style;
            _closing = closing;
            bool instant = style == DialogueOpenAnimation.None || duration <= 0f || DialogueBox.ReduceMotion;
            _duration = instant ? 0f : duration;

            // Opening continues from the current state when a close was interrupted.
            float progress = _panelGroup != null ? _panelGroup.alpha : 1f;
            _elapsed = !closing && _running && _closing ? _duration * progress : 0f;
            _running = true;
            if (!closing) ApplyOpenProgress(_duration > 0f ? _elapsed / _duration : 1f);
            if (_duration <= 0f) Finish();
        }

        private void Finish()
        {
            _running = false;
            ApplyOpenProgress(_closing ? 0f : 1f);
            if (_closing)
            {
                var callback = _onClosed;
                _onClosed = null;
                callback?.Invoke();
                // Back to the resting state, so a box opened later (or shown in the editor) is not left invisible.
                ApplyOpenProgress(1f);
            }
        }

        private void ApplyOpenProgress(float progress)
        {
            float eased = 1f - (1f - progress) * (1f - progress);
            float alpha = _style == DialogueOpenAnimation.None ? 1f : eased;
            if (_panelGroup != null) _panelGroup.alpha = alpha;
            if (_dimmerGroup != null) _dimmerGroup.alpha = alpha;
            foreach (var group in _fadeWithPanel)
            {
                if (group != null) group.alpha = alpha;
            }
            if (_panelRect != null)
            {
                _panelRect.anchoredPosition = _style == DialogueOpenAnimation.SlideUp
                    ? _panelHome + new Vector2(0f, -SlideDistance * (1f - eased))
                    : _panelHome;
                float scale = _style == DialogueOpenAnimation.Pop ? Mathf.Lerp(PopScale, 1f, eased) : 1f;
                _panelRect.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void TickPrompt(float deltaTime)
        {
            if (_prompt == null || _promptAnimation == ContinuePromptAnimation.None || DialogueBox.ReduceMotion)
            {
                return;
            }
            if (!_prompt.gameObject.activeInHierarchy)
            {
                _promptTime = 0f;
                return;
            }

            _promptTime += deltaTime;
            float wave = Mathf.Sin(_promptTime * Mathf.PI * 2f * 0.9f);
            switch (_promptAnimation)
            {
                case ContinuePromptAnimation.Pulse:
                    float scale = 1f + 0.12f * (0.5f + 0.5f * wave);
                    _prompt.localScale = new Vector3(scale, scale, 1f);
                    break;
                case ContinuePromptAnimation.Bounce:
                    _prompt.anchoredPosition = _promptHome + new Vector2(0f, 5f * Mathf.Abs(wave));
                    break;
                case ContinuePromptAnimation.Blink:
                    if (_promptGroup != null) _promptGroup.alpha = Mathf.Repeat(_promptTime, 1f) < 0.6f ? 1f : 0f;
                    break;
            }
        }

        private void ResetPrompt()
        {
            if (_prompt == null) return;
            _prompt.localScale = Vector3.one;
            _prompt.anchoredPosition = _promptHome;
            if (_promptGroup != null) _promptGroup.alpha = 1f;
        }

        private void TickChoices(float deltaTime)
        {
            if (_choiceGroups.Count == 0) return;
            _choiceTime += deltaTime;
            bool done = true;
            for (int i = 0; i < _choiceGroups.Count; i++)
            {
                var group = _choiceGroups[i];
                if (group == null) continue;
                float alpha = Mathf.Clamp01((_choiceTime - i * _choiceStagger) / ChoiceFadeTime);
                group.alpha = alpha;
                if (alpha < 1f) done = false;
            }
            if (done) _choiceGroups.Clear();
        }

        private static T GetOrAdd<T>(GameObject obj) where T : Component
        {
            var component = obj.GetComponent<T>();
            return component != null ? component : obj.AddComponent<T>();
        }
    }
}
