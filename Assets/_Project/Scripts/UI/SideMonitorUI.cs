using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace QuantumRoom.UI
{
    /// <summary>Boczny monitor z przewijanym logiem (najnowsze wpisy na dole).</summary>
    public sealed class SideMonitorUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text header;
        [SerializeField] private TMP_Text logText;
        [SerializeField] private string title = "LOG SYSTEMU";
        [SerializeField] private int maxLines = 9;
        [SerializeField] private Color defaultColor = new Color(0.45f, 0.85f, 0.6f);
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip lineClip;

        private readonly Queue<string> _lines = new Queue<string>();
        private readonly StringBuilder _builder = new StringBuilder();

        private void Awake()
        {
            if (header != null) header.text = title;
            Refresh();
        }

        public void AddLine(string text, Color? color = null)
        {
            string hex = ColorUtility.ToHtmlStringRGB(color ?? defaultColor);
            _lines.Enqueue($"<color=#{hex}>{text}</color>");
            while (_lines.Count > maxLines) _lines.Dequeue();
            Refresh();

            if (audioSource != null && lineClip != null) audioSource.PlayOneShot(lineClip);
        }

        private void Refresh()
        {
            if (logText == null) return;
            _builder.Clear();
            foreach (string line in _lines) _builder.AppendLine(line);
            _builder.Append("<color=#3A7A55>_</color>");
            logText.text = _builder.ToString();
        }
    }
}
