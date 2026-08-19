using UnityEngine;

namespace BrewAndBullets
{
    public sealed class BrewBulletsGame : MonoBehaviour
    {
        public CampaignState State { get; private set; }
        public BrewBulletsUI UI { get; private set; }
        public GameFeedback Feedback { get; private set; }

        private float productionClock;
        private float raidClock = 55f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartGame()
        {
            if (FindAnyObjectByType<BrewBulletsGame>() == null)
                new GameObject("Brew & Bullets 1.1").AddComponent<BrewBulletsGame>();
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            State = CampaignSave.Load();
            Feedback = gameObject.AddComponent<GameFeedback>();
            UI = gameObject.AddComponent<BrewBulletsUI>();
            UI.Initialize(this);
        }

        private void Update()
        {
            productionClock += Time.unscaledDeltaTime;
            raidClock -= Time.unscaledDeltaTime;
            if (productionClock >= 5f)
            {
                productionClock -= 5f;
                ProduceResources();
            }
            if (raidClock <= 0f)
            {
                raidClock = Mathf.Lerp(70f, 42f, State.heat / 100f);
                ResolveRivalMove();
            }
        }

        private void ProduceResources()
        {
            int money = State.marketLevel;
            int beer = State.breweryLevel;
            int ammo = State.armoryLevel;
            for (int i = 0; i < 9; i++)
            {
                if (State.OwnerAt(i) != DistrictOwner.Player || i == 4) continue;
                switch (GameBalance.Districts[i].Production)
                {
                    case ResourceKind.Money: money++; break;
                    case ResourceKind.Beer: beer++; break;
                    case ResourceKind.Ammo: ammo++; break;
                }
            }
            State.money += money;
            State.beer += beer;
            State.ammo += ammo;
            State.heat = Mathf.Max(0, State.heat - 1);
            UI.Refresh();
        }

        public void SelectDistrict(int index)
        {
            if (State.OwnerAt(index) == DistrictOwner.Player)
            {
                UI.ShowToast(GameBalance.Districts[index].Name + " is secure. " + GameBalance.Districts[index].Reward + ".");
                Feedback.PlayClick();
                return;
            }
            UI.ShowEncounter(index);
            Feedback.PlayClick();
        }

        public void ExecuteTactic(int districtIndex, Tactic tactic)
        {
            EncounterResult result = GameBalance.Resolve(State, districtIndex, tactic);
            if (!result.Attempted)
            {
                UI.ShowToast(result.Message);
                Feedback.PlayDenied();
                return;
            }
            if (result.Success)
            {
                Feedback.PlayVictory();
                Feedback.Vibrate();
                UI.CloseModal();
                MaybeTriggerEvent();
            }
            else Feedback.PlayDenied();
            UI.ShowToast(result.Message);
            SaveAndRefresh();
        }

        public void Upgrade(string building)
        {
            int buildingLevel = building == "Market" ? State.marketLevel : building == "Brewery" ? State.breweryLevel : State.armoryLevel;
            int cost = State.UpgradeCost(buildingLevel);
            if (!State.TrySpend(cost, 0, 0))
            {
                UI.ShowToast("You need $" + cost + " to upgrade.");
                Feedback.PlayDenied();
                return;
            }
            if (building == "Market") State.marketLevel++;
            else if (building == "Brewery") State.breweryLevel++;
            else State.armoryLevel++;
            Feedback.PlayVictory();
            UI.ShowToast(building + " upgraded. Production and tactics improved.");
            SaveAndRefresh();
            UI.ShowUpgrades();
        }

        public void ClaimMission()
        {
            if (!GameBalance.MissionComplete(State))
            {
                UI.ShowToast("Mission objective is not complete yet.");
                return;
            }
            State.money += 100 + State.missionIndex * 40;
            State.beer += 25;
            State.ammo += 25;
            State.reputation += 10;
            bool campaignWon = State.missionIndex >= 3;
            if (campaignWon) BeginNewCampaign();
            else State.missionIndex++;
            Feedback.PlayVictory();
            UI.ShowToast(campaignWon ? "City captured. A stronger rival campaign has begun." : "Mission complete. The city knows your name.");
            SaveAndRefresh();
        }

        private void BeginNewCampaign()
        {
            State.victories++;
            State.missionIndex = 0;
            State.day++;
            State.heat = 10 + Mathf.Min(30, State.victories * 3);
            for (int i = 0; i < 9; i++)
            {
                State.districtOwners[i] = (int)(i == 4 ? DistrictOwner.Player : (i % 2 == 0 ? DistrictOwner.Rival : DistrictOwner.Neutral));
                State.districtDefense[i] = Mathf.Clamp(1 + State.victories / 2 + (i == 8 ? 1 : 0), 1, 5);
                State.districtStars[i] = 0;
            }
            State.districtStars[4] = 1;
        }

        public void EndDay()
        {
            State.day++;
            State.heat = Mathf.Max(0, State.heat - 12);
            State.money += 8 * State.OwnedCount;
            ResolveRivalMove();
            SaveAndRefresh();
        }

        private void ResolveRivalMove()
        {
            if (State.OwnedCount <= 1)
            {
                UI.ShowToast("Rivals circle the headquarters, but cannot break it.");
                return;
            }
            int attackCost = 5 + State.OwnedCount * 2 + State.heat / 10;
            if (State.ammo >= attackCost)
            {
                State.ammo -= attackCost;
                UI.ShowToast("Rival raid repelled. -" + attackCost + " ammunition.");
                Feedback.PlayRaid();
                SaveAndRefresh();
                return;
            }
            for (int offset = 0; offset < 9; offset++)
            {
                int index = (State.day + offset) % 9;
                if (index == 4 || State.OwnerAt(index) != DistrictOwner.Player) continue;
                State.districtOwners[index] = (int)DistrictOwner.Rival;
                State.districtDefense[index] = Mathf.Min(5, State.districtDefense[index] + 1);
                UI.ShowToast("Rivals reclaimed " + GameBalance.Districts[index].Name + ". Retake it before they fortify.");
                Feedback.PlayRaid();
                Feedback.Vibrate();
                SaveAndRefresh();
                return;
            }
        }

        private void MaybeTriggerEvent()
        {
            if (Random.value > 0.38f) return;
            int eventIndex = Random.Range(0, 3);
            if (eventIndex == 0)
            {
                State.money += 50;
                UI.ShowEvent("HIDDEN LEDGER", "The district accountant changes sides. You recover $50 from a rival safe.");
            }
            else if (eventIndex == 1)
            {
                State.beer += 18;
                State.reputation += 5;
                UI.ShowEvent("STREET FESTIVAL", "A spontaneous celebration fills your kegs and raises your reputation.");
            }
            else
            {
                State.ammo += 16;
                State.heat += 5;
                UI.ShowEvent("UNMARKED CRATES", "Useful supplies arrive at the docks. Someone definitely noticed.");
            }
        }

        public void SaveAndRefresh()
        {
            CampaignSave.Save(State);
            UI.Refresh();
        }

        private void OnApplicationPause(bool paused) { if (paused) CampaignSave.Save(State); }
        private void OnApplicationQuit() { CampaignSave.Save(State); }
    }
}
