using System;
using UnityEngine;

namespace BrewAndBullets
{
    public enum DistrictOwner { Neutral, Player, Rival }
    public enum Tactic { Assault, Influence, Rally }
    public enum ResourceKind { Money, Beer, Ammo }

    [Serializable]
    public sealed class CampaignState
    {
        public int saveVersion = 2;
        public int money = 120;
        public int beer = 45;
        public int ammo = 40;
        public int reputation;
        public int heat;
        public int level = 1;
        public int experience;
        public int day = 1;
        public int marketLevel = 1;
        public int breweryLevel = 1;
        public int armoryLevel = 1;
        public int missionIndex;
        public int victories;
        public int tutorialStep;
        public int[] districtOwners = new int[9];
        public int[] districtDefense = new int[9];
        public int[] districtStars = new int[9];
        public long lastSaveUtcTicks;

        public CampaignState()
        {
            int[] rivals = { 0, 2, 6, 8 };
            foreach (int rival in rivals) districtOwners[rival] = (int)DistrictOwner.Rival;
            districtOwners[4] = (int)DistrictOwner.Player;
            for (int i = 0; i < districtDefense.Length; i++) districtDefense[i] = i == 4 ? 2 : 1;
        }

        public int OwnedCount
        {
            get
            {
                int result = 0;
                for (int i = 0; i < districtOwners.Length; i++)
                    if ((DistrictOwner)districtOwners[i] == DistrictOwner.Player) result++;
                return result;
            }
        }

        public DistrictOwner OwnerAt(int index) => (DistrictOwner)districtOwners[index];
        public int UpgradeCost(int buildingLevel) => 90 + buildingLevel * buildingLevel * 55;
        public int ExperienceToNextLevel => 80 + level * 45;

        public bool TrySpend(int moneyCost, int beerCost, int ammoCost)
        {
            if (money < moneyCost || beer < beerCost || ammo < ammoCost) return false;
            money -= moneyCost;
            beer -= beerCost;
            ammo -= ammoCost;
            return true;
        }

        public void EnsureValid()
        {
            if (districtOwners == null || districtOwners.Length != 9) districtOwners = new int[9];
            if (districtDefense == null || districtDefense.Length != 9) districtDefense = new int[9];
            if (districtStars == null || districtStars.Length != 9) districtStars = new int[9];
            for (int i = 0; i < 9; i++) districtDefense[i] = Mathf.Clamp(districtDefense[i], 1, 5);
            level = Mathf.Max(1, level);
            day = Mathf.Max(1, day);
            saveVersion = 2;
        }
    }

    public sealed class DistrictDefinition
    {
        public readonly string Name;
        public readonly string Trait;
        public readonly string Reward;
        public readonly ResourceKind Production;
        public readonly int BasePower;

        public DistrictDefinition(string name, string trait, string reward, ResourceKind production, int basePower)
        {
            Name = name;
            Trait = trait;
            Reward = reward;
            Production = production;
            BasePower = basePower;
        }
    }

    public struct EncounterPreview
    {
        public Tactic Tactic;
        public string Title;
        public string Description;
        public int MoneyCost;
        public int BeerCost;
        public int AmmoCost;
        public int SuccessPercent;
        public bool CanAfford;
    }

    public struct EncounterResult
    {
        public bool Attempted;
        public bool Success;
        public string Message;
    }

    public static class GameBalance
    {
        public static readonly DistrictDefinition[] Districts =
        {
            new DistrictDefinition("OLD PORT", "Smuggler routes make raids cheaper.", "+1 ammo production", ResourceKind.Ammo, 2),
            new DistrictDefinition("FOUNDRY", "Heavy industry strengthens every defense.", "+1 ammo production", ResourceKind.Ammo, 2),
            new DistrictDefinition("RAIL YARD", "Fast logistics improve all income.", "+1 money production", ResourceKind.Money, 3),
            new DistrictDefinition("MARKET", "Information and coin change hands here.", "+2 money production", ResourceKind.Money, 2),
            new DistrictDefinition("HEADQUARTERS", "Your last line of defense.", "Empire command", ResourceKind.Money, 4),
            new DistrictDefinition("BREWERY", "Good beer can turn a crowd into an army.", "+2 beer production", ResourceKind.Beer, 3),
            new DistrictDefinition("DOCKS", "A risky gateway to outside suppliers.", "+1 mixed production", ResourceKind.Money, 3),
            new DistrictDefinition("WAREHOUSE", "Stockpiles soften resource losses.", "+1 beer production", ResourceKind.Beer, 2),
            new DistrictDefinition("ARMORY", "The rival fortress. Expect a real fight.", "+2 ammo production", ResourceKind.Ammo, 5)
        };

        public static EncounterPreview Preview(CampaignState state, int districtIndex, Tactic tactic)
        {
            int defense = state.districtDefense[districtIndex] + Districts[districtIndex].BasePower - 1;
            EncounterPreview preview = new EncounterPreview { Tactic = tactic };
            switch (tactic)
            {
                case Tactic.Assault:
                    preview.Title = "DIRECT ASSAULT";
                    preview.Description = "Fast and violent. Failure raises heat sharply.";
                    preview.AmmoCost = 8 + defense * 4;
                    preview.SuccessPercent = Mathf.Clamp(70 + state.armoryLevel * 7 - defense * 5, 40, 95);
                    break;
                case Tactic.Influence:
                    preview.Title = "BUY INFLUENCE";
                    preview.Description = "Expensive, quiet, and reliable.";
                    preview.MoneyCost = 35 + defense * 18;
                    preview.SuccessPercent = Mathf.Clamp(88 + state.marketLevel * 3 - defense * 2, 70, 100);
                    break;
                default:
                    preview.Title = "RALLY THE LOCALS";
                    preview.Description = "Spend beer to win loyalty and reputation.";
                    preview.BeerCost = 12 + defense * 5;
                    preview.SuccessPercent = Mathf.Clamp(62 + state.breweryLevel * 8 + state.reputation / 10 - defense * 4, 35, 95);
                    break;
            }
            preview.CanAfford = state.money >= preview.MoneyCost && state.beer >= preview.BeerCost && state.ammo >= preview.AmmoCost;
            return preview;
        }

