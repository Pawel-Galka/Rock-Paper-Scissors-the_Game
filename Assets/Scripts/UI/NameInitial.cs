using TMPro;
using UnityEngine;

namespace TheRPS.UI
{
    public class NameInitial : MonoBehaviour
    {
        [SerializeField] private TMP_Text source;
        [SerializeField] private TMP_Text target;

        private string last;

        private void LateUpdate()
        {
            if (source == null || target == null || source.text == last) return;
            last = source.text;
            string trimmed = string.IsNullOrEmpty(last) ? "" : last.Trim();
            target.text = trimmed.Length > 0 ? char.ToUpperInvariant(trimmed[0]).ToString() : "?";
        }
    }
}
