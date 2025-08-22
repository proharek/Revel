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
    public class Farmer : Script
    {
        #region Settings
        private static nLog Log = new nLog(nameof(Farmer));
        private static List<CharacterData> Farmers = new List<CharacterData>();
        private static Random rnd = new Random();
        private static int minsec = 40;
        private static int maxsec = 100;
        private static int maxlvl = 10; // Макс уровень — 10

        public static Dictionary<int, FarmerUpgrades> PlayerUpgrades = new Dictionary<int, FarmerUpgrades>();
        #endregion

        #region Улучшения
        public class FarmerUpgrades
        {
            public bool HasSprinkler { get; set; }
            public bool HasWheelbarrow { get; set; }
            public int Fertilizer { get; set; }
            public bool HasWorker { get; set; }
        }
        #endregion

        #region Семена → Урожай
        public static Dictionary<ItemId, ItemId> SeedToHarvestMap = new Dictionary<ItemId, ItemId>
        {
            { ItemId.WheatSeed, ItemId.Wheat },
            { ItemId.CucumberSeed, ItemId.Cucumber },
            { ItemId.TomatoSeed, ItemId.Tomato },
            { ItemId.CabbageSeed, ItemId.Cabbage },
            { ItemId.PotatoSeed, ItemId.Potato },
            { ItemId.BlueberrySeed, ItemId.Blueberry },
            { ItemId.RaspberrySeed, ItemId.Raspberry },
            { ItemId.StrawberrySeed, ItemId.Strawberry },
            { ItemId.MarijuanaSeed, ItemId.Marijuana }
        };

        private static Dictionary<ItemId, int> BaseYield = new Dictionary<ItemId, int>
        {
            { ItemId.Wheat, 1 },
            { ItemId.Cucumber, 1 },
            { ItemId.Tomato, 1 },
            { ItemId.Cabbage, 1 },
            { ItemId.Potato, 1 },
            { ItemId.Blueberry, 1 },
            { ItemId.Raspberry, 1 },
            { ItemId.Strawberry, 1 },
            { ItemId.Marijuana, 1 }
        };

        private static List<ItemId> ValidSeeds = new List<ItemId>
        {
            ItemId.WheatSeed,
            ItemId.CucumberSeed,
            ItemId.TomatoSeed,
            ItemId.CabbageSeed,
            ItemId.PotatoSeed,
            ItemId.BlueberrySeed,
            ItemId.RaspberrySeed,
            ItemId.StrawberrySeed,
            ItemId.MarijuanaSeed
        };
        #endregion

        #region Инициализация
        [ServerEvent(Event.ResourceStart)]
        public void Event_FarmerStart()
        {
            try
            {
                CreateBlip(new BlipData(480, "Ферма", new Vector3(2027.6912, 4978.55, 41.120125), 5, true, 0.8f));
                NAPI.TextLabel.CreateTextLabel("~g~Фермер", new Vector3(2027.6912, 4978.55, 41.220125), 10f, 0.1f, 0, new Color(255, 255, 255), true, NAPI.GlobalDimension);

                var ped = NAPI.Ped.CreatePed(0xEF154C47, new Vector3(2027.6912, 4978.55, 41.120125), -137f, false, false, false, false, 0);
                NAPI.Data.SetEntityData(ped, "INTERACTION", 16);

                CustomColShape.CreateCylinderColShape(new Vector3(2028.2979, 4977.759, 40), 1, 2, 0, ColShapeEnums.FarmerMenu);
                NAPI.Marker.CreateMarker(1, new Vector3(2028.2979, 4977.759, 40), new Vector3(), new Vector3(), 0.8f, new Color(255, 255, 255, 220));

                for (int i = 0; i < Checkpoints.Count; i++)
                    CustomColShape.CreateCylinderColShape(Checkpoints[i], 1, 2, 0, ColShapeEnums.FarmerPoint, i);

                var waterPoints = new Vector3[]
                {
                    new Vector3(2038.4, 4965.7, 40.1),
                    new Vector3(2035.5, 4970.2, 40.0),
                    new Vector3(2040.0, 4960.0, 40.0),
                    new Vector3(2045.0, 4968.0, 40.0)
                };

                foreach (var pos in waterPoints)
                {
                    CustomColShape.CreateCylinderColShape(pos, 1.0f, 2.0f, 0, ColShapeEnums.FillWateringCan);
                    NAPI.Marker.CreateMarker(1, pos, new Vector3(), new Vector3(), 0.8f, new Color(0, 100, 255, 200));
                    NAPI.TextLabel.CreateTextLabel("~b~Бочка с водой", new Vector3(pos.X, pos.Y, pos.Z + 1.0), 10f, 0.3f, 0, new Color(255, 255, 255), true, NAPI.GlobalDimension);
                }

                MySQL.Query("CREATE TABLE IF NOT EXISTS `farmer` (uuid INT PRIMARY KEY, level INT, exp INT, allpoints INT)");
                MySQL.Query("CREATE TABLE IF NOT EXISTS `farmer_upgrades` (uuid INT PRIMARY KEY, sprinkler TINYINT(1), wheelbarrow TINYINT(1), fertilizer INT, worker TINYINT(1))");

                Log.Write("Система фермы загружена [by Revel]");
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
        [Interaction(ColShapeEnums.FarmerMenu, In: true)]
        public static void In_FarmerMenu(ExtPlayer player)
        {
            Trigger.ClientEvent(player, "hud.oEnter", "Нажмите ~b~E~s~, чтобы поговорить с фермером");
        }

        [Interaction(ColShapeEnums.FarmerMenu, Out: true)]
        public static void Out_FarmerMenu(ExtPlayer player)
        {
            Trigger.ClientEvent(player, "hud.cEnter");
        }

        [Interaction(ColShapeEnums.FarmerMenu)]
        public static void OpenFarmerMenu(ExtPlayer player)
        {
            try
            {
                var characterData = player.GetCharacterData();
                if (characterData == null) return;

                LoadLvl(player, "farmer");
                LoadUpgrades(player);

                int[] jobinfo = player.GetData<int[]>("job_farmer");
                var upgrades = PlayerUpgrades.ContainsKey(characterData.UUID) ? PlayerUpgrades[characterData.UUID] : new FarmerUpgrades();

                var data = new object[]
                {
                    jobinfo[0], jobinfo[1], jobinfo[2], GetTotalSeedCount(player), Farmers.Count,
                    player.GetData<bool>("ON_WORK"), maxlvl,
                    upgrades.HasSprinkler, upgrades.HasWheelbarrow, upgrades.Fertilizer, upgrades.HasWorker
                };

                string json = Newtonsoft.Json.JsonConvert.SerializeObject(data);
                Trigger.ClientEvent(player, "openFarmerMenu", json);
                Sounds.PlayPlayer3d(player, "cloud/sound/ui/open.ogg", new SoundData { volume = 0.4 });
            }
            catch (Exception e)
            {
                Log.Write(e.ToString(), nLog.Type.Error);
            }
        }
        #endregion

        #region Работа
        [RemoteEvent("changeWorkState")]
        public static void StartWork(ExtPlayer player, bool state)
        {
            try
            {
                if (state)
                {
                    bool hasAnySeed = false;
                    foreach (var seed in ValidSeeds)
                    {
                        var item = Chars.Repository.isItem(player, "inventory", seed);
                        if (item != null && item.Item.Count > 0)
                        {
                            hasAnySeed = true;
                            break;
                        }
                    }

                    if (!hasAnySeed)
                    {
                        Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет семян", 2000);
                        Sounds.PlayPlayer3d(player, "cloud/sound/ui/error.ogg", new SoundData { volume = 0.3 });
                        return;
                    }

                    for (int i = 0; i < Checkpoints.Count; i++)
                    {
                        Trigger.ClientEvent(player, "createPlant", Convert.ToInt32($"10{i}"), "Плантация", 1, Checkpoints[i], 1, 0, 255, 0, 0);
                        player.SetData($"seedplant{i}", false);
                        player.ResetData($"regenplant{i}");
                    }

                    Farmers.Add(player.GetCharacterData());
                    SetFarmerClothes(player);
                    Attachments.AddAttachment(player, Attachments.AttachmentsName.FarmerTool);

                    player.SetData("jobname", "farmer");
                    player.SetData("ON_WORK", true);
                    Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы устроились работать фермером", 2000);
                    Sounds.PlayPlayer3d(player, "cloud/sound/ui/success.ogg", new SoundData { volume = 0.4 });
                }
                else
                {
                    Farmers.Remove(player.GetCharacterData());
                    for (int i = 0; i < Checkpoints.Count; i++)
                    {
                        Trigger.ClientEvent(player, "deletePlant", Convert.ToInt32($"10{i}"));
                        Timers.Stop($"{player.Name}farmer{i}");
                        player.SetData($"seedplant{i}", false);
                        player.ResetData($"regenplant{i}");
                    }

                    SaveLvl(player, "farmer");
                    SaveUpgrades(player);
                    Customization.ApplyCharacter(player);
                    Attachments.RemoveAttachment(player, Attachments.AttachmentsName.FarmerTool);

                    player.ResetData("job_farmer");
                    player.ResetData("jobname");
                    player.SetData("ON_WORK", false);
                    Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы уволились с работы фермера", 2000);
                    Sounds.PlayPlayer3d(player, "cloud/sound/ui/close.ogg", new SoundData { volume = 0.4 });
                }
            }
            catch (Exception e)
            {
                Log.Write(e.ToString(), nLog.Type.Error);
            }
        }
        #endregion

        #region Грядки
        [Interaction(ColShapeEnums.FarmerPoint, In: true)]
        private static void PlayerEnterCheckpoint(ExtPlayer player, int colShape)
        {
            try
            {
                if (player.IsInVehicle || player.GetData<string>("jobname") != "farmer") return;
                var colID = colShape;
                if (player.HasData($"regenplant{colID}")) return;

                var characterData = player.GetCharacterData();
                if (characterData == null) return;

                if (!player.HasData("job_farmer"))
                    LoadLvl(player, "farmer");

                var upgrades = PlayerUpgrades.ContainsKey(characterData.UUID) ? PlayerUpgrades[characterData.UUID] : new FarmerUpgrades();
                int[] jobinfo = player.GetData<int[]>("job_farmer");
                if (jobinfo == null) return;

                ItemId currentSeed = ItemId.WheatSeed;
                if (!SeedToHarvestMap.ContainsKey(currentSeed)) return;

                ItemId harvestItem = SeedToHarvestMap[currentSeed];
                int baseYield = BaseYield[harvestItem];

                if (!player.GetData<bool>($"seedplant{colID}"))
                {
                    var seedItem = Chars.Repository.isItem(player, "inventory", currentSeed);
                    if (seedItem == null || seedItem.Item.Count < 1)
                    {
                        Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Нет {Chars.Repository.ItemsInfo[currentSeed].Name}", 2000);
                        Sounds.PlayPlayer3d(player, "cloud/sound/ui/error.ogg", new SoundData { volume = 0.3 });
                        return;
                    }

                    player.SetData($"seedplant{colID}", true);
                    Chars.Repository.Remove(player, $"char_{characterData.UUID}", "inventory", currentSeed, 1);
                    NAPI.Task.Run(() => Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Семена посажены", 2000), 5000);

                    if (player.HasData("WATERING_CAN_FULL"))
                    {
                        player.ResetData("WATERING_CAN_FULL");
                        Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Лейка опустошена", 3000);
                    }

                    Sounds.PlayPlayer3d(player, "cloud/sound/farmer/watering.ogg", new SoundData { volume = 0.5 });
                }
                else
                {
                    player.ResetData("job_farmer");

                    if (jobinfo[1] >= 100 && jobinfo[0] < maxlvl)
                    {
                        player.SetData("job_farmer", new int[] { ++jobinfo[0], jobinfo[1] - 100, ++jobinfo[2] });
                        Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Поздравляем с новым уровнем: {jobinfo[0]}", 2000);
                    }
                    else
                    {
                        player.SetData("job_farmer", new int[] { jobinfo[0], ++jobinfo[1], ++jobinfo[2] });
                    }

                    if (Chars.Repository.isFreeSlots(player, harvestItem) != 0)
                    {
                        Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно места в инвентаре", 2000);
                        Sounds.PlayPlayer3d(player, "cloud/sound/ui/error.ogg", new SoundData { volume = 0.3 });
                        return;
                    }

                    player.SetData($"seedplant{colID}", false);

                    int yield = baseYield;
                    if (upgrades.HasWheelbarrow) yield += 5;
                    if (upgrades.Fertilizer > 0)
                    {
                        yield = (int)(yield * 1.25);
                        upgrades.Fertilizer--;
                    }

                    NAPI.Task.Run(() =>
                    {
                        Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", harvestItem, yield);
                        Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Собрано: {yield} {Chars.Repository.ItemsInfo[harvestItem].Name}", 2000);
                    }, 5000);

                    Sounds.PlayPlayer3d(player, "cloud/sound/farmer/harvest.ogg", new SoundData { volume = 0.5 });
                }

                Trigger.ClientEvent(player, "deletePlant", Convert.ToInt32($"10{colID}"));
                PlayFarmerAnimation(player);

                int sec = Convert.ToInt32(rnd.Next(minsec, maxsec) - jobinfo[0] * 2);
                if (upgrades.HasSprinkler) sec = (int)(sec * 0.5f);

                NAPI.Task.Run(() => { player.SetData($"regenplant{colID}", sec); UpdateCheckpointState(colShape, player); }, 5000);
            }
            catch (Exception e)
            {
                Log.Write(e.ToString(), nLog.Type.Error);
            }
        }
        #endregion

        #region Таймер обновления
        private static void UpdateCheckpointState(int colShape, ExtPlayer player)
        {
            var colID = colShape;
            if (player.HasData($"regenplant{colID}"))
            {
                Timers.Start($"{player.Name}farmer{colID}", 5000, () =>
                {
                    if (player.HasData($"regenplant{colID}"))
                        player.SetData($"regenplant{colID}", player.GetData<int>($"regenplant{colID}") - 5);

                    if (player.GetData<int>($"regenplant{colID}") < 1)
                    {
                        var upgrades = PlayerUpgrades.ContainsKey(player.GetCharacterData().UUID) ? PlayerUpgrades[player.GetCharacterData().UUID] : new FarmerUpgrades();

                        if (!player.GetData<bool>($"seedplant{colID}"))
                        {
                            player.ResetData($"regenplant{colID}");
                            Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Плантация готова для посадки", 2000);
                            Trigger.ClientEvent(player, "createPlant", Convert.ToInt32($"10{colID}"), "Плантация", 1, Checkpoints[colID], 1, 0, 255, 0, 0);
                        }
                        else
                        {
                            player.ResetData($"regenplant{colID}");
                            player.SetData($"seedplant{colID}", true);
                            Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Соберите урожай", 2000);
                            Trigger.ClientEvent(player, "createPlant", Convert.ToInt32($"10{colID}"), "Плантация", 1, Checkpoints[colID], 1, 0, 0, 255, 0);
                        }
                        Timers.Stop($"{player.Name}farmer{colID}");
                    }
                });
            }
        }
        #endregion

        #region Анимация
        private static void PlayFarmerAnimation(ExtPlayer player)
        {
            Main.OnAntiAnim(player);
            player.PlayAnimation("amb@world_human_gardener_plant@male@enter", "enter", 39);
            NAPI.Task.Run(() =>
            {
                player.PlayAnimation("amb@world_human_gardener_plant@male@base", "base", 39);
                NAPI.Task.Run(() =>
                {
                    player.PlayAnimation("amb@world_human_gardener_plant@male@exit", "exit", 39);
                    NAPI.Task.Run(() =>
                    {
                        player.StopAnimation();
                        Main.OffAntiAnim(player);
                    }, 6000);
                }, 3000);
            }, 3000);
        }
        #endregion

        #region Загрузка/Сохранение уровня
        public static void LoadLvl(ExtPlayer player, string workname)
        {
            try
            {
                if (player.HasData($"job_{workname}")) return;

                var characterData = player.GetCharacterData();
                var result = MySQL.QueryRead($"SELECT * FROM `{workname}` WHERE uuid={characterData.UUID}");

                int lvl = 1, exp = 0, allpoints = 0;
                if (result == null || result.Rows.Count == 0)
                {
                    MySQL.Query($"INSERT INTO `{workname}`(`uuid`, `level`, `exp`, `allpoints`) VALUES({characterData.UUID}, {lvl}, {exp}, {allpoints})");
                }
                else
                {
                    foreach (DataRow row in result.Rows)
                    {
                        lvl = Convert.ToInt32(row["level"]);
                        exp = Convert.ToInt32(row["exp"]);
                        allpoints = Convert.ToInt32(row["allpoints"]);
                    }
                }
                player.SetData($"job_{workname}", new int[] { lvl, exp, allpoints });
            }
            catch (Exception e)
            {
                Log.Write(e.ToString(), nLog.Type.Error);
            }
        }

        public static void SaveLvl(ExtPlayer player, string workname)
        {
            try
            {
                int[] data = player.GetData<int[]>("job_farmer");
                if (data == null) return;

                var characterData = player.GetCharacterData();
                var result = MySQL.QueryRead($"SELECT * FROM `{workname}` WHERE uuid={characterData.UUID}");

                if (result == null || result.Rows.Count == 0)
                {
                    MySQL.Query($"INSERT INTO `{workname}`(`uuid`, `level`, `exp`, `allpoints`) VALUES({characterData.UUID}, {data[0]}, {data[1]}, {data[2]})");
                }
                else
                {
                    MySQL.Query($"UPDATE `{workname}` SET `level`={data[0]}, `exp`={data[1]}, `allpoints`={data[2]} WHERE uuid={characterData.UUID}");
                }
            }
            catch (Exception e)
            {
                Log.Write(e.ToString(), nLog.Type.Error);
            }
        }
        #endregion

        #region Загрузка/Сохранение улучшений
        public static void LoadUpgrades(ExtPlayer player)
        {
            var characterData = player.GetCharacterData();
            var result = MySQL.QueryRead($"SELECT * FROM `farmer_upgrades` WHERE uuid={characterData.UUID}");

            var upgrades = new FarmerUpgrades();

            if (result != null && result.Rows.Count > 0)
            {
                foreach (DataRow row in result.Rows)
                {
                    upgrades.HasSprinkler = Convert.ToBoolean(row["sprinkler"]);
                    upgrades.HasWheelbarrow = Convert.ToBoolean(row["wheelbarrow"]);
                    upgrades.Fertilizer = Convert.ToInt32(row["fertilizer"]);
                    upgrades.HasWorker = Convert.ToBoolean(row["worker"]);
                }
            }
            else
            {
                MySQL.Query($"INSERT INTO `farmer_upgrades`(`uuid`, `sprinkler`, `wheelbarrow`, `fertilizer`, `worker`) VALUES({characterData.UUID}, 0, 0, 0, 0)");
            }

            PlayerUpgrades[characterData.UUID] = upgrades;
        }

        public static void SaveUpgrades(ExtPlayer player)
        {
            var characterData = player.GetCharacterData();
            if (!PlayerUpgrades.ContainsKey(characterData.UUID)) return;

            var u = PlayerUpgrades[characterData.UUID];
            MySQL.Query($"UPDATE `farmer_upgrades` SET `sprinkler`={(u.HasSprinkler ? 1 : 0)}, `wheelbarrow`={(u.HasWheelbarrow ? 1 : 0)}, `fertilizer`={u.Fertilizer}, `worker`={(u.HasWorker ? 1 : 0)} WHERE uuid={characterData.UUID}");
        }
        #endregion

        #region Одежда
        private static void SetFarmerClothes(ExtPlayer player)
        {
            player.SetClothes(3, 64, 0);
            player.SetClothes(4, 36, 0);
            player.SetClothes(6, 66, 5);
            player.SetClothes(11, 117, 0);
        }
        #endregion

        #region Чекпоинты
        private static List<Vector3> Checkpoints = new List<Vector3>()
        {
            new Vector3(2047.1312, 4965.395, 40),
            new Vector3(2054.8706, 4957.64, 40),
            new Vector3(2062.3125, 4950.1406, 40),
            new Vector3(2057.7434, 4946.0527, 40),
            new Vector3(2050.4434, 4953.4824, 40),
            new Vector3(2042.7539, 4961.0415, 40),
            new Vector3(2038.4438, 4956.749, 40),
            new Vector3(2046.0493, 4949.237, 40),
            new Vector3(2053.2903, 4941.929, 40),
            new Vector3(2049.039, 4937.861, 40),
            new Vector3(2041.7054, 4945.1733, 40),
            new Vector3(2034.3198, 4952.462, 40),
            new Vector3(2030.4073, 4948.6665, 40),
            new Vector3(2037.5225, 4941.039, 40),
            new Vector3(2044.624, 4933.791, 40),
        };
        #endregion

        #region Наполнение лейки
        [Interaction(ColShapeEnums.FillWateringCan)]
        public static void FillWateringCan(ExtPlayer player)
        {
            try
            {
                var characterData = player.GetCharacterData();
                if (characterData == null) return;

                var wateringCan = Chars.Repository.isItem(player, "inventory", ItemId.WateringCan);
                if (wateringCan == null)
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет лейки", 3000);
                    return;
                }

                if (player.HasData("WATERING_CAN_FULL"))
                {
                    Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Лейка уже наполнена", 3000);
                    return;
                }

                player.PlayAnimation("amb@world_human_bum_wash@male@low@idle_a", "idle_a", 39);
                NAPI.Task.Run(() => player.StopAnimation(), 5000);

                player.SetData("WATERING_CAN_FULL", true);

                Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы наполнили лейку водой", 3000);
                Sounds.PlayPlayer3d(player, "cloud/sound/farmer/watering.ogg", new SoundData { volume = 0.5 });
            }
            catch (Exception e)
            {
                Log.Write($"FillWateringCan Error: {e.Message}");
            }
        }
        #endregion

        #region Покупка инструментов и улучшений
        [RemoteEvent("buyFarmerTool")]
        public static void BuyFarmerTool(ExtPlayer player, string toolType)
        {
            try
            {
                var characterData = player.GetCharacterData();
                if (characterData == null) return;

                ItemId item;
                int price = 0;
                string name = "";

                switch (toolType)
                {
                    case "wateringcan":
                        item = ItemId.WateringCan;
                        price = 800;
                        name = "Лейку";
                        break;
                    case "pruningshears":
                        item = ItemId.PruningShears;
                        price = 1200;
                        name = "Секатор";
                        break;
                    case "shovel":
                        item = ItemId.Shovel;
                        price = 1500;
                        name = "Лопату";
                        break;
                    default:
                        Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неизвестный инструмент", 3000);
                        return;
                }

                if (Chars.Repository.isItem(player, "inventory", item) != null)
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"У вас уже есть {name}", 3000);
                    return;
                }

                if (characterData.Money < price)
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно денег", 3000);
                    return;
                }

                if (!MoneySystem.Wallet.Change(player, -price))
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка при оплате", 3000);
                    return;
                }

                Chars.Repository.AddNewItem(player, $"char_{characterData.UUID}", "inventory", item, 1);
                Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы купили {name} за ${price}", 3000);
            }
            catch (Exception e)
            {
                Log.Write($"BuyFarmerTool Error: {e.Message}");
            }
        }

        [RemoteEvent("buyFarmerUpgrade")]
        public static void BuyFarmerUpgrade(ExtPlayer player, string upgradeType)
        {
            try
            {
                var characterData = player.GetCharacterData();
                if (characterData == null) return;

                var upgrades = PlayerUpgrades.ContainsKey(characterData.UUID)
                    ? PlayerUpgrades[characterData.UUID]
                    : new FarmerUpgrades();

                int price = 0;
                bool canBuy = true;
                int requiredLevel = 0;

                switch (upgradeType)
                {
                    case "sprinkler":
                        requiredLevel = 3;
                        if (upgrades.HasSprinkler) canBuy = false;
                        else { price = 5000; upgrades.HasSprinkler = true; }
                        break;
                    case "wheelbarrow":
                        requiredLevel = 2;
                        if (upgrades.HasWheelbarrow) canBuy = false;
                        else { price = 3000; upgrades.HasWheelbarrow = true; }
                        break;
                    case "fertilizer":
                        requiredLevel = 4;
                        if (upgrades.Fertilizer >= 10) canBuy = false;
                        else { price = 500; upgrades.Fertilizer++; }
                        break;
                    case "worker":
                        requiredLevel = 5;
                        if (upgrades.HasWorker) canBuy = false;
                        else { price = 8000; upgrades.HasWorker = true; }
                        break;
                    default:
                        Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Неизвестное улучшение", 3000);
                        return;
                }

                if (!canBuy)
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Вы уже купили это улучшение", 3000);
                    return;
                }

                // ✅ Исправлено: получаем уровень из player.GetData, а не из characterData.JobInfo
                int[] jobInfo = player.GetData<int[]>("job_farmer");
                int playerLevel = jobInfo != null ? jobInfo[0] : 1;

                if (playerLevel < requiredLevel)
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Доступно с уровня {requiredLevel}", 3000);
                    return;
                }

                if (characterData.Money < price)
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недостаточно денег", 3000);
                    return;
                }

                if (!MoneySystem.Wallet.Change(player, -price))
                {
                    Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка при оплате", 3000);
                    return;
                }

                PlayerUpgrades[characterData.UUID] = upgrades;
                SaveUpgrades(player);

                Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Вы купили улучшение за ${price}", 3000);
            }
            catch (Exception e)
            {
                Log.Write($"BuyFarmerUpgrade Error: {e.Message}");
            }
        }
        #endregion

        #region Вспомогательные
        public static int GetTotalSeedCount(ExtPlayer player)
        {
            int total = 0;
            foreach (var seed in ValidSeeds)
            {
                var item = Chars.Repository.isItem(player, "inventory", seed);
                if (item != null) total += item.Item.Count;
            }
            return total;
        }
        #endregion
    }
}