        public static EncounterResult Resolve(CampaignState state, int districtIndex, Tactic tactic)
        {
            EncounterPreview preview = Preview(state, districtIndex, tactic);
            if (!preview.CanAfford)
                return new EncounterResult { Message = "You cannot afford that plan." };

            state.TrySpend(preview.MoneyCost, preview.BeerCost, preview.AmmoCost);
            bool success = UnityEngine.Random.Range(1, 101) <= preview.SuccessPercent;
            if (!success)
            {
                state.heat = Mathf.Clamp(state.heat + (tactic == Tactic.Assault ? 18 : 8), 0, 100);
                return new EncounterResult { Attempted = true, Message = "The operation failed. The rivals are now watching you." };
            }

            state.districtOwners[districtIndex] = (int)DistrictOwner.Player;
            state.districtStars[districtIndex] = Mathf.Max(1, state.districtStars[districtIndex]);
            state.experience += 25 + Districts[districtIndex].BasePower * 5;
            if (tactic == Tactic.Rally) state.reputation += 8;
            if (tactic == Tactic.Influence) state.heat = Mathf.Max(0, state.heat - 6);
            if (tactic == Tactic.Assault) state.heat = Mathf.Clamp(state.heat + 12, 0, 100);
            LevelUpIfReady(state);
            return new EncounterResult { Attempted = true, Success = true, Message = Districts[districtIndex].Name + " is yours. " + Districts[districtIndex].Reward + "." };
        }

        public static void LevelUpIfReady(CampaignState state)
        {
            while (state.experience >= state.ExperienceToNextLevel)
            {
                int threshold = state.ExperienceToNextLevel;
                state.experience -= threshold;
                state.level++;
                state.money += 60;
                state.beer += 20;
                state.ammo += 20;
            }
        }

        public static string MissionTitle(CampaignState state)
        {
            switch (state.missionIndex)
            {
                case 0: return "FIRST POUR: Control 3 districts";
                case 1: return "GOLDEN ROUTE: Capture the Market";
                case 2: return "CITY PRESSURE: Reach 40 reputation";
                default: return "LAST CALL: Control the entire city";
            }
        }

        public static bool MissionComplete(CampaignState state)
        {
            switch (state.missionIndex)
            {
                case 0: return state.OwnedCount >= 3;
                case 1: return state.OwnerAt(3) == DistrictOwner.Player;
                case 2: return state.reputation >= 40;
                default: return state.OwnedCount >= 9;
            }
        }
    }

    public static class CampaignSave
    {
        private const string CurrentKey = "brew_bullets_campaign_v2";
        private const string LegacyKey = "brew_bullets_campaign_v1";

        [Serializable]
        private sealed class LegacyState
        {
            public int money = 100;
            public int beer = 30;
            public int ammo = 30;
            public int marketLevel = 1;
            public int breweryLevel = 1;
            public int armoryLevel = 1;
            public int[] districts = Array.Empty<int>();
        }

        public static CampaignState Load()
        {
            CampaignState state;
            string json = PlayerPrefs.GetString(CurrentKey, string.Empty);
            if (!string.IsNullOrEmpty(json)) state = JsonUtility.FromJson<CampaignState>(json);
            else state = MigrateLegacy();
            if (state == null) state = new CampaignState();
            state.EnsureValid();
            GrantOfflineIncome(state);
            return state;
        }

        private static CampaignState MigrateLegacy()
        {
            string json = PlayerPrefs.GetString(LegacyKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return new CampaignState();
            LegacyState legacy = JsonUtility.FromJson<LegacyState>(json);
            CampaignState state = new CampaignState
            {
                money = legacy.money,
                beer = legacy.beer,
                ammo = legacy.ammo,
                marketLevel = legacy.marketLevel,
                breweryLevel = legacy.breweryLevel,
                armoryLevel = legacy.armoryLevel
            };
            if (legacy.districts != null && legacy.districts.Length == 9)
                Array.Copy(legacy.districts, state.districtOwners, 9);
            return state;
        }

        private static void GrantOfflineIncome(CampaignState state)
        {
            if (state.lastSaveUtcTicks <= 0) return;
            double seconds = (DateTime.UtcNow - new DateTime(state.lastSaveUtcTicks, DateTimeKind.Utc)).TotalSeconds;
            int cycles = Mathf.Clamp((int)(seconds / 20d), 0, 360);
            if (cycles <= 0) return;
            state.money += cycles * Mathf.Max(1, state.marketLevel + state.OwnedCount / 3);
            state.beer += cycles * Mathf.Max(1, state.breweryLevel / 2);
            state.ammo += cycles * Mathf.Max(1, state.armoryLevel / 2);
        }

        public static void Save(CampaignState state)
        {
            state.lastSaveUtcTicks = DateTime.UtcNow.Ticks;
            PlayerPrefs.SetString(CurrentKey, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }
    }
}
