using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PoetixSDK;
using PoetixSDK.Core;
using PoetixDemo.Audio;

namespace PoetixDemo.UI
{
    /// <summary>
    /// Displays polished animated popup notifications (toasts) whenever items, gold, quest flags,
    /// or story variables change during gameplay or dialogue.
    /// Includes initial state suppression, change debouncing, and smooth uGUI Canvas slide/fade animations.
    /// </summary>
    public class NotificationToastUI : MonoBehaviour
    {
        [Header("Dialogue Manager")]
        [SerializeField] private DialogueManager dialogueRunner;

        [Header("uGUI Canvas Banner Elements")]
        [SerializeField] private GameObject toastBanner;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text detailText;

        [Header("Animation Settings")]
        [SerializeField] private float displayDuration = 2.0f;
        [SerializeField] private float fadeDuration = 0.22f;

        private struct ToastData
        {
            public string Title;
            public string Detail;
            public bool IsPositive;
        }

        private readonly Queue<ToastData> _toastQueue = new();
        private readonly Dictionary<string, StoryValue> _lastKnownValues = new(StringComparer.OrdinalIgnoreCase);
        private bool _isShowingToast = false;
        private Coroutine _toastCoroutine;

        public static NotificationToastUI Instance { get; private set; }
 
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            if (toastBanner != null) toastBanner.SetActive(false);
            if (canvasGroup != null) canvasGroup.alpha = 0f;
        }

        private void Start()
        {
            if (dialogueRunner == null) dialogueRunner = FindFirstObjectByType<DialogueManager>();

            if (dialogueRunner != null)
            {
                // Seed initial known values so startup does NOT fire false toasts
                var initialVars = dialogueRunner.GetAllVariables();
                foreach (var v in initialVars)
                {
                    _lastKnownValues[v.Name] = v.Value;
                }

                dialogueRunner.OnVarChanged += HandleVariableChanged;
                dialogueRunner.OnStateRestored += HandleStateRestored;
            }
        }

        private void OnDestroy()
        {
            if (dialogueRunner != null)
            {
                dialogueRunner.OnVarChanged -= HandleVariableChanged;
                dialogueRunner.OnStateRestored -= HandleStateRestored;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleStateRestored()
        {
            if (dialogueRunner == null) return;
            var currentVars = dialogueRunner.GetAllVariables();
            foreach (var v in currentVars)
            {
                _lastKnownValues[v.Name] = v.Value;
            }
        }

        private void HandleVariableChanged(OnVarChangedDetails details)
        {
            if (string.IsNullOrEmpty(details.Name)) return;

            // 1. If this is the very first time we see this variable, record it and do not fire a toast
            if (!_lastKnownValues.TryGetValue(details.Name, out var lastVal))
            {
                _lastKnownValues[details.Name] = details.NewValue;
                return;
            }

            // 2. Numeric Variables (e.g. Gold, Karma)
            if (details.NewValue.Type == StoryVarType.Number)
            {
                double prevNum = lastVal.Type == StoryVarType.Number ? lastVal.NumberValue : 0;
                double currNum = details.NewValue.NumberValue;
                double diff = currNum - prevNum;

                if (Math.Abs(diff) < 0.001) return; // No actual change

                _lastKnownValues[details.Name] = details.NewValue;

                string sign = diff > 0 ? "+" : "";
                string title = diff > 0
                    ? $"<color=#FFD700><b>[ {sign}{diff:0} {details.Name.ToUpper()} ]</b></color>"
                    : $"<color=#FF6666><b>[ {diff:0} {details.Name.ToUpper()} ]</b></color>";
                string detail = $"Current Total: <color=#FFFFFF><b>{currNum:0}</b></color>";

                QueueToast(title, detail, diff > 0);
            }
            // 3. Boolean Variables / Items (e.g. Sword Upgraded, Has Ancient Relic)
            else if (details.NewValue.Type == StoryVarType.Boolean)
            {
                bool prevBool = lastVal.Type == StoryVarType.Boolean && lastVal.BoolValue;
                bool currBool = details.NewValue.BoolValue;

                if (prevBool == currBool) return; // No actual change

                _lastKnownValues[details.Name] = details.NewValue;

                if (currBool)
                {
                    QueueToast("<color=#00FFFF><b>[ ITEM ACQUIRED ]</b></color>", $"<color=#FFFFFF><b>{details.Name}</b></color>", true);
                }
                else
                {
                    QueueToast("<color=#FFAA66><b>[ ITEM REMOVED ]</b></color>", $"<color=#CCCCCC><b>{details.Name}</b></color>", false);
                }
            }
            // 4. String Variables
            else if (details.NewValue.Type == StoryVarType.String)
            {
                string prevStr = lastVal.StringValue ?? "";
                string currStr = details.NewValue.StringValue ?? "";

                if (string.Equals(prevStr, currStr, StringComparison.Ordinal)) return; // No change

                _lastKnownValues[details.Name] = details.NewValue;
                QueueToast($"<color=#EEEEEE><b>[ {details.Name.ToUpper()} UPDATED ]</b></color>", $"<color=#FFFFFF>\"{currStr}\"</color>", true);
            }
        }

        /// <summary>
        /// Enqueues an animated popup toast notification.
        /// </summary>
        public void QueueToast(string title, string detail, bool isPositive = true)
        {
            _toastQueue.Enqueue(new ToastData { Title = title, Detail = detail, IsPositive = isPositive });

            if (!_isShowingToast && gameObject.activeInHierarchy)
            {
                if (_toastCoroutine != null) StopCoroutine(_toastCoroutine);
                _toastCoroutine = StartCoroutine(ProcessToastQueueRoutine());
            }
        }

        private IEnumerator ProcessToastQueueRoutine()
        {
            _isShowingToast = true;

            while (_toastQueue.Count > 0)
            {
                var toast = _toastQueue.Dequeue();

                if (toastBanner != null && canvasGroup != null)
                {
                    if (titleText != null) titleText.text = toast.Title;
                    if (detailText != null) detailText.text = toast.Detail;

                    toastBanner.SetActive(true);
                    var rect = toastBanner.GetComponent<RectTransform>();
                    Vector2 startPos = new Vector2(0, 30);
                    Vector2 targetPos = new Vector2(0, -26);

                    // Smooth Slide & Fade In
                    float t = 0;
                    while (t < fadeDuration)
                    {
                        t += Time.unscaledDeltaTime;
                        float p = Mathf.Clamp01(t / fadeDuration);
                        float easeOut = Mathf.Sin(p * Mathf.PI * 0.5f);
                        canvasGroup.alpha = easeOut;
                        if (rect != null) rect.anchoredPosition = Vector2.Lerp(startPos, targetPos, easeOut);
                        yield return null;
                    }
                    canvasGroup.alpha = 1f;
                    if (rect != null) rect.anchoredPosition = targetPos;

                    // Display Duration
                    yield return new WaitForSecondsRealtime(displayDuration);

                    // Smooth Fade & Slide Out
                    t = 0;
                    while (t < fadeDuration)
                    {
                        t += Time.unscaledDeltaTime;
                        float p = Mathf.Clamp01(t / fadeDuration);
                        canvasGroup.alpha = 1f - p;
                        if (rect != null) rect.anchoredPosition = Vector2.Lerp(targetPos, startPos, p);
                        yield return null;
                    }
                    canvasGroup.alpha = 0f;
                    toastBanner.SetActive(false);
                }

                yield return new WaitForSecondsRealtime(0.12f);
            }

            _isShowingToast = false;
        }
    }
}
