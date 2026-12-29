using System;
using System.Collections.Generic;
using AbysmalOrderedWork.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace AbysmalOrderedWork.UI
{
    /// <summary>
    /// Shared opaque color wheel picker (vanilla HSV wheel + palette) used by area
    /// colors, WorkType colors, skill capacity colors and future quality colors.
    /// Uses the game's Dialog_ColorPickerBase UI and saves the chosen opaque color
    /// through the callback.
    /// </summary>
    internal sealed class Dialog_ColorWheelPicker : Dialog_ColorPickerBase
    {
        private readonly Action<Color> onSave;
        private readonly List<Color> pickableColors;

        public Dialog_ColorWheelPicker(Color initial, Action<Color> onSave)
            : this(initial, DefaultPalette(), onSave)
        {
        }

        public Dialog_ColorWheelPicker(Color initial, List<Color>? palette,
            Action<Color> onSave)
            : base(Widgets.ColorComponents.None, Widgets.ColorComponents.None)
        {
            Color opaque = new Color(initial.r, initial.g, initial.b, 1f);
            color = opaque;
            oldColor = opaque;
            this.onSave = onSave;
            pickableColors = palette != null && palette.Count > 0
                ? new List<Color>(palette)
                : DefaultPalette();
        }

        /// <summary>Shared opaque palette for pickers without a custom palette.</summary>
        internal static List<Color> DefaultPalette()
        {
            List<Color> colors = new List<Color>();
            foreach (string hex in ZonePolicyRules.ColorPalette)
            {
                if (ZonePolicyRules.TryParseZoneColor(hex, out int red, out int green,
                    out int blue))
                {
                    colors.Add(new Color(red / 255f, green / 255f, blue / 255f, 1f));
                }
            }
            return colors;
        }

        protected override Color DefaultColor => oldColor;
        protected override bool ShowDarklight => false;
        protected override List<Color> PickableColors => pickableColors;
        protected override float ForcedColorValue => -1f;
        protected override bool ShowColorTemperatureBar => false;

        protected override void SaveColor(Color saved)
        {
            onSave?.Invoke(new Color(saved.r, saved.g, saved.b, 1f));
        }
    }
}
