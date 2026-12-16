using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    // Serialized on the original Main Menu canvas. The same buttons are used in Play.
    public sealed class HarborTitle : MonoBehaviour
    {
        public Button resume, story, roam, settings, quit;
        public TMP_Text status;
        public RectTransform choices;

        internal void Refresh(bool hasSave, string caption)
        {
            resume.gameObject.SetActive(hasSave);
            choices.anchoredPosition = hasSave ? Vector2.zero : new Vector2(0, 32);
            status.enableAutoSizing=true;
            status.fontSizeMin=12;
            status.fontSizeMax=18;
            status.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,hasSave?48:32);
            status.text = caption;
        }
    }
}
