using UnityEngine;

namespace HamsterEscape.Data
{
    /// <summary>
    /// Color and spacing tokens matching design_system.md.
    /// </summary>
    [CreateAssetMenu(fileName = "UITheme", menuName = "Hamster Escape/Data/UI Theme")]
    public sealed class UITheme : ScriptableObject
    {
        [Header("Colors")]
        [SerializeField] private Color _primaryAccent = new Color32(0xE8, 0x9B, 0x3C, 0xFF);
        [SerializeField] private Color _panelCream = new Color32(0xF8, 0xEF, 0xDF, 0xFF);
        [SerializeField] private Color _kraftTan = new Color32(0xC9, 0x9F, 0x6E, 0xFF);
        [SerializeField] private Color _inkDark = new Color32(0x2E, 0x22, 0x1B, 0xFF);
        [SerializeField] private Color _tapeGrey = new Color32(0xB8, 0xB2, 0xA6, 0xFF);
        [SerializeField] private Color _wetBlue = new Color32(0x5B, 0x8F, 0xB9, 0xFF);
        [SerializeField] private Color _hazardRed = new Color32(0xC9, 0x4E, 0x3A, 0xFF);
        [SerializeField] private Color _seedGold = new Color32(0xF2, 0xC1, 0x4E, 0xFF);

        public Color PrimaryAccent => _primaryAccent;
        public Color PanelCream => _panelCream;
        public Color KraftTan => _kraftTan;
        public Color InkDark => _inkDark;
        public Color TapeGrey => _tapeGrey;
        public Color WetBlue => _wetBlue;
        public Color HazardRed => _hazardRed;
        public Color SeedGold => _seedGold;
    }
}
