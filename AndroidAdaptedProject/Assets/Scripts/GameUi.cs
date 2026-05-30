using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PersonalStardust
{
    public sealed class GameUi : MonoBehaviour
    {
        private GameSettings settings;
        private GameController controller;
        private Font font;
        private GameObject hudRoot;
        private GameObject titleRoot;
        private GameObject pauseRoot;
        private GameObject gameOverRoot;
        private GameObject mobileControlsRoot;

        private Text scoreText;
        private Text timerText;
        private Text healthText;
        private Text comboText;
        private Text waveText;
        private Text powerText;
        private Text mutedText;
        private Image dashFillImage;

        private Text titleHighScoreText;
        private Text pauseScoreText;
        private Text gameOverTitleText;
        private Text gameOverScoreText;
        private Text gameOverHighScoreText;

        private float scorePulse;
        private RectTransform joystickBase;
        private RectTransform joystickKnob;
        private const float JoystickRadius = 112f;

        public static GameUi Create(GameSettings settings, GameController controller)
        {
            GameObject obj = new GameObject("Game UI");
            GameUi ui = obj.AddComponent<GameUi>();
            ui.Initialize(settings, controller);
            UnityEngine.Object.DontDestroyOnLoad(obj);
            return ui;
        }

        public void ShowTitle(int highScore)
        {
            SetActive(titleRoot, true);
            SetActive(pauseRoot, false);
            SetActive(gameOverRoot, false);
            SetActive(hudRoot, false);
            SetActive(mobileControlsRoot, false);
            titleHighScoreText.text = "最高分 " + highScore.ToString();
        }

        public void ShowHud()
        {
            SetActive(titleRoot, false);
            SetActive(pauseRoot, false);
            SetActive(gameOverRoot, false);
            SetActive(hudRoot, true);
            SetActive(mobileControlsRoot, MobileInput.ShouldShowControls);
        }

        public void ShowPause(int score, int highScore)
        {
            SetActive(hudRoot, true);
            SetActive(titleRoot, false);
            SetActive(pauseRoot, true);
            SetActive(gameOverRoot, false);
            SetActive(mobileControlsRoot, false);
            pauseScoreText.text = "本局 " + score.ToString() + "   最高 " + highScore.ToString();
        }

        public void ShowGameOver(int score, int highScore, bool survived, int wave)
        {
            SetActive(hudRoot, false);
            SetActive(titleRoot, false);
            SetActive(pauseRoot, false);
            SetActive(gameOverRoot, true);
            SetActive(mobileControlsRoot, false);

            gameOverTitleText.text = survived ? "航程完成" : "飞船失联";
            gameOverScoreText.text = "本局分数 " + score.ToString() + "   抵达波次 " + wave.ToString();
            gameOverHighScoreText.text = "最高分 " + highScore.ToString();
        }

        public void UpdateHud(int score, int highScore, float time, int health, int maxHealth, int combo, int wave, float dashReady, float shieldSeconds, float magnetSeconds)
        {
            if (scoreText == null)
            {
                return;
            }

            scoreText.text = "分数 " + score.ToString() + "  最高 " + highScore.ToString();
            timerText.text = FormatTime(time);
            healthText.text = "生命 " + health.ToString() + "/" + maxHealth.ToString();
            comboText.text = combo > 1 ? "连击 x" + combo.ToString() : "连击待机";
            waveText.text = "波次 " + wave.ToString();
            dashFillImage.fillAmount = dashReady;

            string power = "";
            if (shieldSeconds > 0.05f)
            {
                power += "护盾 " + Mathf.CeilToInt(shieldSeconds).ToString() + "s";
            }

            if (magnetSeconds > 0.05f)
            {
                if (power.Length > 0)
                {
                    power += "   ";
                }

                power += "磁吸 " + Mathf.CeilToInt(magnetSeconds).ToString() + "s";
            }

            powerText.text = power.Length > 0 ? power : "道具待机";
        }

        public void PulseScore()
        {
            scorePulse = 1f;
        }

        public void SetMuted(bool muted)
        {
            mutedText.text = muted ? "静音" : "";
        }

        private void Initialize(GameSettings gameSettings, GameController gameController)
        {
            settings = gameSettings;
            controller = gameController;
            font = LoadFont();

            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            BuildHud();
            BuildTitle();
            BuildPause();
            BuildGameOver();
            BuildMobileControls();
        }

        private void Update()
        {
            if (scoreText == null)
            {
                return;
            }

            if (scorePulse > 0f)
            {
                scorePulse = Mathf.Max(0f, scorePulse - Time.unscaledDeltaTime * 4f);
                float scale = 1f + Mathf.Sin(scorePulse * Mathf.PI) * 0.12f;
                scoreText.transform.localScale = Vector3.one * scale;
            }
            else
            {
                scoreText.transform.localScale = Vector3.one;
            }
        }

        private void BuildHud()
        {
            hudRoot = CreateLayer("HUD");

            Image topBand = CreateImage(hudRoot.transform, "Top Band", new Color(0f, 0f, 0f, 0.34f));
            SetStretch(topBand.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(0f, -96f));

            scoreText = CreateText(hudRoot.transform, "Score", "", 34, TextAnchor.MiddleLeft, settings.AccentColor);
            SetAnchored(scoreText.rectTransform, new Vector2(0f, 1f), new Vector2(32f, -32f), new Vector2(640f, 56f));

            timerText = CreateText(hudRoot.transform, "Timer", "01:30", 48, TextAnchor.MiddleCenter, Color.white);
            SetAnchored(timerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(260f, 64f));

            healthText = CreateText(hudRoot.transform, "Health", "", 34, TextAnchor.MiddleRight, new Color(1f, 0.58f, 0.58f));
            SetAnchored(healthText.rectTransform, new Vector2(1f, 1f), new Vector2(-32f, -32f), new Vector2(460f, 56f));

            comboText = CreateText(hudRoot.transform, "Combo", "", 26, TextAnchor.MiddleLeft, Color.white);
            SetAnchored(comboText.rectTransform, new Vector2(0f, 1f), new Vector2(32f, -78f), new Vector2(320f, 42f));

            waveText = CreateText(hudRoot.transform, "Wave", "", 26, TextAnchor.MiddleCenter, new Color(0.72f, 0.9f, 1f));
            SetAnchored(waveText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -82f), new Vector2(230f, 42f));

            powerText = CreateText(hudRoot.transform, "Powers", "", 26, TextAnchor.MiddleRight, new Color(0.72f, 1f, 0.78f));
            SetAnchored(powerText.rectTransform, new Vector2(1f, 1f), new Vector2(-32f, -78f), new Vector2(520f, 42f));

            Image dashFrame = CreateImage(hudRoot.transform, "Dash Frame", new Color(1f, 1f, 1f, 0.2f));
            SetAnchored(dashFrame.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(320f, 18f));

            dashFillImage = CreateImage(dashFrame.transform, "Dash Fill", settings.PrimaryColor);
            dashFillImage.type = Image.Type.Filled;
            dashFillImage.fillMethod = Image.FillMethod.Horizontal;
            dashFillImage.fillOrigin = 0;
            SetStretch(dashFillImage.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero);

            mutedText = CreateText(hudRoot.transform, "Muted", "", 24, TextAnchor.MiddleRight, new Color(1f, 0.85f, 0.35f));
            SetAnchored(mutedText.rectTransform, new Vector2(1f, 0f), new Vector2(-26f, 28f), new Vector2(220f, 40f));
        }

        private void BuildTitle()
        {
            titleRoot = CreateOverlay("Title", new Color(0.01f, 0.014f, 0.035f, 0.76f));

            Text title = CreateText(titleRoot.transform, "Title Text", settings.GameTitle, 84, TextAnchor.MiddleCenter, Color.white);
            SetAnchored(title.rectTransform, new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(960f, 130f));

            Text subtitle = CreateText(titleRoot.transform, "Subtitle", "收集星核，穿过陨石雨，把最高分刻进你的星图。", 32, TextAnchor.MiddleCenter, new Color(0.78f, 0.9f, 1f));
            SetAnchored(subtitle.rectTransform, new Vector2(0.5f, 0.51f), Vector2.zero, new Vector2(1040f, 70f));

            titleHighScoreText = CreateText(titleRoot.transform, "High Score", "", 30, TextAnchor.MiddleCenter, settings.AccentColor);
            SetAnchored(titleHighScoreText.rectTransform, new Vector2(0.5f, 0.43f), Vector2.zero, new Vector2(520f, 52f));

            CreateButton(titleRoot.transform, "Start Button", "开始游戏", new Vector2(0.5f, 0.32f), new Vector2(300f, 78f), delegate { controller.StartRun(); });

            Text controls = CreateText(titleRoot.transform, "Controls", "左下摇杆移动   右下冲刺   右上暂停", 24, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.66f));
            SetAnchored(controls.rectTransform, new Vector2(0.5f, 0.19f), Vector2.zero, new Vector2(860f, 44f));
        }

        private void BuildMobileControls()
        {
            mobileControlsRoot = CreateLayer("Mobile Controls");

            Image joystickArea = CreateImage(mobileControlsRoot.transform, "Joystick Touch Area", new Color(1f, 1f, 1f, 0f));
            SetAnchored(joystickArea.rectTransform, new Vector2(0f, 0f), new Vector2(122f, 112f), new Vector2(420f, 420f));
            AddPointerEvent(joystickArea.gameObject, EventTriggerType.PointerDown, HandleJoystick);
            AddPointerEvent(joystickArea.gameObject, EventTriggerType.Drag, HandleJoystick);
            AddPointerEvent(joystickArea.gameObject, EventTriggerType.PointerUp, ClearJoystick);

            Image joystickBaseImage = CreateImage(mobileControlsRoot.transform, "Joystick Base", new Color(0.14f, 0.22f, 0.32f, 0.58f));
            joystickBaseImage.sprite = ProceduralSprites.Circle(128, new Color(0.14f, 0.22f, 0.32f, 0.58f), new Color(0.55f, 0.85f, 1f, 0.85f));
            joystickBaseImage.raycastTarget = false;
            SetAnchored(joystickBaseImage.rectTransform, new Vector2(0f, 0f), new Vector2(220f, 210f), new Vector2(224f, 224f));
            joystickBase = joystickBaseImage.rectTransform;

            Image knobImage = CreateImage(joystickBaseImage.transform, "Joystick Knob", new Color(0.75f, 0.95f, 1f, 0.88f));
            knobImage.sprite = ProceduralSprites.Circle(96, new Color(0.32f, 0.78f, 1f, 0.88f), Color.white);
            knobImage.raycastTarget = false;
            SetAnchored(knobImage.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92f, 92f));
            joystickKnob = knobImage.rectTransform;

            GameObject dashButton = CreateButton(mobileControlsRoot.transform, "Dash Button", "冲刺", new Vector2(1f, 0f), new Vector2(-190f, 185f), new Vector2(176f, 176f), delegate { MobileInput.PressDash(); });
            AddPointerEvent(dashButton, EventTriggerType.PointerDown, delegate { MobileInput.PressDash(); });
            CreateButton(mobileControlsRoot.transform, "Mobile Pause Button", "暂停", new Vector2(1f, 1f), new Vector2(-92f, -54f), new Vector2(148f, 64f), delegate { MobileInput.PressPause(); });

            SetActive(mobileControlsRoot, false);
        }

        private void HandleJoystick(BaseEventData data)
        {
            PointerEventData pointer = data as PointerEventData;
            if (pointer == null || joystickBase == null || joystickKnob == null)
            {
                return;
            }

            Vector2 localPoint;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(joystickBase, pointer.position, pointer.pressEventCamera, out localPoint))
            {
                return;
            }

            Vector2 delta = localPoint - joystickBase.rect.center;
            Vector2 clamped = Vector2.ClampMagnitude(delta, JoystickRadius);
            joystickKnob.anchoredPosition = clamped;
            MobileInput.SetMove(clamped / JoystickRadius);
        }

        private void ClearJoystick(BaseEventData data)
        {
            if (joystickKnob != null)
            {
                joystickKnob.anchoredPosition = Vector2.zero;
            }

            MobileInput.ClearMove();
        }

        private void BuildPause()
        {
            pauseRoot = CreateOverlay("Pause", new Color(0f, 0f, 0f, 0.58f));

            Text title = CreateText(pauseRoot.transform, "Pause Title", "已暂停", 70, TextAnchor.MiddleCenter, Color.white);
            SetAnchored(title.rectTransform, new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(520f, 100f));

            pauseScoreText = CreateText(pauseRoot.transform, "Pause Score", "", 30, TextAnchor.MiddleCenter, settings.AccentColor);
            SetAnchored(pauseScoreText.rectTransform, new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(720f, 58f));

            CreateButton(pauseRoot.transform, "Resume Button", "继续", new Vector2(0.5f, 0.41f), new Vector2(260f, 70f), delegate { controller.ResumeRun(); });
            CreateButton(pauseRoot.transform, "Restart Button", "重新开始", new Vector2(0.5f, 0.31f), new Vector2(260f, 70f), delegate { controller.StartRun(); });
            CreateButton(pauseRoot.transform, "Title Button", "回到标题", new Vector2(0.5f, 0.21f), new Vector2(260f, 70f), delegate { controller.QuitToTitle(); });
        }

        private void BuildGameOver()
        {
            gameOverRoot = CreateOverlay("Game Over", new Color(0.01f, 0.014f, 0.035f, 0.78f));

            gameOverTitleText = CreateText(gameOverRoot.transform, "Game Over Title", "", 78, TextAnchor.MiddleCenter, Color.white);
            SetAnchored(gameOverTitleText.rectTransform, new Vector2(0.5f, 0.63f), Vector2.zero, new Vector2(640f, 110f));

            gameOverScoreText = CreateText(gameOverRoot.transform, "Game Over Score", "", 34, TextAnchor.MiddleCenter, settings.AccentColor);
            SetAnchored(gameOverScoreText.rectTransform, new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(860f, 64f));

            gameOverHighScoreText = CreateText(gameOverRoot.transform, "Game Over High Score", "", 30, TextAnchor.MiddleCenter, new Color(0.78f, 0.9f, 1f));
            SetAnchored(gameOverHighScoreText.rectTransform, new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(560f, 54f));

            CreateButton(gameOverRoot.transform, "Retry Button", "再来一局", new Vector2(0.5f, 0.34f), new Vector2(300f, 76f), delegate { controller.StartRun(); });
            CreateButton(gameOverRoot.transform, "Back Button", "回到标题", new Vector2(0.5f, 0.24f), new Vector2(300f, 70f), delegate { controller.QuitToTitle(); });
        }

        private GameObject CreateLayer(string layerName)
        {
            GameObject layer = new GameObject(layerName);
            layer.transform.SetParent(transform, false);
            RectTransform rect = layer.AddComponent<RectTransform>();
            SetStretch(rect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero);
            return layer;
        }

        private GameObject CreateOverlay(string layerName, Color color)
        {
            GameObject layer = CreateLayer(layerName);
            Image image = layer.AddComponent<Image>();
            image.color = color;
            return layer;
        }

        private Image CreateImage(Transform parent, string objectName, Color color)
        {
            GameObject obj = new GameObject(objectName);
            obj.transform.SetParent(parent, false);
            Image image = obj.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private Text CreateText(Transform parent, string objectName, string text, int size, TextAnchor alignment, Color color)
        {
            GameObject obj = new GameObject(objectName);
            obj.transform.SetParent(parent, false);
            Text label = obj.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = color;
            label.raycastTarget = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.Max(12, size / 2);
            label.resizeTextMaxSize = size;
            return label;
        }

        private void AddPointerEvent(GameObject target, EventTriggerType type, Action<BaseEventData> action)
        {
            EventTrigger trigger = target.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = target.AddComponent<EventTrigger>();
            }

            EventTrigger.Entry entry = new EventTrigger.Entry();
            entry.eventID = type;
            entry.callback.AddListener(delegate(BaseEventData data) { action(data); });
            trigger.triggers.Add(entry);
        }

        private GameObject CreateButton(Transform parent, string objectName, string label, Vector2 anchor, Vector2 size, Action action)
        {
            return CreateButton(parent, objectName, label, anchor, Vector2.zero, size, action);
        }

        private GameObject CreateButton(Transform parent, string objectName, string label, Vector2 anchor, Vector2 position, Vector2 size, Action action)
        {
            GameObject obj = new GameObject(objectName);
            obj.transform.SetParent(parent, false);

            Image image = obj.AddComponent<Image>();
            image.color = new Color(settings.PrimaryColor.r, settings.PrimaryColor.g, settings.PrimaryColor.b, 0.9f);

            Button button = obj.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = image.color;
            colors.highlightedColor = Color.Lerp(settings.PrimaryColor, Color.white, 0.28f);
            colors.pressedColor = settings.AccentColor;
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(delegate
            {
                controller.AddCameraShake(0.02f, 0.05f);
                action();
            });

            SetAnchored(image.rectTransform, anchor, position, size);

            Text text = CreateText(obj.transform, "Label", label, 34, TextAnchor.MiddleCenter, Color.white);
            SetStretch(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero);
            return obj;
        }

        private static void SetAnchored(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void SetStretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 offset)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;

            if (anchorMin == Vector2.zero && anchorMax == Vector2.one)
            {
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
            else
            {
                rect.offsetMin = new Vector2(0f, offset.y);
                rect.offsetMax = new Vector2(0f, 0f);
            }
        }

        private static void SetActive(GameObject obj, bool active)
        {
            if (obj != null)
            {
                obj.SetActive(active);
            }
        }

        private static string FormatTime(float seconds)
        {
            int whole = Mathf.CeilToInt(seconds);
            int minutes = whole / 60;
            int remainder = whole % 60;
            return minutes.ToString("00") + ":" + remainder.ToString("00");
        }

        private static Font LoadFont()
        {
            Font dynamicFont = Font.CreateDynamicFontFromOSFont(new string[] { "Microsoft YaHei", "SimHei", "Arial Unicode MS", "Arial" }, 32);
            if (dynamicFont != null)
            {
                return dynamicFont;
            }

            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindObjectOfType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
            UnityEngine.Object.DontDestroyOnLoad(eventSystem);
        }
    }
}
