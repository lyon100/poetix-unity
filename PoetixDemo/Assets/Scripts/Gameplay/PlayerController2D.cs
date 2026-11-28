using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using PoetixSDK;

namespace PoetixDemo.Gameplay
{
    /// <summary>
    /// 2D platformer movement with jumping and animation, which stops while a conversation is open.
    /// Poetix never pauses your game by itself: this script decides, by listening to Poetix.Started and Poetix.Ended.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class PlayerController2D : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 7.0f;
        [Tooltip("Upward speed of a jump. With the Rigidbody 2D's Gravity Scale of 3, 9.5 clears about 1.5 units.")]
        [SerializeField] private float jumpForce = 9.5f;

        [Header("Visuals & Animation")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private SpriteAnimator2D animator;

        private Rigidbody2D _rb;
        private ContactFilter2D _groundFilter;
        private readonly RaycastHit2D[] _groundHits = new RaycastHit2D[4];
        private bool _isGrounded;
        private float _lastGroundedTime = -1f;

        // A short grace period, so one physics step without ground doesn't count as a jump (that made the run flicker).
        private const float GroundGrace = 0.1f;
        private const float GroundCheckDistance = 0.06f;
        private float _horizontalInput;
        private bool _inConversation;
        private int _conversationEndedFrame = -1;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<SpriteAnimator2D>();

            // Grounded = solid ground just below the feet (any non-trigger collider), so no layer setup is needed.
            _groundFilter = new ContactFilter2D { useTriggers = false };
        }

        private void OnEnable()
        {
            Poetix.Started += HandleConversationStarted;
            Poetix.Ended += HandleConversationEnded;
        }

        private void OnDisable()
        {
            Poetix.Started -= HandleConversationStarted;
            Poetix.Ended -= HandleConversationEnded;
        }

        private void HandleConversationStarted()
        {
            _inConversation = true;
            _horizontalInput = 0f;
            Velocity = new Vector2(0f, Velocity.y);
            if (animator != null) animator.Play("Idle");
        }

        private void HandleConversationEnded()
        {
            _inConversation = false;
            // The key that closed the last line (Space) is also our jump key: ignore it this frame.
            _conversationEndedFrame = Time.frameCount;
        }

        private void Update()
        {
            if (_inConversation || Time.frameCount == _conversationEndedFrame)
            {
                _horizontalInput = 0f;
                return;
            }

            bool jumpPressed = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                float move = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move += 1f;
                _horizontalInput = move;
                jumpPressed = kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
            }
#else
            _horizontalInput = Input.GetAxisRaw("Horizontal");
            jumpPressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
#endif

            if (jumpPressed && Time.time - _lastGroundedTime <= GroundGrace)
            {
                Velocity = new Vector2(Velocity.x, jumpForce);
                _lastGroundedTime = -1f; // no second jump from the same grace period
            }

            if (spriteRenderer != null)
            {
                if (_horizontalInput > 0.05f) spriteRenderer.flipX = false;
                else if (_horizontalInput < -0.05f) spriteRenderer.flipX = true;
            }

            UpdateAnimation();
        }

        private void UpdateAnimation()
        {
            if (animator == null) return;

            // In the air: off the ground for longer than the grace period, or clearly moving up or down.
            bool airborne = !_isGrounded && (Time.time - _lastGroundedTime > GroundGrace || Mathf.Abs(Velocity.y) > 0.5f);
            if (airborne) animator.Play("Jump");
            else if (Mathf.Abs(_horizontalInput) > 0.05f) animator.Play("Run");
            else animator.Play("Idle");
        }

        private void FixedUpdate()
        {
            _isGrounded = false;
            int count = _rb.Cast(Vector2.down, _groundFilter, _groundHits, GroundCheckDistance);
            for (int i = 0; i < count; i++)
            {
                if (_groundHits[i].normal.y > 0.6f) { _isGrounded = true; break; }
            }
            if (_isGrounded) _lastGroundedTime = Time.time;
            if (!_inConversation)
            {
                Velocity = new Vector2(_horizontalInput * moveSpeed, Velocity.y);
            }
        }

        private Vector2 Velocity
        {
#if UNITY_6000_0_OR_NEWER
            get => _rb.linearVelocity;
            set => _rb.linearVelocity = value;
#else
            get => _rb.velocity;
            set => _rb.velocity = value;
#endif
        }
    }
}
