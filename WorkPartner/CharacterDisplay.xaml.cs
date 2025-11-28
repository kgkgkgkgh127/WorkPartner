using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using WorkPartner;
using DrawingColor = System.Drawing.Color;

namespace WorkPartner
{
    public partial class CharacterDisplay : UserControl
    {
        private static List<ShopItem> _allItemsCache;
        private static DateTime _cacheTimestamp;

        private string _originalBackHairUriPath;
        private string _originalFrontHairUriPath;
        private Color _currentHairColor;

        private string _originalScalpUriPath;

        private string _originalHeadUriPath;
        private string _originalUpperUriPath;
        private string _originalLowerUriPath;
        private Color _currentSkinColor;

        public bool ForceHideBackground { get; set; } = false;
        public bool ForceShowOnlyBackground { get; set; } = false;


        public CharacterDisplay()
        {
            InitializeComponent();
            LoadItemsDbCache();
        }

        private void LoadItemsDbCache()
        {
            if (_allItemsCache != null && (DateTime.Now - _cacheTimestamp).TotalMinutes < 5)
            {
                return;
            }

            try
            {
                var json = File.ReadAllText(DataManager.ItemsDbFilePath);
                _allItemsCache = JsonConvert.DeserializeObject<List<ShopItem>>(json, new StringEnumConverter()) ?? new List<ShopItem>();
                _cacheTimestamp = DateTime.Now;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"아이템 DB 캐시 로딩 실패: {ex.Message}");
                _allItemsCache = new List<ShopItem>();
            }
        }
        public void UpdateCharacter()
        {
            var settings = DataManager.LoadSettings();
            UpdateCharacter(settings);
        }

