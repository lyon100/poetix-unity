using UnityEngine;
using TMPro;

namespace SampleGame2D.Interaction
{
    /// <summary>
    /// Smooth floating in-world prompt badge above an NPC displaying "[E] Talk".
    /// Uses native World-Space SpriteRenderer and TextMeshPro for crisp, exact sizing.
    /// </summary>
    public class FloatingPrompt2D : MonoBehaviour
    {
        [SerializeField] private float bobSpeed = 3.5f;
        [SerializeField] private float bobHeight = 0.08f;

        private Vector3 _initialLocalPos;
        private bool _isVisible;
        private SpriteRenderer _spriteRenderer;
        private TextMeshPro _textMeshPro;

        private void Awake()
        {
            _initialLocalPos = transform.localPosition;
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _textMeshPro = GetComponent<TextMeshPro>() ?? GetComponentInChildren<TextMeshPro>(true);
            SetVisible(false);
        }

        private void Update()
        {
            if (!_isVisible) return;

            // Smooth gentle bobbing motion
            float newY = _initialLocalPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.localPosition = new Vector3(_initialLocalPos.x, newY, _initialLocalPos.z);
        }

        public void SetVisible(bool visible)
        {
            _isVisible = visible;
            gameObject.SetActive(visible);

            if (_spriteRenderer != null)
            {
                _spriteRenderer.enabled = visible;
            }
            if (_textMeshPro != null)
            {
                _textMeshPro.enabled = visible;
            }
        }
    }
}
