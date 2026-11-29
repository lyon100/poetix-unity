using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using PoetixSDK;
using PoetixSDK.Generated;

namespace PoetixDemo.Gameplay
{
    /// <summary>
    /// The gate under the tower, opened by the story. The Guardian's victory lines set the story variable "Gate Open";
    /// this script watches it with Poetix.WatchVar, lifts the portcullis and lets the player through.
    /// It is the story driving the game: no dialogue code knows about the gate, and the gate knows nothing about
    /// dialogue, only the variable.
    /// </summary>
    public class CatacombGate2D : MonoBehaviour
    {
        [Tooltip("The portcullis in the doorway. It slides up into the stone when the gate opens.")]
        [FormerlySerializedAs("seal")]
        [SerializeField] private SpriteRenderer portcullis;

        [Tooltip("Blocks the doorway while the gate is shut.")]
        [SerializeField] private Collider2D blocker;

        [Tooltip("How long the portcullis takes to lift, in seconds.")]
        [FormerlySerializedAs("fadeDuration")]
        [SerializeField] private float liftDuration = 2f;

        private Coroutine _lift;
        private Vector3 _closedPosition;

        private void Awake()
        {
            if (portcullis == null) return;
            _closedPosition = portcullis.transform.localPosition;

            // The portcullis is only drawn inside its own closed outline, so it disappears into the arch as it rises
            // instead of showing above the doorway.
            var mask = new GameObject("Portcullis Mask").AddComponent<SpriteMask>();
            mask.sprite = portcullis.sprite;
            mask.transform.SetParent(portcullis.transform.parent, false);
            mask.transform.localPosition = _closedPosition;
            mask.transform.localRotation = portcullis.transform.localRotation;
            mask.transform.localScale = portcullis.transform.localScale;
            portcullis.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        }

        private void Start()
        {
            // callNow: the gate starts in the right state, also after loading a save made with the gate open.
            Poetix.WatchVar<bool>(TheTowerVariables.GateOpen, (before, after) => SetOpen(after, animate: after && !before), callNow: true);
        }

        private void SetOpen(bool open, bool animate)
        {
            if (blocker != null) blocker.enabled = !open;
            if (portcullis == null) return;

            if (_lift != null) StopCoroutine(_lift);
            _lift = null;
            portcullis.transform.localPosition = _closedPosition;

            if (open && animate && isActiveAndEnabled)
            {
                portcullis.gameObject.SetActive(true);
                _lift = StartCoroutine(Lift());
            }
            else
            {
                portcullis.gameObject.SetActive(!open);
            }
        }

        private IEnumerator Lift()
        {
            var transformToMove = portcullis.transform;
            // In the parent's units, like the position it moves.
            float height = portcullis.sprite != null ? portcullis.sprite.bounds.size.y * transformToMove.localScale.y : 0f;
            for (float t = 0; t < liftDuration; t += Time.deltaTime)
            {
                float progress = t / liftDuration;
                // Heavy at first, then faster, with a small judder like a chain catching.
                float eased = progress * progress;
                float judder = Mathf.Sin(t * 40f) * 0.01f * (1f - progress);
                transformToMove.localPosition = _closedPosition + new Vector3(judder, eased * height, 0f);
                yield return null;
            }
            portcullis.gameObject.SetActive(false);
            transformToMove.localPosition = _closedPosition;
            _lift = null;
        }
    }
}
