using System.Collections;
using UnityEngine;
using PoetixSDK;
using PoetixSDK.Generated;

namespace PoetixDemo.Gameplay
{
    /// <summary>
    /// The Catacombs Gate, opened by the story. The Guardian's victory lines set the story variable "Gate Open"; this
    /// script watches it with Poetix.WatchVar, fades the seal away and lets the player through.
    /// It is the story driving the game: no dialogue code knows about the gate, and the gate knows nothing about
    /// dialogue, only the variable.
    /// </summary>
    public class CatacombGate2D : MonoBehaviour
    {
        [Tooltip("The seal in front of the doorway (the barrier and the Guardian Spirit).")]
        [SerializeField] private SpriteRenderer seal;

        [Tooltip("Blocks the doorway while the seal holds.")]
        [SerializeField] private Collider2D blocker;

        [SerializeField] private float fadeDuration = 1.5f;

        private Coroutine _fade;

        private void Start()
        {
            // callNow: the gate starts in the right state, also after loading a save made with the gate open.
            Poetix.WatchVar<bool>(ForsakenOutpostVariables.GateOpen, (before, after) => SetOpen(after, animate: after && !before), callNow: true);
        }

        private void SetOpen(bool open, bool animate)
        {
            if (blocker != null) blocker.enabled = !open;
            if (seal == null) return;

            if (_fade != null) StopCoroutine(_fade);
            if (animate && isActiveAndEnabled)
            {
                _fade = StartCoroutine(FadeOut());
            }
            else
            {
                seal.gameObject.SetActive(!open);
                SetSealAlpha(1f);
            }
        }

        private IEnumerator FadeOut()
        {
            for (float t = 0; t < fadeDuration; t += Time.deltaTime)
            {
                SetSealAlpha(1f - t / fadeDuration);
                yield return null;
            }
            seal.gameObject.SetActive(false);
            SetSealAlpha(1f);
            _fade = null;
        }

        private void SetSealAlpha(float alpha)
        {
            var color = seal.color;
            color.a = alpha;
            seal.color = color;
        }
    }
}
