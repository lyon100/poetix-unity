using UnityEngine;
using TMPro;
using PoetixSDK;
using PoetixSDK.Generated;

namespace PoetixDemo.UI
{
    /// <summary>
    /// Top-left HUD showing the story variables the player cares about: Gold, Blade, Relic and Karma.
    ///
    /// Each label watches one variable with Poetix.WatchVar. The callback runs whenever the variable changes:
    /// from the story, from the Debug Menu, from game code, or when a save is loaded. callNow: true also runs it
    /// once at start, so the HUD shows the story's starting values before the first conversation.
    /// The variable names come from the generated TheTowerVariables constants.
    /// </summary>
    public class BlackboardHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text goldLabel;
        [SerializeField] private TMP_Text bladeLabel;
        [SerializeField] private TMP_Text relicLabel;
        [SerializeField] private TMP_Text karmaLabel;

        private void Start()
        {
            Poetix.WatchVar<int>(TheTowerVariables.Gold, (before, after) => SetGold(after), callNow: true);
            Poetix.WatchVar<bool>(TheTowerVariables.SwordUpgraded, (before, after) => SetBlade(after), callNow: true);
            Poetix.WatchVar<bool>(TheTowerVariables.HasAncientRelic, (before, after) => SetRelic(after), callNow: true);
            Poetix.WatchVar<int>(TheTowerVariables.Karma, (before, after) => SetKarma(after), callNow: true);
        }

        private void SetGold(int gold)
        {
            if (goldLabel != null) goldLabel.text = $"<b>Gold:</b> <color=#FFD700>{gold}</color>";
        }

        private void SetBlade(bool upgraded)
        {
            if (bladeLabel == null) return;
            bladeLabel.text = upgraded
                ? "<b>Blade:</b> <color=#00FFFF>Silvered Blade</color>"
                : "<b>Blade:</b> <color=#AAAAAA>Rusty Blade</color>";
        }

        private void SetRelic(bool hasRelic)
        {
            if (relicLabel == null) return;
            relicLabel.text = hasRelic
                ? "<b>Relic:</b> <color=#FF88FF>Kael's Amulet</color>"
                : "<b>Relic:</b> <color=#AAAAAA>None</color>";
        }

        private void SetKarma(int karma)
        {
            if (karmaLabel != null) karmaLabel.text = $"<b>Karma:</b> <color=#88FF88>{karma:+0;-0;0}</color>";
        }
    }
}
