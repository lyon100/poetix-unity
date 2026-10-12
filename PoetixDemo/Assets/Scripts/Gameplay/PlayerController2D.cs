using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Poetix.UI;

namespace PoetixDemo.Gameplay
{
    /// <summary>
    /// Smooth 2D platformer movement with jumping, ground detection, animation state driving, and dialogue freeze.
    /// Fully compatible with Unity 6 (linearVelocity) and older Unity versions (velocity).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class PlayerController2D : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 7.0f;
        [SerializeField] private float jumpForce = 11.5f;

        [Header("Ground Check")]
        [SerializeField] private Transform groundCheck;
        [SerializeField] private float groundCheckRadius = 0.25f;
        [SerializeField] private LayerMask groundLayer;

        [Header("Visuals & Animation")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private SpriteAnimator2D animator;

        private Rigidbody2D _rb;
        private bool _isGrounded;
        private float _horizontalInput;
        private bool _canMove = true;

        public static PlayerController2D Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            Instance = null;
        }

        private Vector2 Velocity
        {
            get
            {
#if UNITY_6000_0_OR_NEWER
                return _rb != null ? _rb.linearVelocity : Vector2.zero;
#else
                return _rb != null ? _rb.velocity : Vector2.zero;
#endif
            }
            set
            {
                if (_rb != null)
                {
#if UNITY_6000_0_OR_NEWER
                    _rb.linearVelocity = value;
#else
                    _rb.velocity = value;
#endif
                }
            }
        }

        public bool CanMove
        {
            get => _canMove;
            set
            {
                _canMove = value;
                if (!_canMove && _rb != null)
                {
                    Velocity = new Vector2(0, Velocity.y);
                    if (animator != null) animator.Play("Idle");
                }
            }
        }

        private void Awake()
        {
            Instance = this;
            _rb = GetComponent<Rigidbody2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<SpriteAnimator2D>();
        }

        private void OnEnable()
        {
            StandardDialogueUI.OnAnyDialogueOpened += HandleDialogueOpened;
            StandardDialogueUI.OnAnyDialogueClosed += HandleDialogueClosed;
            DeveloperDebugHUD.OnHUDOpened += HandleDialogueOpened;
            DeveloperDebugHUD.OnHUDClosed += HandleDialogueClosed;
        }

        private void OnDisable()
        {
            StandardDialogueUI.OnAnyDialogueOpened -= HandleDialogueOpened;
            StandardDialogueUI.OnAnyDialogueClosed -= HandleDialogueClosed;
            DeveloperDebugHUD.OnHUDOpened -= HandleDialogueOpened;
            DeveloperDebugHUD.OnHUDClosed -= HandleDialogueClosed;
        }

        private void HandleDialogueOpened() => CanMove = false;
        private void HandleDialogueClosed() => CanMove = true;

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!_canMove || DeveloperDebugHUD.IsAnyDebugHUDOpen)
            {
                _horizontalInput = 0f;
                if (animator != null) animator.Play("Idle");
                return;
            }

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                float move = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move += 1f;
                _horizontalInput = move;

                if ((kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) && _isGrounded)
                {
                    Velocity = new Vector2(Velocity.x, jumpForce);
                }
            }
#else
            _horizontalInput = Input.GetAxisRaw("Horizontal");

            if ((Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) && _isGrounded)
            {
                Velocity = new Vector2(Velocity.x, jumpForce);
            }
#endif

            // Flip sprite based on movement direction
            if (_horizontalInput > 0.05f && spriteRenderer != null)
            {
                spriteRenderer.flipX = false;
            }
            else if (_horizontalInput < -0.05f && spriteRenderer != null)
            {
                spriteRenderer.flipX = true;
            }

            // Update Animations
            UpdateAnimation();
        }

        private void UpdateAnimation()
        {
            if (animator == null) return;

            if (!_isGrounded)
            {
                animator.Play("Jump");
            }
            else if (Mathf.Abs(_horizontalInput) > 0.05f)
            {
                animator.Play("Run");
            }
            else
            {
                animator.Play("Idle");
            }
        }

        private void FixedUpdate()
        {
            // Ground check
            Vector2 checkPos = groundCheck != null ? (Vector2)groundCheck.position : (Vector2)transform.position + Vector2.down * 0.5f;
            _isGrounded = Physics2D.OverlapCircle(checkPos, groundCheckRadius, groundLayer);

            // Apply horizontal velocity
            if (_canMove)
            {
                Velocity = new Vector2(_horizontalInput * moveSpeed, Velocity.y);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Vector2 checkPos = groundCheck != null ? (Vector2)groundCheck.position : (Vector2)transform.position + Vector2.down * 0.5f;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(checkPos, groundCheckRadius);
        }
    }
}
