using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace WorkPartner
{
    public class AvatarPageHelpers
    {
        public void SaveEquippedColor(string partType, Color color)
        {
            var settings = DataManager.LoadSettings();
            var partToUpdate = new List<EquippedItemInfo>();

            if (partType == "Hair")
            {
                if (settings.EquippedParts.TryGetValue(ItemType.BackHair, out var backHair))
                    partToUpdate.Add(backHair);
                if (settings.EquippedParts.TryGetValue(ItemType.FrontHair, out var frontHair))
                    partToUpdate.Add(frontHair);
            }

            if (partToUpdate.Count > 0)
            {
                string hex = color.ToString();

                foreach (var partInfo in partToUpdate)
                {
                    if (partInfo != null)
                    {
                        partInfo.ColorHex = hex;
                    }
                }
                DataManager.SaveSettings(settings);
            }
        }
    }
}