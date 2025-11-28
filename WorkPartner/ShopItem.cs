using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace WorkPartner
{
    public class ShopItem
    {
        public Guid Id { get; set; }
        public string Name { get; set; }

        [JsonConverter(typeof(StringEnumConverter))]
        public ItemType Type { get; set; }
        public int Price { get; set; }
        public string ImagePath { get; set; } 
        public string IconPath { get; set; } 
        public bool CanChangeColor { get; set; } 

        public ShopItem()
        {
            Id = Guid.NewGuid();
        }
    }

    public enum ItemType
    {
        Background,     // 1. 배경
        Tail,           // 2. 꼬리
        Bottom,         // 4. 하의
        Top,            // 6. 상의
        Outerwear,      // 7. 아우터
        BackHair,       // 10. 뒷머리
        Face,           // 11. 얼굴
        AnimalEar,      // 12. 동물귀
        FrontHair,      // 13. 앞머리
        Accessory,      // 14. 장신구
        Shoes,      // 15. 신발

        Lower,          // 3. 하체
        Upper,          // 5. 상체
        Head,           // 8. 머리
        Scalp           // 9. 두피
    }
}