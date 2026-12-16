using Cinderport;
using UnityEngine;

public class Stamina : Singleton<Stamina>
{
    public const int RollCost = 28, HealCost = 24;
    int capacity = HeroGrowth.StartStamina;
    float energy, recoverAt;
    bool recovering;
    int Bonus => HarborGame.Instance ? HarborGame.Instance.Growth.StaminaBonus : 0;
    public int CurrentStamina => Mathf.FloorToInt(energy);
    public int MaxStamina => capacity + Bonus;

    protected override void Awake()
    {
        base.Awake();
        ResetStamina();
    }

    void Update()
    {
        if (energy < MaxStamina && Time.time >= recoverAt && !HarborGame.Blocked &&
            !(HeroDefense.Instance && HeroDefense.Instance.Guarding))
        {
            if (!recovering && Time.deltaTime > 0)
            {
                HarborParty.Passive(HarborCompanions.Kael);
                recovering = true;
            }
            var game = HarborGame.Instance;
            float bonus = game ? game.Progress.ExtraEnergyRegen : 0;
            energy = Mathf.Min(MaxStamina, energy + (34f + bonus) * Time.deltaTime);
        }
        else if (!HarborGame.Blocked) recovering = false;
    }

    // Spending the last visible point also breaks the guard, even during fractional regen.
    internal bool Brace(int damage)
    {
        int cost = HeroGrowth.GuardDrain(damage);
        if (CurrentStamina > cost) return Spend(cost);
        energy = 0;
        recoverAt = Time.time + .8f;
        return false;
    }

    public bool Spend(int cost)
    {
        if (cost <= 0 || energy < cost) return false;
        energy -= cost;
        recoverAt = Time.time + (CurrentStamina == 0 ? .85f : .55f);
        return true;
    }

    public void RefreshStamina(int amount = 24)
    {
        energy = Mathf.Min(MaxStamina, energy + Mathf.Max(0, amount));
    }

    public void ResetStamina()
    {
        energy = MaxStamina;
        recoverAt = 0;
    }

    public void Restore(int maximum, int current)
    {
        capacity = Mathf.Clamp(maximum - Bonus, HeroGrowth.StartStamina, HeroGrowth.MaxBaseStamina);
        energy = Mathf.Clamp(current, 0, MaxStamina);
        recoverAt = 0;
    }

    // Existing charms and boss rewards are authored in legacy stamina ranks.
    public void IncreaseMaxStamina(int amount)
    {
        if (amount <= 0) return;
        capacity = Mathf.Min(HeroGrowth.MaxBaseStamina, capacity + amount * HeroGrowth.StaminaPerRank);
        ResetStamina();
    }
}
