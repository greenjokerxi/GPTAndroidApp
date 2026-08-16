using System;
using UnityEngine;

namespace BrewAndBullets
{
    public enum DistrictOwner { Neutral, Player, Rival }

    [Serializable]
    public sealed class CampaignState
    {
        public int money = 100;
        public int beer = 30;
        public int ammo = 30;
        public int marketLevel = 1;
        public int breweryLevel = 1;
        public int armoryLevel = 1;
        public DistrictOwner[] districts = new DistrictOwner[9];
        public float raidCountdown = 35f;

        public CampaignState()
        {
            districts[4] = DistrictOwner.Player;
            districts[0] = DistrictOwner.Rival;
            districts[2] = DistrictOwner.Rival;
            districts[6] = DistrictOwner.Rival;
            districts[8] = DistrictOwner.Rival;
        }

        public int OwnedCount
        {
            get
            {
                int result = 0;
                foreach (DistrictOwner owner in districts)
                    if (owner == DistrictOwner.Player) result++;
                return result;
            }
        }

        public int UpgradeCost(int level) => 75 * level;

        public bool TrySpend(int moneyCost, int beerCost, int ammoCost)
        {
            if (money < moneyCost || beer < beerCost || ammo < ammoCost) return false;
            money -= moneyCost;
            beer -= beerCost;
            ammo -= ammoCost;
            return true;
        }
    }

    public sealed class BrewBulletsGame : MonoBehaviour
    {
        private const string SaveKey = "brew_bullets_campaign_v1";
        private CampaignState state;
        private float productionClock;
        private string message = "Capture the city. Keep the taps flowing.";
        private float messageUntil;
        private GUIStyle titleStyle;
        private GUIStyle resourceStyle;
        private GUIStyle buttonStyle;
        private GUIStyle labelStyle;
        private Texture2D panelTexture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartGame()
        {
            if (FindObjectOfType<BrewBulletsGame>() == null)
                new GameObject("Brew & Bullets").AddComponent<BrewBulletsGame>();
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            string saved = PlayerPrefs.GetString(SaveKey, string.Empty);
            state = string.IsNullOrEmpty(saved) ? new CampaignState() : JsonUtility.FromJson<CampaignState>(saved);
            if (state == null || state.districts == null || state.districts.Length != 9) state = new CampaignState();
        }

        private void Update()
        {
            productionClock += Time.deltaTime;
            state.raidCountdown -= Time.deltaTime;
            if (productionClock >= 1f)
            {
                productionClock -= 1f;
                int territoryBonus = Mathf.Max(0, state.OwnedCount - 1);
                state.money += state.marketLevel + territoryBonus;
                state.beer += state.breweryLevel + territoryBonus / 2;
                state.ammo += state.armoryLevel + territoryBonus / 2;
            }

            if (state.raidCountdown <= 0f)
            {
                ResolveRaid();
                state.raidCountdown = UnityEngine.Random.Range(30f, 46f);
                Save();
            }
        }

        private void ResolveRaid()
        {
            int defenseCost = 6 + state.OwnedCount * 2;
            if (state.ammo >= defenseCost)
            {
                state.ammo -= defenseCost;
                Notify("Raid repelled! -" + defenseCost + " ammunition");
                return;
            }

            for (int i = state.districts.Length - 1; i >= 0; i--)
            {
                if (i != 4 && state.districts[i] == DistrictOwner.Player)
                {
                    state.districts[i] = DistrictOwner.Rival;
                    Notify("A rival reclaimed a district. Stock more ammunition!");
                    return;
                }
            }
            Notify("The headquarters held, but the raid halted production.");
        }

        private void OnGUI()
        {
            EnsureStyles();
            float scale = Mathf.Min(Screen.width / 1080f, Screen.height / 1920f);
            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;

            GUI.DrawTexture(new Rect(0, 0, width, Screen.height / scale), panelTexture, ScaleMode.StretchToFill);
            GUI.Label(new Rect(50, 35, width - 100, 90), "BREW & BULLETS", titleStyle);
            GUI.Label(new Rect(50, 130, width - 100, 65), $"$ {state.money}     BEER {state.beer}     AMMO {state.ammo}", resourceStyle);
            GUI.Label(new Rect(50, 200, width - 100, 45), $"Territory {state.OwnedCount}/9    Next raid {Mathf.CeilToInt(state.raidCountdown)}s", labelStyle);

            DrawDistricts(width);
            DrawUpgrades(width);

            string status = Time.unscaledTime < messageUntil ? message : "Tap a district to capture it. Rival: 18 beer + 24 ammo. Neutral: 10 + 12.";
            GUI.Label(new Rect(55, 1610, width - 110, 115), status, labelStyle);

            if (GUI.Button(new Rect(55, 1740, 300, 85), "SAVE", buttonStyle)) { Save(); Notify("Campaign saved."); }
            if (GUI.Button(new Rect(width - 355, 1740, 300, 85), "NEW GAME", buttonStyle)) ResetCampaign();
            GUI.matrix = oldMatrix;
        }

