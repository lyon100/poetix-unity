using UnityEngine;
using PoetixSDK;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PoetixSDK.Samples.Quickstart
{
    /// <summary>
    /// Walks the player left and right. The only Poetix code in the sample: the player stands still while a
    /// conversation is playing, because Poetix never pauses your game by itself.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class QuickstartPlayerMovement : MonoBehaviour
    {
        [Tooltip("Walking speed, in units per second.")]
        [SerializeField] private float moveSpeed = 3f;

        [Tooltip("How far left and right the player can walk.")]
        [SerializeField] private float minX = -6f;
        [SerializeField] private float maxX = 6f;

        private Rigidbody2D _body;
        private SpriteRenderer _sprite;
        private float _input;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _sprite = GetComponentInChildren<SpriteRenderer>();
        }

        private void Update()
        {
            // Stand still while a conversation is playing.
            _input = Poetix.IsPlaying ? 0f : ReadHorizontal();
            if (_sprite != null && _input != 0f) _sprite.flipX = _input < 0f;
        }

        private void FixedUpdate()
        {
            Vector2 position = _body.position;
            position.x = Mathf.Clamp(position.x + _input * moveSpeed * Time.fixedDeltaTime, minX, maxX);
            _body.MovePosition(position);
        }

        private static float ReadHorizontal()
        {
            float horizontal = 0f;
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontal -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;
            }
            var gamepad = Gamepad.current;
            if (gamepad != null && Mathf.Abs(gamepad.leftStick.ReadValue().x) > 0.2f)
            {
                horizontal = Mathf.Sign(gamepad.leftStick.ReadValue().x);
            }
#else
            horizontal = Input.GetAxisRaw("Horizontal");
#endif
            return horizontal;
        }
    }
}
