using System;
using UnityEngine;

namespace Cinderport
{
    [Serializable]
    internal sealed class HarborSave
    {
        const string Slot = "Cinderport.save.v1";
        const string Backup = Slot + ".previous";
        public int version;
        public HarborProgress quest;
        public HeroGrowth growth;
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

        public void Write()
        {
            version = 2;
            string old = PlayerPrefs.GetString(Slot);
            if (Decode(old) != null) PlayerPrefs.SetString(Backup, old);
            PlayerPrefs.SetString(Slot, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static HarborSave Read() =>
            Decode(PlayerPrefs.GetString(Slot)) ?? Decode(PlayerPrefs.GetString(Backup));

        static HarborSave Decode(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var data = JsonUtility.FromJson<HarborSave>(json);
                if (data == null) return null;
                if (data.version == 1)
                {
                    data.growth = new HeroGrowth();
                    data.mana = data.growth.MaxMana;
                    data.energy = data.stamina;
                    data.version = 2;
                }
                if (data.version == 2 && data.quest != null && data.quest.Valid &&
                    data.growth != null && data.growth.Valid &&
                    data.mana >= 0 && data.mana <= data.growth.MaxMana &&
                    data.energy >= 0 && data.energy <= data.stamina &&
                    data.maxLife > data.growth.HealthBonus && data.stamina > data.growth.StaminaBonus &&
                    !string.IsNullOrEmpty(data.scene) && data.scene != "Main Menu" &&
                    data.gold >= 0 && data.maxLife > 0 && data.life > 0 && data.life <= data.maxLife &&
                    data.stamina >= 1 && data.stamina <= 100 && data.slot >= 0 && data.slot < ActiveInventory.SlotCount &&
                    Mathf.Abs(data.position.x) < 10000 && Mathf.Abs(data.position.y) < 10000 &&
                    data.defense >= .1f && data.defense <= 1 && data.attack >= 0 && data.cooldown >= 0)
                    return data;
            }
            catch (ArgumentException) { /* Truncated data. Try the previous save. */ }
            return null;
        }
    }
}