        private void DrawDistricts(float width)
        {
            const float size = 260f;
            const float gap = 25f;
            float left = (width - (size * 3f + gap * 2f)) / 2f;
            string[] names = { "OLD PORT", "FOUNDRY", "RAIL YARD", "MARKET", "HQ", "BREWERY", "DOCKS", "WAREHOUSE", "ARMORY" };
            for (int i = 0; i < 9; i++)
            {
                int row = i / 3;
                int col = i % 3;
                Rect rect = new Rect(left + col * (size + gap), 300 + row * (size + gap), size, size);
                Color old = GUI.backgroundColor;
                GUI.backgroundColor = OwnerColor(state.districts[i]);
                string owner = state.districts[i] == DistrictOwner.Player ? "YOURS" : state.districts[i].ToString().ToUpperInvariant();
                if (GUI.Button(rect, names[i] + "\n\n" + owner, buttonStyle)) Capture(i);
                GUI.backgroundColor = old;
            }
        }

        private void DrawUpgrades(float width)
        {
            GUI.Label(new Rect(55, 1185, width - 110, 55), "PRODUCTION", resourceStyle);
            DrawUpgrade(new Rect(55, 1260, width - 110, 85), "MARKET", state.marketLevel, () => state.marketLevel++);
            DrawUpgrade(new Rect(55, 1360, width - 110, 85), "BREWERY", state.breweryLevel, () => state.breweryLevel++);
            DrawUpgrade(new Rect(55, 1460, width - 110, 85), "ARMORY", state.armoryLevel, () => state.armoryLevel++);
        }

        private void DrawUpgrade(Rect rect, string name, int level, Action upgrade)
        {
            int cost = state.UpgradeCost(level);
            if (GUI.Button(rect, $"{name}  LV.{level}       UPGRADE ${cost}", buttonStyle))
            {
                if (!state.TrySpend(cost, 0, 0)) { Notify("Not enough money."); return; }
                upgrade();
                Notify(name + " upgraded.");
                Save();
            }
        }

        private void Capture(int index)
        {
            if (state.districts[index] == DistrictOwner.Player) { Notify("This district already answers to you."); return; }
            bool rival = state.districts[index] == DistrictOwner.Rival;
            int beerCost = rival ? 18 : 10;
            int ammoCost = rival ? 24 : 12;
            if (!state.TrySpend(0, beerCost, ammoCost)) { Notify($"Need {beerCost} beer and {ammoCost} ammunition."); return; }
            state.districts[index] = DistrictOwner.Player;
            Notify(state.OwnedCount == 9 ? "CITY CAPTURED! Your empire is secure—for now." : "District captured. Production increased.");
            Save();
        }

        private void ResetCampaign()
        {
            state = new CampaignState();
            Save();
            Notify("A new campaign begins.");
        }

        private void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }

        private void Notify(string text)
        {
            message = text;
            messageUntil = Time.unscaledTime + 4f;
        }

        private static Color OwnerColor(DistrictOwner owner)
        {
            if (owner == DistrictOwner.Player) return new Color(0.25f, 0.62f, 0.42f);
            if (owner == DistrictOwner.Rival) return new Color(0.72f, 0.26f, 0.22f);
            return new Color(0.45f, 0.46f, 0.48f);
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            panelTexture = new Texture2D(1, 1);
            panelTexture.SetPixel(0, 0, new Color(0.055f, 0.07f, 0.08f));
            panelTexture.Apply();
            titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 58, fontStyle = FontStyle.Bold };
            titleStyle.normal.textColor = new Color(0.96f, 0.72f, 0.20f);
            resourceStyle = new GUIStyle(titleStyle) { fontSize = 34 };
            resourceStyle.normal.textColor = Color.white;
            labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 27, wordWrap = true };
            labelStyle.normal.textColor = new Color(0.88f, 0.90f, 0.88f);
            buttonStyle = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, fontSize = 28, fontStyle = FontStyle.Bold, wordWrap = true };
        }

        private void OnApplicationPause(bool paused) { if (paused) Save(); }
        private void OnApplicationQuit() { Save(); }
    }
}
