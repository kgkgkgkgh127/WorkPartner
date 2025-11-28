using System;

namespace WorkPartner
{
    public class EquippedItemInfo
    {
        public Guid ItemId { get; set; }

        public string ColorHex { get; set; }

        public EquippedItemInfo()
        {
            ItemId = Guid.Empty;
            ColorHex = null;
        }

        public EquippedItemInfo(Guid id, string colorHex = null)
        {
            ItemId = id;
            ColorHex = colorHex;
        }
    }
}