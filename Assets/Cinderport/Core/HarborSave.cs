using System;
using UnityEngine;

namespace Cinderport
{
    [Serializable]
    internal sealed class HarborSave
    {
        internal const string Slot = "Cinderport.save.v1";
        public int version;
        public HarborProgress quest;
        public HeroGrowth growth;
        public SupplyPack bag;
        public ArmoryData armory;
        public float mana;
        public int energy;
        public string scene, checkpoint;
        public Vector2 position;
        public int gold, life, maxLife, stamina, slot;
        public int previousSlot = -1;
        public float attack, defense, cooldown;
        public bool openPath, useSpawn;
        public string[] defeated;
        public float[] remaining;

        public void Write(string slot)
        {
            version = 10;
            string old = PlayerPrefs.GetString(slot);
            if (Decode(old) != null) PlayerPrefs.SetString(slot + ".previous", old);
            PlayerPrefs.SetString(slot, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static HarborSave Read(string slot) =>
            Decode(PlayerPrefs.GetString(slot)) ?? Decode(PlayerPrefs.GetString(slot + ".previous"));

        static HarborSave Decode(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var data = JsonUtility.FromJson<HarborSave>(json);
                if (data == null) return null;
                data.scene = HarborPlaces.Name(data.scene);
                data.checkpoint = HarborPlaces.Name(data.checkpoint);
                if (data.version == 1)
                {
                    data.growth = new HeroGrowth();
                    data.mana = data.growth.MaxMana;
                    data.energy = data.stamina;
                    data.version = 2;
                }
                if (data.version == 2 && data.quest != null)
                {
                    // A player who already reached a guardian can keep taking that gate.
                    data.quest.signals = data.quest.stage >= HarborProgress.Shrine ? 15 :
                        data.quest.stage == HarborProgress.Kiln ? 3 : 0;
                    data.bag = new SupplyPack();
                    // Old harbor coordinates may now be inside a house.
                    if (data.scene == HarborWorld.Names[0]) data.useSpawn = true;
                    data.version = 3;
                }
                if (data.version == 3)
                {
                    // New fields on SupplyPack and HarborProgress default safely to 0.
                    data.version = 4;
                }
                if (data.version == 4)
                {
                    data.armory = ArmoryData.Create(data.quest != null && !data.quest.journey);
                    data.armory.loadout = new[] { 0, 1, 2, 3, 4 };
                    if (data.quest != null) data.armory.SyncProgress(data.quest);
                    data.version = 5;
                }
                // Convert the old three-pip pool once, including permanent rewards.
                if (data.version == 5 && data.growth != null && data.growth.Valid)
                {
                    int old = data.stamina;
                    int ranks = data.growth.Rank(HeroGrowth.Stat.Stamina);
                    if (old <= ranks || old > 100 || data.energy < 0 || data.energy > old) return null;
                    data.stamina = Math.Min(HeroGrowth.MaxBaseStamina, HeroGrowth.StartStamina +
                        Math.Max(0, old - ranks - 3) * HeroGrowth.StaminaPerRank) + data.growth.StaminaBonus;
                    data.energy = Mathf.RoundToInt((float)data.energy * data.stamina / old);
                    if (data.bag != null) data.bag.forgeStock = new int[HarborArmory.MaterialCount];
                    data.version = 6;
                }
                if (data.version == 6 && data.quest != null && data.growth != null && data.growth.Valid)
                {
                    if(!data.quest.ImportOldSkills(data.growth.Level)) return null;
                    data.version=7;
                }
                if(data.version==7 && data.quest!=null)
                {
                    if(!data.quest.ImportShortTales()) return null;
                    data.version=8;
                }
                if (data.version == 8 && data.armory != null)
                {
                    if (!data.armory.ImportFiveSlots(ref data.slot, ref data.previousSlot)) return null;
                    data.version = 9;
                }
                if (data.version == 9 && data.armory != null)
                {
                    // Append a refinement rank without granting the physical drop. Very old
                    // saves converted above already have a current-size armory.
                    if (data.armory.refine != null && data.armory.refine.Length == HarborArmory.Oathblade)
                        Array.Resize(ref data.armory.refine, HarborArmory.WeaponCount);
                    data.version = 10;
                }
                if (data.version == 10 && data.quest != null && data.quest.Valid &&
                    data.growth != null && data.growth.Valid && data.bag != null && data.bag.Valid &&
                    data.armory != null && data.armory.Valid &&
                    data.mana >= 0 && data.mana <= data.growth.MaxMana &&
                    data.energy >= 0 && data.energy <= data.stamina &&
                    data.maxLife > data.growth.HealthBonus && data.stamina > data.growth.StaminaBonus &&
                    !string.IsNullOrEmpty(data.scene) && data.scene != "Main Menu" &&
                    data.quest.InTraining == (data.scene == HarborPlaces.Beginning) &&
                    data.gold >= 0 && data.maxLife > 0 && data.life > 0 && data.life <= data.maxLife &&
                    data.stamina - data.growth.StaminaBonus >= HeroGrowth.StartStamina &&
                    data.stamina - data.growth.StaminaBonus <= HeroGrowth.MaxBaseStamina && data.slot >= 0 && data.slot < ActiveInventory.SlotCount &&
                    Mathf.Abs(data.position.x) < 10000 && Mathf.Abs(data.position.y) < 10000 &&
                    data.defense >= .1f && data.defense <= 1 && data.attack >= 0 && data.cooldown >= 0)
                    return data;
            }
            catch (ArgumentException) { /* Truncated data. Try the previous save. */ }
            return null;
        }
    }
}
