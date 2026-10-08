using UnityEngine;
using Poetix.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Poetix.Samples.Quickstart
{
    /// <summary>
    /// Demonstrates how to lock and unlock player input during dialogue
    /// using Poetix static lifecycle events.
    /// </summary>
    public class QuickstartPlayerMovement : MonoBehaviour
    {
        [Tooltip("Movement speed units per second.")]
        [SerializeField] private float moveSpeed = 4.5f;

        private bool _canMove = true;

        private void OnEnable()
        {
            // Subscribe to static lifecycle events to freeze/unfreeze movement automatically
            StandardDialogueUI.OnAnyDialogueOpened += FreezeMovement;
            StandardDialogueUI.OnAnyDialogueClosed += UnfreezeMovement;
        }

        private void OnDisable()
        {
            // Always unsubscribe to prevent dangling listener leaks
            StandardDialogueUI.OnAnyDialogueOpened -= FreezeMovement;
            StandardDialogueUI.OnAnyDialogueClosed -= UnfreezeMovement;
        }

        private void FreezeMovement()
        {
            _canMove = false;
        }

        private void UnfreezeMovement()
        {
            _canMove = true;
        }

        private void Update()
        {
            if (!_canMove) return;

            float horizontal = 0f;
            float vertical = 0f;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) horizontal -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) horizontal += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) vertical -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) vertical += 1f;
            }
            var gp = Gamepad.current;
            if (gp != null)
            {
                var stick = gp.leftStick.ReadValue();
                if (Mathf.Abs(stick.x) > 0.1f) horizontal = stick.x;
                if (Mathf.Abs(stick.y) > 0.1f) vertical = stick.y;
            }
#else
            try
            {
                horizontal = Input.GetAxisRaw("Horizontal");
                vertical = Input.GetAxisRaw("Vertical");
            }
            catch (System.InvalidOperationException)
            {
            }
#endif

            Vector3 direction = new Vector3(horizontal, vertical, 0f).normalized;
            transform.position += direction * (moveSpeed * Time.deltaTime);
        }
    }
}
