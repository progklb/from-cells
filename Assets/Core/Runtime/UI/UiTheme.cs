using UnityEngine;

namespace Core
{
    /// <summary>
    /// The look and feel of the code-built uGUI toolkit (<see cref="Ui"/>): fonts, colours, type sizes and
    /// interaction timings. A game supplies its own asset at Resources/Settings/UiTheme.
    /// </summary>
    [CreateAssetMenu(menuName = "Core/UI Theme", fileName = "UiTheme")]
    public sealed class UiTheme : SettingsAsset<UiTheme>
    {
        [Header("Fonts (first one installed is used)")]
        public string[] SansFonts = { "Segoe UI", "Helvetica Neue", "Arial" };
        public string[] MonoFonts = { "Consolas", "Menlo", "Courier New" };
        [Tooltip("Multiplies every font size in the interface.")]
        [Range(0.5f, 2f)] public float FontScale = 1f;

        [Header("Colours")]
        [Tooltip("Behind everything: letterbox bars, dimmed backdrops.")]
        public Color Backdrop = new Color(0.035f, 0.05f, 0.09f);
        public Color Panel = new Color(0.055f, 0.08f, 0.135f, 0.9f);
        [Tooltip("Buttons and text fields.")]
        public Color Control = new Color(0.08f, 0.12f, 0.19f, 0.95f);
        [Tooltip("The empty part of bars and sliders.")]
        public Color Track = new Color(0.13f, 0.18f, 0.27f);
        public Color Hairline = new Color(0.17f, 0.25f, 0.36f);
        public Color Text = new Color(0.86f, 0.89f, 0.93f);
        [Tooltip("Paragraphs: a little softer than labels.")]
        public Color Body = new Color(0.78f, 0.82f, 0.87f);
        public Color Dim = new Color(0.52f, 0.59f, 0.68f);
        public Color Accent = new Color(0.33f, 0.85f, 0.88f);
        [Tooltip("Progress and confirmation, such as the hold-to-continue wheel.")]
        public Color Positive = new Color(0.25f, 0.88f, 0.62f);

        [Header("Type sizes")]
        public int LabelSize = 22;
        public int ButtonSize = 20;
        public int SectionSize = 16;
        public int RowSize = 18;
        public int BodySize = 19;
        public int PromptSize = 13;
        public int CaptionSize = 26;

        [Header("Hold to continue")]
        public string HoldPromptText = "hold any key to continue";
        [Tooltip("Real seconds after text appears during which input doesn't count.")]
        public float HoldLockOut = 1.5f;
        [Tooltip("Real seconds a key must be held.")]
        public float HoldTime = 1f;

        [Header("Motion")]
        [Tooltip("How much a button grows under the pointer.")]
        public float HoverScale = 1.015f;
        [Tooltip("Height of the cinema bars, in reference pixels.")]
        public float LetterboxHeight = 110f;

        /// <summary>A font size from the theme's scale.</summary>
        public int Scaled(int size) => Mathf.Max(1, Mathf.RoundToInt(size * FontScale));
    }
}
