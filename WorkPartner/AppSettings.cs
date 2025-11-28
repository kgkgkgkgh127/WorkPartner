using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.IO;
using System.Linq;

namespace WorkPartner
{
    public class AppSettings
    {
        public int Coins { get; set; }
        public string Username { get; set; } = "사용자";
        public int Level { get; set; } = 1;
        public int Experience { get; set; } = 0;
        public double PendingWorkMinutes { get; set; } = 0;
        public string CurrentTask { get; set; } = "없음";
        public List<Guid> OwnedItemIds { get; set; }
        public Dictionary<ItemType, EquippedItemInfo> EquippedParts { get; set; }
        public string Theme { get; set; } = "Light";
        public string AccentColor { get; set; } = "#2195F2";
        public bool MiniTimerShowInfo { get; set; } = true;
        public bool MiniTimerShowCharacter { get; set; } = true;
        public bool MiniTimerShowBackground { get; set; } = true;
        public bool IsIdleDetectionEnabled { get; set; } = true;
        public int IdleTimeoutSeconds { get; set; } = 300;
        public bool IsMiniTimerEnabled { get; set; } = false;
        public bool IsFocusModeEnabled { get; set; } = false;
        public string FocusModeNagMessage { get; set; } = "집중 모드 중입니다!";
        public int FocusModeNagIntervalSeconds { get; set; } = 60;
        public Dictionary<string, string> TagRules { get; set; } = new Dictionary<string, string>();
        public ObservableCollection<string> WorkProcesses { get; set; } = new ObservableCollection<string>();
        public ObservableCollection<string> DistractionProcesses { get; set; } = new ObservableCollection<string>();
        public ObservableCollection<string> PassiveProcesses { get; set; } = new ObservableCollection<string>();

        public Dictionary<string, string> TaskColors { get; set; } = new Dictionary<string, string>();


        public AppSettings()
        {
            OwnedItemIds = new List<Guid>();
            Coins = 100;
            Username = "User";
            IsIdleDetectionEnabled = true;
            IdleTimeoutSeconds = 300;
            FocusModeNagMessage = "작업에 집중할 시간입니다!";
            FocusModeNagIntervalSeconds = 60;

            EquippedParts = new Dictionary<ItemType, EquippedItemInfo>();

            if (EquippedParts.Count == 0)
            {
                EquipDefaultItems();
            }
        }

        private void EquipDefaultItems()
        {
            if (!File.Exists(DataManager.ItemsDbFilePath)) return;

            try
            {
                var json = File.ReadAllText(DataManager.ItemsDbFilePath);
                var allItems = JsonConvert.DeserializeObject<List<ShopItem>>(json, new StringEnumConverter()) ?? new List<ShopItem>();

                var defaultItemsMap = new Dictionary<ItemType, string>
                {
                    { ItemType.Scalp, "기본 두피" },
                    { ItemType.Head, "기본 머리" },
                    { ItemType.Upper, "기본 상체" },
                    { ItemType.Lower, "기본 하체" },
                };

                foreach (var defaultItem in defaultItemsMap)
                {
                    var item = allItems.FirstOrDefault(i => i.Type == defaultItem.Key && i.Price == 0);

                    if (item == null)
                    {
                        item = allItems.FirstOrDefault(i => i.Type == defaultItem.Key && i.Name == defaultItem.Value);
                    }

                    if (item != null)
                    {
                        EquippedParts[item.Type] = new EquippedItemInfo(item.Id, null);

                        if (!OwnedItemIds.Contains(item.Id))
                        {
                            OwnedItemIds.Add(item.Id);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EquipDefaultItems failed: {ex.Message}");
            }
        }
    }
}