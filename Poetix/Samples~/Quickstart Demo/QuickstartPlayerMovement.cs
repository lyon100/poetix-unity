using UnityEngine;
using Poetix.UI;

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

            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");

            Vector3 direction = new Vector3(horizontal, vertical, 0f).normalized;
            transform.position += direction * (moveSpeed * Time.deltaTime);
        }
    }
}
