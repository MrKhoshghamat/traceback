using System;
using System.Globalization;
using TMPro;
using Traceback.Core;

namespace Traceback.Presentation
{
    // Turns catalog keys into display text for one language.
    public sealed class Localizer
    {
        private readonly TextCatalog _catalog;

        public Localizer(TextCatalog catalog, string lang)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException("catalog");
            }

            _catalog = catalog;
            Lang = lang;
        }

        public string Lang { get; }

        public bool IsRtl
        {
            get { return Lang == "fa"; }
        }

        public string Text(string key, params object[] args)
        {
            return Digits.Localize(_catalog.Get(Lang, key, args), Lang);
        }

        public string Number(int value)
        {
            return Digits.Localize(value.ToString(CultureInfo.InvariantCulture), Lang);
        }

        // Sets the label text; right-to-left text is shaped and ordered first.
        public void Apply(TMP_Text label, string text)
        {
            if (PersianShaper.ContainsRtl(text))
            {
                label.isRightToLeftText = true;
                label.text = PersianShaper.PrepareForRtlText(text);
            }
            else
            {
                label.isRightToLeftText = false;
                label.text = text;
            }
        }

        // Mirrors Left and Right alignments in right-to-left languages. Center stays.
        public TextAlignmentOptions Align(TextAlignmentOptions ltr)
        {
            if (!IsRtl)
            {
                return ltr;
            }

            switch (ltr)
            {
                case TextAlignmentOptions.TopLeft: return TextAlignmentOptions.TopRight;
                case TextAlignmentOptions.TopRight: return TextAlignmentOptions.TopLeft;
                case TextAlignmentOptions.Left: return TextAlignmentOptions.Right;
                case TextAlignmentOptions.Right: return TextAlignmentOptions.Left;
                case TextAlignmentOptions.BottomLeft: return TextAlignmentOptions.BottomRight;
                case TextAlignmentOptions.BottomRight: return TextAlignmentOptions.BottomLeft;
                case TextAlignmentOptions.BaselineLeft: return TextAlignmentOptions.BaselineRight;
                case TextAlignmentOptions.BaselineRight: return TextAlignmentOptions.BaselineLeft;
                case TextAlignmentOptions.MidlineLeft: return TextAlignmentOptions.MidlineRight;
                case TextAlignmentOptions.MidlineRight: return TextAlignmentOptions.MidlineLeft;
                case TextAlignmentOptions.CaplineLeft: return TextAlignmentOptions.CaplineRight;
                case TextAlignmentOptions.CaplineRight: return TextAlignmentOptions.CaplineLeft;
                default: return ltr;
            }
        }
    }
}
