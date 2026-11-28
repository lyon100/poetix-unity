using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using PoetixSDK;
using PoetixSDK.Generated;
using PoetixDemo.Audio;

namespace PoetixDemo.UI
{
    /// <summary>
    /// Pops up a banner (with a sound) when the story gives or takes something: gold, the reforged blade,
    /// the relic, karma.
    ///
    /// It watches variables with Poetix.WatchVar, like the HUD, but reacts only while a conversation is playing
    /// (Poetix.IsPlaying). Changes from loading a save, resetting, or the Debug Menu update the HUD silently.
    /// </summary>
    public class NotificationToastUI : MonoBehaviour
    {
        [Header("Banner")]
        [SerializeField] private GameObject toastBanner;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text detailText;

        [Header("Animation")]
        [SerializeField] private float displayDuration = 2.0f;
        [SerializeField] private float fadeDuration = 0.22f;

        private readonly Queue<(string Title, string Detail)> _queue = new();
        private Coroutine _routine;

        private void Awake()
        {
            if (toastBanner != null) toastBanner.SetActive(false);
            if (canvasGroup != null) canvasGroup.alpha = 0f;
        }

        private void Start()
        {
            Poetix.WatchVar<int>(ForsakenOutpostVariables.Gold, OnGoldChanged);
            Poetix.WatchVar<int>(ForsakenOutpostVariables.Karma, OnKarmaChanged);
            Poetix.WatchVar<bool>(ForsakenOutpostVariables.SwordUpgraded, (before, after) => OnItemChanged(after, "Reforged Blade [Tempered]"));
            Poetix.WatchVar<bool>(ForsakenOutpostVariables.HasAncientRelic, (before, after) => OnItemChanged(after, "Ancient Amulet"));
            Poetix.WatchVar<bool>(ForsakenOutpostVariables.GateOpen, OnGateChanged);
        }

        private void OnGateChanged(bool before, bool after)
        {
            if (!Poetix.IsPlaying || !after || before) return;
            Show("<color=#8FF0FF><b>[ THE GATE IS OPEN ]</b></color>", "The way into the catacombs is clear");
            AudioSFXManager.PlayItemReceived();
        }

        private void OnGoldChanged(int before, int after)
        {
            if (!Poetix.IsPlaying) return;
            int diff = after - before;
            string title = diff > 0 ? $"<color=#FFD700><b>[ +{diff} GOLD ]</b></color>" : $"<color=#FF6666><b>[ {diff} GOLD ]</b></color>";
            Show(title, $"You now carry <b>{after}</b> gold");
            AudioSFXManager.PlayGoldChange();
        }

        private void OnKarmaChanged(int before, int after)
        {
            if (!Poetix.IsPlaying || after <= before) return;
            Show("<color=#88FF88><b>[ BLESSING RECEIVED ]</b></color>", $"Karma <b>{after:+0;-0;0}</b>");
        }

        private void OnItemChanged(bool hasItem, string itemName)
        {
            if (!Poetix.IsPlaying) return;
            if (hasItem)
            {
                Show("<color=#00FFFF><b>[ ITEM ACQUIRED ]</b></color>", itemName);
                AudioSFXManager.PlayItemReceived();
            }
            else
            {
                Show("<color=#FFAA66><b>[ ITEM LOST ]</b></color>", itemName);
            }
        }

        /// <summary>Queues a banner. Banners show one after another.</summary>
        public void Show(string title, string detail)
        {
            _queue.Enqueue((title, detail));
            if (_routine == null && isActiveAndEnabled) _routine = StartCoroutine(ShowQueued());
        }

        private IEnumerator ShowQueued()
        {
            var rect = toastBanner != null ? toastBanner.GetComponent<RectTransform>() : null;
            Vector2 hidden = new(0, 30);
            Vector2 shown = new(0, -26);

            while (_queue.Count > 0)
            {
                var (title, detail) = _queue.Dequeue();
                if (toastBanner == null || canvasGroup == null) continue;

                if (titleText != null) titleText.text = title;
                if (detailText != null) detailText.text = detail;
                toastBanner.SetActive(true);

                for (float t = 0; t < fadeDuration; t += Time.unscaledDeltaTime)
                {
                    float p = Mathf.Sin(Mathf.Clamp01(t / fadeDuration) * Mathf.PI * 0.5f);
                    canvasGroup.alpha = p;
                    if (rect != null) rect.anchoredPosition = Vector2.Lerp(hidden, shown, p);
                    yield return null;
                }
                canvasGroup.alpha = 1f;
                if (rect != null) rect.anchoredPosition = shown;

                yield return new WaitForSecondsRealtime(displayDuration);

                for (float t = 0; t < fadeDuration; t += Time.unscaledDeltaTime)
                {
                    float p = Mathf.Clamp01(t / fadeDuration);
                    canvasGroup.alpha = 1f - p;
                    if (rect != null) rect.anchoredPosition = Vector2.Lerp(shown, hidden, p);
                    yield return null;
                }
                canvasGroup.alpha = 0f;
                toastBanner.SetActive(false);

                yield return new WaitForSecondsRealtime(0.12f);
            }

            _routine = null;
        }
    }
}