        private BitmapImage LoadBitmapImageOnLoad(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return null;

            try
            {
                if (relativePath.StartsWith("/"))
                {
                    relativePath = relativePath.Substring(1);
                }

                Uri packUri = new Uri($"pack://application:,,,/{relativePath}", UriKind.Absolute);

                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = packUri;
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LoadBitmapImageOnLoad] 이미지 로드 실패 {relativePath}: {ex.Message}");
                return null;
            }
        }

        public void UpdateCharacter(AppSettings settings)
        {
            if (_allItemsCache == null)
            {
                LoadItemsDbCache();
            }


            if (ForceShowOnlyBackground)
            {
                SetImagePart(Part_Background, settings.EquippedParts.GetValueOrDefault(ItemType.Background));
                return; 
            }

            if (ForceHideBackground)
            {
                Part_Background.Source = null;
            }
            else
            {
                SetImagePart(Part_Background, settings.EquippedParts.GetValueOrDefault(ItemType.Background));
            }

            SetImagePart(Part_Tail, settings.EquippedParts.GetValueOrDefault(ItemType.Tail));
            SetImagePart(Part_Lower, settings.EquippedParts.GetValueOrDefault(ItemType.Lower));
            SetImagePart(Part_Bottom, settings.EquippedParts.GetValueOrDefault(ItemType.Bottom));
            SetImagePart(Part_Shoes, settings.EquippedParts.GetValueOrDefault(ItemType.Shoes));
            SetImagePart(Part_Upper, settings.EquippedParts.GetValueOrDefault(ItemType.Upper));
            SetImagePart(Part_Top, settings.EquippedParts.GetValueOrDefault(ItemType.Top));
            SetImagePart(Part_Outerwear, settings.EquippedParts.GetValueOrDefault(ItemType.Outerwear));
            SetImagePart(Part_Head, settings.EquippedParts.GetValueOrDefault(ItemType.Head));
            SetImagePart(Part_Scalp, settings.EquippedParts.GetValueOrDefault(ItemType.Scalp));
            SetImagePart(Part_BackHair, settings.EquippedParts.GetValueOrDefault(ItemType.BackHair));
            SetImagePart(Part_Face, settings.EquippedParts.GetValueOrDefault(ItemType.Face));
            SetImagePart(Part_AnimalEar, settings.EquippedParts.GetValueOrDefault(ItemType.AnimalEar));
            SetImagePart(Part_Accessory, settings.EquippedParts.GetValueOrDefault(ItemType.Accessory));
            SetImagePart(Part_FrontHair, settings.EquippedParts.GetValueOrDefault(ItemType.FrontHair));
        }

        private void SetImagePart(Image imageControl, EquippedItemInfo equippedInfo)
        {
            if (imageControl == null) return;

            if (equippedInfo == null || equippedInfo.ItemId == Guid.Empty)
            {
                imageControl.Source = null;
                imageControl.Effect = null;
                return;
            }

            var shopItem = _allItemsCache.FirstOrDefault(i => i.Id == equippedInfo.ItemId);
            if (shopItem == null || string.IsNullOrEmpty(shopItem.ImagePath))
            {
                imageControl.Source = null;
                imageControl.Effect = null;
                return;
            }

            try
            {
                BitmapImage originalImage = LoadBitmapImageOnLoad(shopItem.ImagePath);

                Color finalColor = Colors.White;

                bool isSkinPart = (imageControl == Part_Head || imageControl == Part_Upper || imageControl == Part_Lower);

                if ((shopItem.CanChangeColor || isSkinPart) && !string.IsNullOrEmpty(equippedInfo.ColorHex))
                {
                    try { finalColor = (Color)ColorConverter.ConvertFromString(equippedInfo.ColorHex); }
                    catch {  }
                }

                if (imageControl == Part_BackHair)
                {
                    _originalBackHairUriPath = shopItem.ImagePath;
                    _currentHairColor = finalColor;
                }
                else if (imageControl == Part_FrontHair)
                {
                    _originalFrontHairUriPath = shopItem.ImagePath;
                    _currentHairColor = finalColor;
                }
                else if (imageControl == Part_Scalp) 
                {
                    _originalScalpUriPath = shopItem.ImagePath;
                    _currentHairColor = finalColor;
                }
                else if (imageControl == Part_Head) 
                {
                    _originalHeadUriPath = shopItem.ImagePath;
                    _currentSkinColor = finalColor;
                }
                else if (imageControl == Part_Upper) 
                {
                    _originalUpperUriPath = shopItem.ImagePath;
                    _currentSkinColor = finalColor;
                }
                else if (imageControl == Part_Lower) 
                {
                    _originalLowerUriPath = shopItem.ImagePath;
                    _currentSkinColor = finalColor;
                }

                BitmapSource finalImage = ImageProcessor.ApplyColor(originalImage, finalColor);
                imageControl.Source = finalImage;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"이미지 로드 실패 {shopItem.ImagePath}: {ex.Message}");
                imageControl.Source = null;
            }

            imageControl.Effect = null;
        }


        public void SetPartColor(string partType, Color color)
        {
            if (partType == "Hair")
            {
                if (Part_BackHair != null && !string.IsNullOrEmpty(_originalBackHairUriPath))
                {
                    BitmapImage originalBack = LoadBitmapImageOnLoad(_originalBackHairUriPath);
                    Part_BackHair.Source = ImageProcessor.ApplyColor(originalBack, color);
                }

                if (Part_FrontHair != null && !string.IsNullOrEmpty(_originalFrontHairUriPath))
                {
                    BitmapImage originalFront = LoadBitmapImageOnLoad(_originalFrontHairUriPath);
                    Part_FrontHair.Source = ImageProcessor.ApplyColor(originalFront, color);
                }

                if (Part_Scalp != null && !string.IsNullOrEmpty(_originalScalpUriPath))
                {
                    BitmapImage originalScalp = LoadBitmapImageOnLoad(_originalScalpUriPath);
                    Part_Scalp.Source = ImageProcessor.ApplyColor(originalScalp, color);
                }

                _currentHairColor = color;
            }
            else if (partType == "Skin")
            {
                if (Part_Head != null && !string.IsNullOrEmpty(_originalHeadUriPath))
                {
                    BitmapImage originalHead = LoadBitmapImageOnLoad(_originalHeadUriPath);
                    Part_Head.Source = ImageProcessor.ApplyColor(originalHead, color);
                }

                if (Part_Upper != null && !string.IsNullOrEmpty(_originalUpperUriPath))
                {
                    BitmapImage originalUpper = LoadBitmapImageOnLoad(_originalUpperUriPath);
                    Part_Upper.Source = ImageProcessor.ApplyColor(originalUpper, color);
                }

                if (Part_Lower != null && !string.IsNullOrEmpty(_originalLowerUriPath))
                {
                    BitmapImage originalLower = LoadBitmapImageOnLoad(_originalLowerUriPath);
                    Part_Lower.Source = ImageProcessor.ApplyColor(originalLower, color);
                }

                _currentSkinColor = color;
            }
        }
    }
}