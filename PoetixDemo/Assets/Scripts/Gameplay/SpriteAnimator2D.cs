using System;
using System.Collections.Generic;

using UnityEngine;

namespace PoetixDemo.Gameplay
{
    [Serializable]
    public class SpriteAnimationClip
    {
        public string name;
        public Sprite[] frames;
        public float fps = 8f;
        public bool loop = true;
    }

    /// <summary>
    /// Lightweight, performant 2D frame-by-frame sprite animator.
    /// Drives idle, run, jump, and environmental looping animations cleanly.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteAnimator2D : MonoBehaviour
    {
        [SerializeField] private List<SpriteAnimationClip> clips = new List<SpriteAnimationClip>();
        [SerializeField] private string defaultClipName = "Idle";

        private SpriteRenderer _spriteRenderer;
        private SpriteAnimationClip _currentClip;
        private int _currentFrame;
        private float _timer;
        private bool _isPlaying = true;

        public event Action<string> OnAnimationFinished;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            if (!string.IsNullOrEmpty(defaultClipName))
            {
                Play(defaultClipName);
            }
            else if (clips.Count > 0)
            {
                Play(clips[0].name);
            }
        }

        private void Update()
        {
            if (!_isPlaying || _currentClip == null || _currentClip.frames == null || _currentClip.frames.Length == 0) return;

            _timer += Time.deltaTime;
            float frameDuration = 1f / Mathf.Max(1f, _currentClip.fps);

            if (_timer >= frameDuration)
            {
                _timer -= frameDuration;
                _currentFrame++;

                if (_currentFrame >= _currentClip.frames.Length)
                {
                    if (_currentClip.loop)
                    {
                        _currentFrame = 0;
                    }
                    else
                    {
                        _currentFrame = _currentClip.frames.Length - 1;
                        _isPlaying = false;
                        OnAnimationFinished?.Invoke(_currentClip.name);
                    }
                }

                if (_spriteRenderer != null && _currentClip.frames.Length > _currentFrame)
                {
                    _spriteRenderer.sprite = _currentClip.frames[_currentFrame];
                }
            }
        }

        public void Play(string clipName, bool forceRestart = false)
        {
            // Already showing this clip (a finished one-shot clip such as Jump holds its last frame): keep it going.
            if (!forceRestart && _currentClip != null && string.Equals(_currentClip.name, clipName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var clip = clips.Find(c => string.Equals(c.name, clipName, StringComparison.OrdinalIgnoreCase));
            if (clip == null) return;

            _currentClip = clip;
            _currentFrame = 0;
            _timer = 0f;
            _isPlaying = true;

            if (_spriteRenderer != null && _currentClip.frames != null && _currentClip.frames.Length > 0)
            {
                _spriteRenderer.sprite = _currentClip.frames[0];
            }
        }

        public void AddClip(string clipName, Sprite[] frames, float fps = 8f, bool loop = true)
        {
            clips.RemoveAll(c => c.name == clipName);
            clips.Add(new SpriteAnimationClip
            {
                name = clipName,
                frames = frames,
                fps = fps,
                loop = loop
            });
        }
    }
}
