using GTANetworkAPI;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using Redage.SDK;
using System;
using System.Collections.Generic;
using System.Data;

namespace NeptuneEvo.RevelSystems
{
    public class Market : Script
    {
        #region Settings
        private static nLog Log = new nLog(nameof(Market));
        private static Random rnd = new Random();
        private static int minCurs = 1;
        private static int maxCurs = 5;
        private static int currentCurs = 3;
        #endregion

        #region Инициализация
        [ServerEvent(Event.ResourceStart)]
        public void Event_MarketStart()
        {
            try
            {
                CreateBlip(new BlipData(515, "Скупщик", new Vector3(2012.978, 4984.417, 41.2), 24, true, 0.8f));
                NAPI.TextLabel.CreateTextLabel("~g~Скупщик Джонс", new Vector3(2012.978, 4984.417, 41.3), 10f, 0.1f, 0, new Color(255, 255, 255), true, NAPI.GlobalDimension);

                var ped = NAPI.Ped.CreatePed(0x91497612, new Vector3(2012.978, 4984.417, 41.2), 145f, false, false, false, false, 0);
                NAPI.Data.SetEntityData(ped, "INTERACTION", 17);

                CustomColShape.CreateCylinderColShape(new Vector3(2012.978, 4984.417, 40), 1, 2, 0, ColShapeEnums.FarmerMarket);
                NAPI.Marker.CreateMarker(1, new Vector3(2012.978, 4984.417, 40), new Vector3(), new Vector3(), 0.8f, new Color(255, 255, 255, 220));

                Timers.Start("FarmerMarket_Curs", 1000 * 60 * 60, () =>
                {
                    currentCurs = rnd.Next(minCurs, maxCurs + 1);
                    Log.Write($"Курс скупки обновлён: ${currentCurs}");
                    UpdateAllPlayersMarketInfo();
                });

                Log.Write("Система рынка загружена [by Revel]");
            }
            catch (Exception e)
            {
                Log.Write(e.ToString(), nLog.Type.Error);
            }
        }

        public static void CreateBlip(BlipData data)
        {
            NAPI.Blip.CreateBlip(data.Sprite, data.Position, data.Scale, (byte)data.Color, data.Name, shortRange: data.ShortRange);
        }

        public class BlipData
        {
            public int Sprite { get; set; }
            public string Name { get; set; }
            public Vector3 Position { get; set; }
            public int Color { get; set; }
            public bool ShortRange { get; set; }
            public float Scale { get; set; }

            public BlipData(int sprite, string name, Vector3 position, int color, bool shortRange, float scale = 1f)
            {
                Sprite = sprite;
                Name = name;
                Position = position;
                Color = color;
                ShortRange = shortRange;
                Scale = scale;
            }
        }
        #endregion

        #region Взаимодействие
        [Interaction(ColShapeEnums.FarmerMarket, In: true)]
        public static void In_FarmerMarket(ExtPlayer player)
        {
            Trigger.ClientEvent(player, "hud.oEnter", "Нажмите ~b~E~s~, чтобы поговорить со скупщиком");
        }

        [Interaction(ColShapeEnums.FarmerMarket, Out: true)]
        public static void Out_FarmerMarket(ExtPlayer player)
        {
            Trigger.ClientEvent(player, "hud.cEnter");
        }

        [Interaction(ColShapeEnums.FarmerMarket)]
        public static void OpenMarketMenu(ExtPlayer player)
        {
            try
            {
                if (!player.IsCharacterData()) return;

                var characterData = player.GetCharacterData();
                int hays = GetTotalHayCount(player);
                int seedCount = Farmer.GetTotalSeedCount(player);

                var data = new object[] { currentCurs, hays, seedCount };

                string json = Newtonsoft.Json.JsonConvert.SerializeObject(data);
                Trigger.ClientEvent(player, "openMarket", json);

                Sounds.PlayPlayer3d(player, "cloud/sound/ui/open.ogg", new SoundData { volume = 0.4 });
            }
            catch (Exception e)
            {
                Log.Write(e.ToString(), nLog.Type.Error);
            }
        }
        #endregion

        #region Подсчёт урожая
        private static int GetTotalHayCount(ExtPlayer player)
        {
            int total = 0;
            foreach (var harvest in Farmer.SeedToHarvestMap.Values)
            {
                var item = Chars.Repository.isItem(player, "inventory", harvest);
                if (item != null) total += item.Item.Count;
            }
            return total;
        }

        private static void UpdateAllPlayersMarketInfo()
        {
            foreach (var player in Character.Repository.GetPlayers())
            {
                try
                {
                    if (player.IsCharacterData())
                        UpdateMarketInfo(player);
                }
                catch (Exception) { }
            }
        }
        #endregion

