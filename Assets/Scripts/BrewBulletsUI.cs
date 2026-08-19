using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BrewAndBullets
{
    public sealed class BrewBulletsUI : MonoBehaviour
    {
        private static readonly Color Ink = new Color(0.025f, 0.047f, 0.062f, 0.96f);
        private static readonly Color Brass = new Color(0.94f, 0.65f, 0.20f, 1f);
        private static readonly Color Paper = new Color(0.91f, 0.88f, 0.78f, 1f);
        private static readonly Color Friendly = new Color(0.15f, 0.68f, 0.49f, 0.95f);
        private static readonly Color Rival = new Color(0.73f, 0.18f, 0.16f, 0.95f);
        private static readonly Color Neutral = new Color(0.24f, 0.32f, 0.36f, 0.92f);

        private BrewBulletsGame game;
        private Font font;
        private RectTransform root;
        private Text moneyText;
        private Text beerText;
        private Text ammoText;
        private Text profileText;
        private Text missionText;
        private Text heatText;
        private Button missionButton;
        private readonly Button[] districtButtons = new Button[9];
        private readonly Text[] districtLabels = new Text[9];
        private GameObject modal;
        private GameObject toastPanel;
        private Text toast;
        private Coroutine toastRoutine;

        public void Initialize(BrewBulletsGame controller)
        {
            game = controller;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();
            Refresh();
            if (game.State.tutorialStep == 0)
            {
                game.State.tutorialStep = 1;
                ShowEvent("WELCOME, BOSS", "Every district can be taken three ways. Assaults are cheap but loud. Influence is reliable. Rallying locals builds reputation.");
                game.SaveAndRefresh();
            }
        }

        private void BuildCanvas()
        {
            GameObject canvasObject = new GameObject("Campaign UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            root = canvasObject.GetComponent<RectTransform>();

            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            Image background = CreateImage("City Map", root, Color.white);
            Stretch(background.rectTransform);
            Sprite city = Resources.Load<Sprite>("Art/city-map-v1");
            if (city != null) background.sprite = city;
            background.preserveAspect = false;

            Image shade = CreateImage("Readability Shade", root, new Color(0.01f, 0.02f, 0.03f, 0.30f));
            Stretch(shade.rectTransform);

            BuildHeader();
            BuildMission();
            BuildDistrictMap();
            BuildBottomBar();

            Image toastBackground = CreateImage("Toast", root, new Color(0.02f, 0.04f, 0.05f, 0.96f));
            SetBottom(toastBackground.rectTransform, 70, 260, 70, 370);
            toastPanel = toastBackground.gameObject;
            toast = CreateText("Message", toastBackground.rectTransform, string.Empty, 30, TextAnchor.MiddleCenter, Paper);
            Stretch(toast.rectTransform, 24);
            toastPanel.SetActive(false);
        }

        private void BuildHeader()
        {
            Image header = CreateImage("Header", root, Ink);
            SetTop(header.rectTransform, 28, 28, 28, 238);
            Text title = CreateText("Title", header.rectTransform, "BREW & BULLETS", 48, TextAnchor.MiddleLeft, Brass);
            SetLocal(title.rectTransform, 34, 118, 34, 192);
            profileText = CreateText("Profile", header.rectTransform, string.Empty, 23, TextAnchor.MiddleRight, Paper);
            SetLocal(profileText.rectTransform, 400, 118, 34, 192);

            moneyText = CreateResource(header.rectTransform, "$", 34, 48, 300);
            beerText = CreateResource(header.rectTransform, "BEER", 370, 48, 300);
            ammoText = CreateResource(header.rectTransform, "AMMO", 706, 48, 300);
            heatText = CreateText("Heat", header.rectTransform, string.Empty, 22, TextAnchor.MiddleCenter, Paper);
            SetLocal(heatText.rectTransform, 34, 8, 34, 44);
        }

        private Text CreateResource(RectTransform parent, string label, float x, float y, float width)
        {
            Text text = CreateText(label, parent, string.Empty, 30, TextAnchor.MiddleCenter, Paper);
            text.fontStyle = FontStyle.Bold;
            SetFixed(text.rectTransform, x, y, width, 64);
            return text;
        }

        private void BuildMission()
        {
            missionButton = CreateButton("Mission", root, string.Empty, Brass, Color.black, game.ClaimMission);
            SetTop(missionButton.GetComponent<RectTransform>(), 45, 258, 45, 360);
            missionText = missionButton.GetComponentInChildren<Text>();
            missionText.fontSize = 27;
        }

        private void BuildDistrictMap()
        {
            Image board = CreateImage("District Map", root, Color.clear);
            SetStretch(board.rectTransform, 0, 390, 0, 365);
            Vector2[] positions =
            {
                new Vector2(0.18f, 0.72f), new Vector2(0.20f, 0.48f), new Vector2(0.78f, 0.49f),
                new Vector2(0.48f, 0.72f), new Vector2(0.50f, 0.48f), new Vector2(0.79f, 0.72f),
                new Vector2(0.19f, 0.23f), new Vector2(0.49f, 0.22f), new Vector2(0.79f, 0.23f)
            };
            for (int i = 0; i < 9; i++)
            {
                int capturedIndex = i;
                Button button = CreateButton("District " + i, board.rectTransform, string.Empty, Neutral, Color.white, () => game.SelectDistrict(capturedIndex));
                RectTransform rect = button.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = positions[i];
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(250, 118);
                rect.anchoredPosition = Vector2.zero;
                districtButtons[i] = button;
                districtLabels[i] = button.GetComponentInChildren<Text>();
                districtLabels[i].fontSize = 23;
            }
        }

        private void BuildBottomBar()
        {
            Image bottom = CreateImage("Bottom Bar", root, Ink);
            SetBottom(bottom.rectTransform, 28, 28, 28, 350);
            Button upgrades = CreateButton("Upgrades", bottom.rectTransform, "EMPIRE UPGRADES", Brass, Color.black, ShowUpgrades);
            SetLocal(upgrades.GetComponent<RectTransform>(), 28, 188, 520, 286);
            Button endDay = CreateButton("End Day", bottom.rectTransform, "END DAY", Rival, Color.white, game.EndDay);
            SetLocal(endDay.GetComponent<RectTransform>(), 520, 188, 28, 286);
            Text hint = CreateText("Hint", bottom.rectTransform, "Production ticks every 5 seconds. High heat makes raids arrive faster.", 24, TextAnchor.MiddleCenter, Paper);
            SetLocal(hint.rectTransform, 30, 56, 30, 158);
        }

        public void Refresh()
        {
            if (game == null || moneyText == null) return;
            CampaignState state = game.State;
            moneyText.text = "$  " + state.money;
            beerText.text = "BEER  " + state.beer;
            ammoText.text = "AMMO  " + state.ammo;
            profileText.text = "LV." + state.level + "  REP " + state.reputation + "  WINS " + state.victories;
            heatText.text = "HEAT " + state.heat + "%   •   TERRITORY " + state.OwnedCount + "/9   •   XP " + state.experience + "/" + state.ExperienceToNextLevel;
            bool complete = GameBalance.MissionComplete(state);
            missionText.text = (complete ? "CLAIM  •  " : "MISSION  •  ") + GameBalance.MissionTitle(state);
            missionButton.GetComponent<Image>().color = complete ? Friendly : Brass;

            for (int i = 0; i < 9; i++)
            {
                DistrictOwner owner = state.OwnerAt(i);
                districtButtons[i].GetComponent<Image>().color = owner == DistrictOwner.Player ? Friendly : owner == DistrictOwner.Rival ? Rival : Neutral;
                string marker = owner == DistrictOwner.Player ? "SECURE" : owner == DistrictOwner.Rival ? "RIVAL" : "OPEN";
                districtLabels[i].text = GameBalance.Districts[i].Name + "\n" + marker + "  •  DEF " + state.districtDefense[i];
            }
        }

        public void ShowEncounter(int districtIndex)
        {
            DistrictDefinition district = GameBalance.Districts[districtIndex];
            RectTransform panel = BeginModal(district.Name, district.Trait + "\nDefense " + game.State.districtDefense[districtIndex]);
            float y = 270;
            foreach (Tactic tactic in Enum.GetValues(typeof(Tactic)))
            {
                Tactic captured = tactic;
                EncounterPreview preview = GameBalance.Preview(game.State, districtIndex, tactic);
                string cost = preview.MoneyCost > 0 ? "$" + preview.MoneyCost : preview.BeerCost > 0 ? preview.BeerCost + " BEER" : preview.AmmoCost + " AMMO";
                string label = preview.Title + "\n" + cost + "  •  " + preview.SuccessPercent + "% SUCCESS\n" + preview.Description;
                Button option = CreateButton(tactic.ToString(), panel, label, preview.CanAfford ? Brass : Neutral, preview.CanAfford ? Color.black : Paper, () => game.ExecuteTactic(districtIndex, captured));
                SetLocal(option.GetComponent<RectTransform>(), 55, y, 55, y + 165);
                option.GetComponentInChildren<Text>().fontSize = 25;
                y += 185;
            }
        }

        public void ShowUpgrades()
        {
            RectTransform panel = BeginModal("EMPIRE UPGRADES", "Permanent production and tactical advantages.");
            DrawUpgrade(panel, "Market", game.State.marketLevel, 280);
            DrawUpgrade(panel, "Brewery", game.State.breweryLevel, 475);
            DrawUpgrade(panel, "Armory", game.State.armoryLevel, 670);
        }

        private void DrawUpgrade(RectTransform panel, string building, int buildingLevel, float y)
        {
            int cost = game.State.UpgradeCost(buildingLevel);
            Button button = CreateButton(building, panel, building.ToUpperInvariant() + "  LV." + buildingLevel + "\nUPGRADE  $" + cost, Brass, Color.black, () => game.Upgrade(building));
            SetLocal(button.GetComponent<RectTransform>(), 55, y, 55, y + 150);
        }

        public void ShowEvent(string title, string description)
        {
            RectTransform panel = BeginModal(title, description);
            Button continueButton = CreateButton("Continue", panel, "CONTINUE", Brass, Color.black, CloseModal);
            SetLocal(continueButton.GetComponent<RectTransform>(), 80, 570, 80, 690);
        }

        private RectTransform BeginModal(string title, string description)
        {
            CloseModal();
            modal = new GameObject("Modal", typeof(RectTransform), typeof(Image));
            modal.transform.SetParent(root, false);
            RectTransform modalRect = modal.GetComponent<RectTransform>();
            Stretch(modalRect);
            modal.GetComponent<Image>().color = new Color(0, 0, 0, 0.78f);

            Image panelImage = CreateImage("Panel", modalRect, Ink);
            RectTransform panel = panelImage.rectTransform;
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(930, 1080);
            Text heading = CreateText("Heading", panel, title, 46, TextAnchor.MiddleCenter, Brass);
            SetLocal(heading.rectTransform, 55, 920, 55, 1020);
            Text body = CreateText("Description", panel, description, 28, TextAnchor.UpperCenter, Paper);
            SetLocal(body.rectTransform, 65, 790, 65, 910);
            Button close = CreateButton("Close", panel, "×", Rival, Color.white, CloseModal);
            SetFixed(close.GetComponent<RectTransform>(), 800, 970, 95, 82);
            close.GetComponentInChildren<Text>().fontSize = 48;
            return panel;
        }

        public void CloseModal()
        {
            if (modal != null) Destroy(modal);
            modal = null;
        }

        public void ShowToast(string message)
        {
            if (toast == null) return;
            toast.text = message;
            toastPanel.SetActive(true);
            toastPanel.transform.SetAsLastSibling();
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(HideToast());
        }

        private IEnumerator HideToast()
        {
            yield return new WaitForSecondsRealtime(4f);
            toastPanel.SetActive(false);
        }

        private Image CreateImage(string name, Transform parent, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private Text CreateText(string name, Transform parent, string value, int size, TextAnchor alignment, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text text = go.GetComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private Button CreateButton(string name, Transform parent, string label, Color background, Color foreground, UnityEngine.Events.UnityAction action)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.color = background;
            Button button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            ColorBlock colors = button.colors;
            colors.highlightedColor = Color.Lerp(background, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(background, Color.black, 0.18f);
            button.colors = colors;
            Text text = CreateText("Label", go.transform, label, 28, TextAnchor.MiddleCenter, foreground);
            text.fontStyle = FontStyle.Bold;
            Stretch(text.rectTransform, 18);
            return button;
        }

        private static void Stretch(RectTransform rect, float inset = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static void SetTop(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.offsetMin = new Vector2(left, -bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void SetBottom(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1, 0);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, top);
        }

        private static void SetStretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void SetLocal(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1, 0);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, top);
        }

        private static void SetFixed(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
