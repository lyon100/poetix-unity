using UnityEngine;
using TMPro;
using PoetixSDK;
using PoetixSDK.Core;
using PoetixSDK.Generated;
using PoetixDemo.Audio;

namespace PoetixDemo.UI
{
    /// <summary>
    /// Live HUD in the top-left corner displaying runtime blackboard variables (Gold, Blade, Relic, Karma)
    /// with interactive audio feedback whenever gold or items change, and instant updates when a snapshot is restored or the state is reset.
    /// </summary>
    public class BlackboardHUD : MonoBehaviour
    {
        [Header("Dialogue Manager")]
        [SerializeField] private DialogueManager dialogueRunner;

        [Header("HUD Text Labels")]
        [SerializeField] private TMP_Text goldLabel;
        [SerializeField] private TMP_Text bladeLabel;
        [SerializeField] private TMP_Text relicLabel;
        [SerializeField] private TMP_Text karmaLabel;

        private void Start()
        {
            if (dialogueRunner == null) dialogueRunner = FindFirstObjectByType<DialogueManager>();

            if (dialogueRunner != null)
            {
                dialogueRunner.OnVarChanged += HandleVarChanged;
                dialogueRunner.OnStateRestored += RefreshAll;
            }

            RefreshAll();
        }

        private void OnDestroy()
        {
            if (dialogueRunner != null)
            {
                dialogueRunner.OnVarChanged -= HandleVarChanged;
                dialogueRunner.OnStateRestored -= RefreshAll;
            }
        }

        public void RefreshAll()
        {
            if (dialogueRunner != null)
            {
                int gold = dialogueRunner.GetVar<int>(StoryVariables.Gold, 40);
                bool blade = dialogueRunner.GetVar<bool>(StoryVariables.SwordUpgraded, false);
                bool relic = dialogueRunner.GetVar<bool>(StoryVariables.HasAncientRelic, false);
                int karma = dialogueRunner.GetVar<int>(StoryVariables.Karma, 0);
                UpdateHUD(gold, blade, relic, karma);
            }
            else
            {
                UpdateHUD(40, false, false, 0);
            }
        }

        private void HandleVarChanged(OnVarChangedDetails details)
        {
            string varName = details.Name;

            if (string.Equals(varName, StoryVariables.Gold, System.StringComparison.OrdinalIgnoreCase))
            {
                int newGold = (int)details.NewValue.NumberValue;
                int prevGold = (int)details.PrevValue.NumberValue;
                SetGold(newGold);
                if (newGold != prevGold)
                {
                    AudioSFXManager.PlayGoldChange();
                }
            }
            else if (string.Equals(varName, StoryVariables.SwordUpgraded, System.StringComparison.OrdinalIgnoreCase))
            {
                bool upgraded = details.NewValue.BoolValue;
                bool prevUpgraded = details.PrevValue.Type == StoryVarType.Boolean && details.PrevValue.BoolValue;
                SetBlade(upgraded);
                if (upgraded && !prevUpgraded)
                {
                    AudioSFXManager.PlayItemReceived();
                }
            }
            else if (string.Equals(varName, StoryVariables.HasAncientRelic, System.StringComparison.OrdinalIgnoreCase))
            {
                bool hasRelic = details.NewValue.BoolValue;
                bool prevRelic = details.PrevValue.Type == StoryVarType.Boolean && details.PrevValue.BoolValue;
                SetRelic(hasRelic);
                if (hasRelic && !prevRelic)
                {
                    AudioSFXManager.PlayItemReceived();
                }
            }
            else if (string.Equals(varName, StoryVariables.Karma, System.StringComparison.OrdinalIgnoreCase))
            {
                SetKarma((int)details.NewValue.NumberValue);
            }
        }

        public void UpdateHUD(int gold, bool bladeUpgraded, bool hasRelic, int karma)
        {
            SetGold(gold);
            SetBlade(bladeUpgraded);
            SetRelic(hasRelic);
            SetKarma(karma);
        }

        private void SetGold(int gold)
        {
            if (goldLabel != null) goldLabel.text = $"<b>Gold:</b> <color=#FFD700>{gold}</color>";
        }

        private void SetBlade(bool upgraded)
        {
            if (bladeLabel != null)
            {
                bladeLabel.text = upgraded
                    ? "<b>Blade:</b> <color=#00FFFF>Reforged Blade [Tempered]</color>"
                    : "<b>Blade:</b> <color=#AAAAAA>Rusty Steel</color>";
            }
        }

        private void SetRelic(bool hasRelic)
        {
            if (relicLabel != null)
            {
                relicLabel.text = hasRelic
                    ? "<b>Relic:</b> <color=#FF88FF>Ancient Amulet [Active]</color>"
                    : "<b>Relic:</b> <color=#AAAAAA>None</color>";
            }
        }

        private void SetKarma(int karma)
        {
            if (karmaLabel != null) karmaLabel.text = $"<b>Karma:</b> <color=#88FF88>+{karma}</color>";
        }
    }
}