        #region Покупка семян
        [RemoteEvent("farmerBuy")]
        public static void BuySeed(ExtPlayer player, string seedId, int count)
        {
            try
            {
                if (count < 1 || count > 100) count = 1;

                ItemId itemId;
                int price = 0;

                switch (seedId)
                {
                    case "WheatSeed": itemId = ItemId.WheatSeed; price = 5; break;
                    case "CucumberSeed": itemId = ItemId.CucumberSeed; price = 6; break;
                    case "TomatoSeed": itemId = ItemId.TomatoSeed; price = 7; break;
                    case "CabbageSeed": itemId = ItemId.CabbageSeed; price = 6; break;
                    case "PotatoSeed": itemId = ItemId.PotatoSeed; price = 8; break;
                    case "BlueberrySeed": itemId = ItemId.BlueberrySeed; price = 10; break;
                    case "RaspberrySeed": itemId = ItemId.RaspberrySeed; price = 10; break;
                    case "StrawberrySeed": itemId = ItemId.StrawberrySeed; price = 10; break;
                    case "MarijuanaSeed": itemId = ItemId.MarijuanaSeed; price = 50; break;
                    default:
                        Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неизвестные семена", 3000);
                        return;
                }

                int totalPrice = price * count;
                var characterData = player.GetCharacterData();
                if (characterData == null) return;

                if (characterData.Money < totalPrice)
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно денег", 3000);
                    Sounds.PlayPlayer3d(player, "cloud/sound/ui/error.ogg", new SoundData { volume = 0.3 });
                    return;
                }

                if (!MoneySystem.Wallet.Change(player, -totalPrice))
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка при оплате", 3000);
                    return;
                }

                int result = Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", itemId, count);
                if (result == 0)
                {
                    Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Куплено {count} {Chars.Repository.ItemsInfo[itemId].Name} за ${totalPrice}", 3000);
                    Sounds.PlayPlayer3d(player, "cloud/sound/market/purchase.ogg", new SoundData { volume = 0.5 });
                }
                else
                {
                    MoneySystem.Wallet.Change(player, totalPrice);
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно места в инвентаре", 3000);
                    Sounds.PlayPlayer3d(player, "cloud/sound/ui/error.ogg", new SoundData { volume = 0.3 });
                }

                UpdateMarketInfo(player);
            }
            catch (Exception e)
            {
                Log.Write($"BuySeed Exception: {e.ToString()}");
            }
        }
        #endregion

        #region Продажа урожая
        [RemoteEvent("farmerSell")]
        public static void SellHarvest(ExtPlayer player, string itemId, int count)
        {
            try
            {
                if (count < 1 || count > 100) count = 1;

                ItemId item;
                if (itemId == "Marijuana") item = ItemId.Marijuana;
                else if (!Enum.TryParse<ItemId>(itemId, out item))
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неизвестный урожай", 3000);
                    return;
                }

                var info = Chars.Repository.ItemsInfo[item];
                var itemData = Chars.Repository.isItem(player, "inventory", item);
                if (itemData == null || itemData.Item.Count < count)
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно урожая", 3000);
                    Sounds.PlayPlayer3d(player, "cloud/sound/ui/error.ogg", new SoundData { volume = 0.3 });
                    return;
                }

                int totalPrice = currentCurs * count;
                Chars.Repository.Remove(player, $"char_{player.GetCharacterData().UUID}", "inventory", item, count);
                MoneySystem.Wallet.Change(player, totalPrice);

                Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Продано {count} {info.Name} за ${totalPrice}", 3000);
                Sounds.PlayPlayer3d(player, "cloud/sound/market/coins.ogg", new SoundData { volume = 0.5 });

                UpdateMarketInfo(player);
            }
            catch (Exception e)
            {
                Log.Write($"SellHarvest Exception: {e.ToString()}");
            }
        }
        #endregion

        #region Обновление интерфейса
        public static void UpdateMarketInfo(ExtPlayer player)
        {
            if (!player.IsCharacterData()) return;

            var characterData = player.GetCharacterData();
            int hays = GetTotalHayCount(player);
            int seedcount = Farmer.GetTotalSeedCount(player);

            Trigger.ClientEvent(player, "setinfo", new object[] { currentCurs, hays, seedcount });
        }
        #endregion

        #region Переключение страницы
        [RemoteEvent("changePage")]
        public static void ChangePage(ExtPlayer player, int page)
        {
            try
            {
                Trigger.ClientEvent(player, "changePage", page);
                Sounds.PlayPlayer3d(player, "cloud/sound/ui/click.ogg", new SoundData { volume = 0.3 });
            }
            catch (Exception e)
            {
                Log.Write(e.ToString(), nLog.Type.Error);
            }
        }
        #endregion
    }
}