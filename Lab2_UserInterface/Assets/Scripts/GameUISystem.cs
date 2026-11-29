using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameUISystem : MonoBehaviour
{
    public GameObject startMenuRoot;
    public PanelFader levelSelectFader;
    public PanelFader helpPanelFader;
    public PanelFader pauseMenuFader;
    public PanelFader victoryPanelFader;
    public PanelFader defeatPanelFader;

    public GameObject hudRoot;
    public LoadingScreenController loadingController;
    public LevelUnlockManager unlockManager;
    public BallPlayerUI playerBall;

    public Text hudLevelTitle;
    public Text hudStarTargets;
    public Text victoryStarsText;
    public Text victoryDetailsText;
    public Text defeatDetailsText;

    private GameObject activeArenaRoot;
    private Shader litShader;
    private Font uiFont;
    private int currentPlayingLevel = 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Object.FindAnyObjectByType<GameUISystem>() != null)
            return;

        foreach (GameObject go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            Destroy(go);

        GameObject host = new GameObject("UIApplication");
        host.AddComponent<GameUISystem>();
    }

    private void Start()
    {
        Application.targetFrameRate = 60;
        GameObject probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
        litShader = probe.GetComponent<Renderer>().sharedMaterial.shader;
        Destroy(probe);

        uiFont = Font.CreateDynamicFontFromOSFont("Arial", 18);
        if (uiFont == null)
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        BuildSceneAndInterfaces();
        OpenStartMenu();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && hudRoot != null && hudRoot.activeSelf)
        {
            TogglePauseMenu();
        }
    }

    private Material Mat(Color c)
    {
        Material m = new Material(litShader);
        m.color = c;
        if (m.HasProperty("_BaseColor"))
            m.SetColor("_BaseColor", c);
        return m;
    }

    private void BuildSceneAndInterfaces()
    {
        RenderSettings.ambientLight = new Color(0.42f, 0.46f, 0.54f);

        GameObject lightGo = new GameObject("Directional Light");
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(46f, -32f, 0f);

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.11f, 0.16f, 0.25f);
        cam.fieldOfView = 54f;
        camGo.transform.rotation = Quaternion.Euler(40f, 0f, 0f);
        CameraTrack track = camGo.AddComponent<CameraTrack>();

        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = "Сфера";
        sphere.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.20f, 0.62f, 0.96f));
        Rigidbody rb = sphere.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.linearDamping = 0.35f;
        rb.angularDamping = 0.45f;
        playerBall = sphere.AddComponent<BallPlayerUI>();
        playerBall.uiSystem = this;
        sphere.SetActive(false);

        track.target = sphere.transform;
        camGo.transform.position = new Vector3(0f, 8.8f, -9.2f);

        GameObject canvasGo = new GameObject("Canvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        canvasGo.AddComponent<GraphicRaycaster>();

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        BuildHudLayer(canvasGo.transform);
        BuildStartMenuLayer(canvasGo.transform);
        BuildPauseLayer(canvasGo.transform);
        BuildVictoryDefeatLayers(canvasGo.transform);
        BuildLoadingLayer(canvasGo.transform);
    }

    private void BuildStartMenuLayer(Transform canvas)
    {
        startMenuRoot = MakeRect("StartMenu", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image bg = startMenuRoot.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.13f, 0.24f, 0.96f);

        // декоративная плашка заголовка
        GameObject headerCard = MakeRect("HeaderCard", startMenuRoot.transform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(820f, 108f));
        headerCard.AddComponent<Image>().color = new Color(0.13f, 0.22f, 0.38f, 0.95f);
        MakeLabel(headerCard.transform, "КАТЯЩИЙСЯ ШАР", 42, FontStyle.Bold, new Color(0.96f, 0.82f, 0.26f),
            new Vector2(0f, 12f), new Vector2(780f, 56f));
        MakeLabel(headerCard.transform, "Главное меню и выбор уровней", 18, FontStyle.Normal, new Color(0.78f, 0.86f, 0.96f),
            new Vector2(0f, -26f), new Vector2(780f, 30f));

        // левая колонка кнопок: Старт, Помощь, Выход
        GameObject leftCol = MakeRect("LeftMenuButtons", startMenuRoot.transform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(195f, -35f), new Vector2(270f, 320f));
        leftCol.AddComponent<Image>().color = new Color(0.11f, 0.17f, 0.30f, 0.90f);

        MakeButton(leftCol.transform, "BtnStart", "Старт", new Vector2(0f, 82f), new Vector2(220f, 54f),
            new Color(0.18f, 0.56f, 0.34f), OnStartClicked);
        MakeButton(leftCol.transform, "BtnHelp", "Помощь", new Vector2(0f, 8f), new Vector2(220f, 54f),
            new Color(0.20f, 0.44f, 0.72f), OnHelpClicked);
        MakeButton(leftCol.transform, "BtnExit", "Выход", new Vector2(0f, -66f), new Vector2(220f, 54f),
            new Color(0.62f, 0.24f, 0.26f), OnExitClicked);

        // правая область: плавно появляющиеся панели «Выбор уровня» и «Помощь»
        GameObject levelSelectPanel = MakeRect("Выбор уровня", startMenuRoot.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(165f, -35f), new Vector2(680f, 400f));
        levelSelectPanel.AddComponent<Image>().color = new Color(0.11f, 0.18f, 0.31f, 0.96f);
        levelSelectFader = levelSelectPanel.AddComponent<PanelFader>();

        MakeLabel(levelSelectPanel.transform, "ВЫБОР УРОВНЯ", 24, FontStyle.Bold, Color.white,
            new Vector2(0f, 165f), new Vector2(620f, 36f));

        // область прокрутки с Mask, ScrollRect, GridLayoutGroup и Scrollbar
        GameObject viewport = MakeRect("Область прокрутки", levelSelectPanel.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-14f, -15f), new Vector2(590f, 300f));
        Image vpImg = viewport.AddComponent<Image>();
        vpImg.color = new Color(0.07f, 0.11f, 0.20f, 0.92f);
        Mask mask = viewport.AddComponent<Mask>();
        mask.showMaskGraphic = true;

        GameObject gridHolder = MakeRect("Хранилище кнопок", viewport.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -14f), new Vector2(560f, 430f));
        RectTransform gridRt = gridHolder.GetComponent<RectTransform>();
        gridRt.pivot = new Vector2(0f, 1f);
        GridLayoutGroup grid = gridHolder.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(126f, 92f);
        grid.spacing = new Vector2(14f, 14f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;

        // вертикальная полоса прокрутки справа
        GameObject sbGo = MakeRect("Scrollbar", levelSelectPanel.transform,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, -15f), new Vector2(18f, 300f));
        sbGo.AddComponent<Image>().color = new Color(0.06f, 0.09f, 0.15f, 0.95f);
        GameObject slideArea = MakeRect("Sliding Area", sbGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        GameObject handle = MakeRect("Handle", slideArea.transform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        Image handleImg = handle.AddComponent<Image>();
        handleImg.color = new Color(0.35f, 0.58f, 0.88f, 0.95f);
        Scrollbar sb = sbGo.AddComponent<Scrollbar>();
        sb.direction = Scrollbar.Direction.BottomToTop;
        sb.targetGraphic = handleImg;
        sb.handleRect = handle.GetComponent<RectTransform>();

        ScrollRect sr = viewport.AddComponent<ScrollRect>();
        sr.content = gridRt;
        sr.viewport = viewport.GetComponent<RectTransform>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.verticalScrollbar = sb;
        sr.scrollSensitivity = 24f;

        unlockManager = startMenuRoot.AddComponent<LevelUnlockManager>();
        for (int i = 1; i <= GlobalData.TotalCatalogLevels; i++)
        {
            int capturedLevel = i;
            GameObject card = new GameObject($"Уровень_{i}");
            card.transform.SetParent(gridHolder.transform, false);
            Image cardImg = card.AddComponent<Image>();
            cardImg.color = new Color(0.18f, 0.34f, 0.58f, 1f);
            Button btn = card.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.88f, 0.95f, 1f);
            cb.disabledColor = new Color(0.45f, 0.48f, 0.54f, 0.75f);
            btn.colors = cb;
            btn.onClick.AddListener(() => SelectAndLoadLevel(capturedLevel));

            MakeLabel(card.transform, $"Уровень {i}", 18, FontStyle.Bold, Color.white,
                new Vector2(0f, 16f), new Vector2(116f, 30f));
            Text st = MakeLabel(card.transform, "☆☆☆", 17, FontStyle.Normal, new Color(1f, 0.85f, 0.22f),
                new Vector2(0f, -18f), new Vector2(116f, 28f));

            unlockManager.levelButtons.Add(btn);
            unlockManager.starLabels.Add(st);
        }

        levelSelectFader.SetImmediate(false);

        // панель «Помощь»
        GameObject helpPanel = MakeRect("Помощь", startMenuRoot.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(165f, -35f), new Vector2(680f, 400f));
        helpPanel.AddComponent<Image>().color = new Color(0.11f, 0.18f, 0.31f, 0.96f);
        helpPanelFader = helpPanel.AddComponent<PanelFader>();

        MakeLabel(helpPanel.transform, "СПРАВКА ПО УПРАВЛЕНИЮ", 24, FontStyle.Bold, Color.white,
            new Vector2(0f, 155f), new Vector2(620f, 36f));
        string helpBody =
            "• Перемещение сферы: клавиши W, A, S, D или стрелки клавиатуры.\n\n" +
            "• Пауза и внутриигровое меню: кнопка «Меню» в левом верхнем углу или клавиша Esc.\n\n" +
            "• Цель уровня: собрать все вращающиеся кубы на платформах и не упасть вниз.\n\n" +
            "• Система оценки (от 1 до 3 звёзд): рассчитывается по времени прохождения уровня.\n" +
            "  Быстрое прохождение приносит 3 звезды (★★★) и открывает следующий уровень.";
        Text ht = MakeLabel(helpPanel.transform, helpBody, 18, FontStyle.Normal, new Color(0.88f, 0.92f, 0.98f),
            new Vector2(0f, -10f), new Vector2(600f, 250f));
        ht.alignment = TextAnchor.MiddleLeft;
        helpPanelFader.SetImmediate(false);
    }

    private void BuildHudLayer(Transform canvas)
    {
        hudRoot = MakeRect("InGameHUD", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        GameObject leftTop = MakeRect("HudLeft", hudRoot.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(175f, -52f), new Vector2(310f, 76f));
        leftTop.AddComponent<Image>().color = new Color(0.06f, 0.10f, 0.17f, 0.80f);

        MakeButton(leftTop.transform, "BtnPause", "Меню", new Vector2(-95f, 0f), new Vector2(92f, 44f),
            new Color(0.22f, 0.44f, 0.72f), TogglePauseMenu);

        hudLevelTitle = MakeLabel(leftTop.transform, "Уровень 1", 17, FontStyle.Bold, new Color(0.80f, 0.90f, 1f),
            new Vector2(48f, 14f), new Vector2(185f, 26f));
        hudLevelTitle.alignment = TextAnchor.MiddleLeft;

        Text sc = MakeLabel(leftTop.transform, "Собрано: 0 / 8", 18, FontStyle.Normal, Color.white,
            new Vector2(48f, -14f), new Vector2(185f, 26f));
        sc.alignment = TextAnchor.MiddleLeft;
        playerBall.scoreText = sc;

        GameObject rightTop = MakeRect("HudRight", hudRoot.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-175f, -52f), new Vector2(310f, 76f));
        rightTop.AddComponent<Image>().color = new Color(0.06f, 0.10f, 0.17f, 0.80f);

        Text tm = MakeLabel(rightTop.transform, "Время: 0.0 с", 20, FontStyle.Bold, new Color(1f, 0.92f, 0.48f),
            new Vector2(0f, 14f), new Vector2(280f, 28f));
        playerBall.timerText = tm;

        hudStarTargets = MakeLabel(rightTop.transform, "★★★ ≤ 16 с   ★★ ≤ 26 с", 15, FontStyle.Normal,
            new Color(0.84f, 0.89f, 0.96f), new Vector2(0f, -16f), new Vector2(280f, 24f));

        hudRoot.SetActive(false);
    }

    private void BuildPauseLayer(Transform canvas)
    {
        GameObject pauseModal = MakeRect("InGamePauseModal", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        pauseModal.AddComponent<Image>().color = new Color(0.02f, 0.04f, 0.09f, 0.68f);
        pauseMenuFader = pauseModal.AddComponent<PanelFader>();

        GameObject box = MakeRect("PauseCard", pauseModal.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(400f, 320f));
        box.AddComponent<Image>().color = new Color(0.12f, 0.19f, 0.32f, 0.98f);

        MakeLabel(box.transform, "ПАУЗА", 28, FontStyle.Bold, Color.white, new Vector2(0f, 112f), new Vector2(340f, 40f));
        MakeButton(box.transform, "BtnResume", "Продолжить", new Vector2(0f, 40f), new Vector2(250f, 50f),
            new Color(0.18f, 0.56f, 0.34f), ResumeFromPause);
        MakeButton(box.transform, "BtnToMenu", "Меню", new Vector2(0f, -26f), new Vector2(250f, 50f),
            new Color(0.22f, 0.44f, 0.72f), ReturnToStartMenu);
        MakeButton(box.transform, "BtnQuitGame", "Выйти", new Vector2(0f, -92f), new Vector2(250f, 50f),
            new Color(0.62f, 0.24f, 0.26f), OnExitClicked);

        pauseMenuFader.SetImmediate(false);
    }

    private void BuildVictoryDefeatLayers(Transform canvas)
    {
        // экран победы с оценкой 1–3 звезды
        GameObject winModal = MakeRect("VictoryScreen", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        winModal.AddComponent<Image>().color = new Color(0.03f, 0.06f, 0.12f, 0.76f);
        victoryPanelFader = winModal.AddComponent<PanelFader>();

        GameObject winCard = MakeRect("WinCard", winModal.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(500f, 360f));
        winCard.AddComponent<Image>().color = new Color(0.11f, 0.20f, 0.34f, 0.98f);

        MakeLabel(winCard.transform, "УРОВЕНЬ ПРОЙДЕН!", 30, FontStyle.Bold, new Color(0.45f, 0.95f, 0.58f),
            new Vector2(0f, 128f), new Vector2(440f, 42f));
        victoryStarsText = MakeLabel(winCard.transform, "★ ★ ★", 46, FontStyle.Bold, new Color(1f, 0.84f, 0.20f),
            new Vector2(0f, 64f), new Vector2(420f, 58f));
        victoryDetailsText = MakeLabel(winCard.transform, "", 19, FontStyle.Normal, Color.white,
            new Vector2(0f, 4f), new Vector2(440f, 64f));

        MakeButton(winCard.transform, "BtnNextLvl", "Следующий уровень", new Vector2(0f, -66f), new Vector2(280f, 48f),
            new Color(0.18f, 0.58f, 0.36f), LoadNextLevelFromVictory);
        MakeButton(winCard.transform, "BtnWinMenu", "В главное меню", new Vector2(0f, -126f), new Vector2(280f, 46f),
            new Color(0.22f, 0.44f, 0.72f), ReturnToStartMenu);

        victoryPanelFader.SetImmediate(false);

        // экран поражения перед перезапуском уровня
        GameObject loseModal = MakeRect("DefeatScreen", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        loseModal.AddComponent<Image>().color = new Color(0.08f, 0.03f, 0.05f, 0.78f);
        defeatPanelFader = loseModal.AddComponent<PanelFader>();

        GameObject loseCard = MakeRect("LoseCard", loseModal.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(480f, 320f));
        loseCard.AddComponent<Image>().color = new Color(0.24f, 0.12f, 0.16f, 0.98f);

        MakeLabel(loseCard.transform, "ПОРАЖЕНИЕ", 32, FontStyle.Bold, new Color(1f, 0.42f, 0.42f),
            new Vector2(0f, 106f), new Vector2(420f, 42f));
        defeatDetailsText = MakeLabel(loseCard.transform, "Сфера сорвалась с платформы.", 19, FontStyle.Normal,
            new Color(0.95f, 0.88f, 0.88f), new Vector2(0f, 36f), new Vector2(420f, 64f));

        MakeButton(loseCard.transform, "BtnRetryLvl", "Повторить уровень", new Vector2(0f, -40f), new Vector2(270f, 48f),
            new Color(0.72f, 0.36f, 0.18f), RetryCurrentLevel);
        MakeButton(loseCard.transform, "BtnLoseMenu", "В главное меню", new Vector2(0f, -102f), new Vector2(270f, 46f),
            new Color(0.26f, 0.38f, 0.58f), ReturnToStartMenu);

        defeatPanelFader.SetImmediate(false);
    }

    private void BuildLoadingLayer(Transform canvas)
    {
        GameObject loadScreen = MakeRect("Экран загрузки", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        loadScreen.AddComponent<Image>().color = new Color(0.06f, 0.09f, 0.16f, 1f);

        Text animTitle = MakeLabel(loadScreen.transform, "ЗАГРУЗКА...", 38, FontStyle.Bold, new Color(0.96f, 0.84f, 0.28f),
            new Vector2(0f, 70f), new Vector2(560f, 54f));
        Text subStatus = MakeLabel(loadScreen.transform, "Подготовка сцены уровня", 20, FontStyle.Normal,
            new Color(0.80f, 0.88f, 0.96f), new Vector2(0f, 16f), new Vector2(640f, 34f));

        // прогресс-бар на основе компонента Slider без Handle Slide Area
        GameObject sliderGo = MakeRect("ProgressBar", loadScreen.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -45f), new Vector2(560f, 30f));
        sliderGo.AddComponent<Image>().color = new Color(0.14f, 0.20f, 0.32f, 1f);

        GameObject fillArea = MakeRect("Fill Area", sliderGo.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-8f, -8f));
        GameObject fill = MakeRect("Fill", fillArea.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = new Color(0.22f, 0.72f, 0.44f, 1f);

        Slider slider = sliderGo.AddComponent<Slider>();
        slider.interactable = false;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.targetGraphic = fillImg;

        Text pct = MakeLabel(loadScreen.transform, "0 %", 22, FontStyle.Bold, Color.white,
            new Vector2(0f, -92f), new Vector2(200f, 32f));

        loadingController = gameObject.AddComponent<LoadingScreenController>();
        loadingController.loadingRoot = loadScreen;
        loadingController.progressSlider = slider;
        loadingController.percentText = pct;
        loadingController.statusText = subStatus;
        loadingController.animatedDotsText = animTitle;

        loadScreen.SetActive(false);
    }

    public void OpenStartMenu()
    {
        Time.timeScale = 1f;
        if (activeArenaRoot != null)
            Destroy(activeArenaRoot);
        playerBall.gameObject.SetActive(false);
        hudRoot.SetActive(false);
        pauseMenuFader.SetImmediate(false);
        victoryPanelFader.SetImmediate(false);
        defeatPanelFader.SetImmediate(false);

        startMenuRoot.SetActive(true);
        unlockManager.RefreshUnlockState();
    }

    public void OnStartClicked()
    {
        helpPanelFader.HideSmooth();
        unlockManager.RefreshUnlockState();
        levelSelectFader.ShowSmooth();
    }

    public void OnHelpClicked()
    {
        levelSelectFader.HideSmooth();
        helpPanelFader.ShowSmooth();
    }

    public void OnExitClicked()
    {
        Application.Quit();
    }

    public void SelectAndLoadLevel(int levelNumber)
    {
        GlobalData.SharedInstance.pendingLevel = levelNumber;
        startMenuRoot.SetActive(false);
        victoryPanelFader.SetImmediate(false);
        defeatPanelFader.SetImmediate(false);
        pauseMenuFader.SetImmediate(false);

        loadingController.BeginTransition($"Уровень {levelNumber}", () =>
        {
            SpawnPlayableArena(levelNumber);
        });
    }

    public void TogglePauseMenu()
    {
        if (victoryPanelFader.gameObject.activeSelf || defeatPanelFader.gameObject.activeSelf)
            return;

        if (!pauseMenuFader.gameObject.activeSelf)
        {
            Time.timeScale = 0f;
            pauseMenuFader.ShowSmooth();
        }
        else
        {
            ResumeFromPause();
        }
    }

    public void ResumeFromPause()
    {
        Time.timeScale = 1f;
        pauseMenuFader.HideSmooth();
    }

    public void ReturnToStartMenu()
    {
        Time.timeScale = 1f;
        loadingController.BeginTransition("Главное меню", OpenStartMenu);
    }

    public void ShowVictoryScreen(int level, float elapsedSeconds)
    {
        GlobalData.SharedInstance.RecordVictory(level, elapsedSeconds);
        int stars = GlobalData.SharedInstance.EvaluateStars(level, elapsedSeconds);
        victoryStarsText.text = LevelUnlockManager.FormatStars(stars);
        victoryDetailsText.text =
            $"Время прохождения: {elapsedSeconds:F1} с\n" +
            $"Оценка за скорость: {stars} из 3 звёзд";
        victoryPanelFader.ShowSmooth();
    }

    public void ShowDefeatScreen(float elapsedSeconds)
    {
        defeatDetailsText.text =
            $"Сфера вышла за границы трассы на {elapsedSeconds:F1} с.\n" +
            "Попробуйте пройти участок аккуратнее.";
        defeatPanelFader.ShowSmooth();
    }

    private void LoadNextLevelFromVictory()
    {
        int next = currentPlayingLevel + 1;
        if (next > GlobalData.TotalCatalogLevels)
            next = 1;
        SelectAndLoadLevel(next);
    }

    private void RetryCurrentLevel()
    {
        SelectAndLoadLevel(currentPlayingLevel);
    }

    public void SpawnPlayableArena(int levelNumber)
    {
        currentPlayingLevel = levelNumber;
        if (activeArenaRoot != null)
            Destroy(activeArenaRoot);

        activeArenaRoot = new GameObject($"Arena_Level_{levelNumber}");
        Material floorMat = Mat(new Color(0.26f, 0.32f, 0.40f));
        Material bridgeMat = Mat(new Color(0.42f, 0.34f, 0.24f));
        Material wallMat = Mat(new Color(0.46f, 0.53f, 0.62f));
        Material cubeMat = Mat(new Color(1.0f, 0.80f, 0.16f));

        CreateBox("Платформа_1", new Vector3(0f, 0f, 0f), new Vector3(9f, 0.5f, 9f), Vector3.zero, floorMat);
        CreateBox("Мост", new Vector3(0f, 0f, 8.0f), new Vector3(2.2f, 0.4f, 7.2f), Vector3.zero, bridgeMat);
        CreateBox("Платформа_2", new Vector3(0f, -0.6f, 15.5f), new Vector3(9f, 0.5f, 8.5f), Vector3.zero, floorMat);
        CreateBox("Бортик_З", new Vector3(-4.5f, 0.55f, 0f), new Vector3(0.4f, 1.0f, 9f), Vector3.zero, wallMat);
        CreateBox("Бортик_В", new Vector3(4.5f, 0.55f, 0f), new Vector3(0.4f, 1.0f, 9f), Vector3.zero, wallMat);

        Vector3[] pts =
        {
            new Vector3(-2.2f, 0.9f, -1.5f),
            new Vector3(2.2f, 0.9f, -1.5f),
            new Vector3(-2.2f, 0.9f, 2.0f),
            new Vector3(2.2f, 0.9f, 2.0f),
            new Vector3(0f, 0.9f, 8.0f),
            new Vector3(-2.4f, 0.3f, 15.2f),
            new Vector3(2.4f, 0.3f, 15.2f),
            new Vector3(0f, 0.3f, 17.6f),
        };

        foreach (Vector3 p in pts)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = "Подбираемый";
            c.transform.SetParent(activeArenaRoot.transform, false);
            c.transform.position = p;
            c.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
            c.transform.rotation = Quaternion.Euler(45f, 45f, 45f);
            c.GetComponent<Renderer>().sharedMaterial = cubeMat;
            c.GetComponent<BoxCollider>().isTrigger = true;
            Rigidbody krb = c.AddComponent<Rigidbody>();
            krb.isKinematic = true;
            krb.useGravity = false;
            c.AddComponent<SpinPickup>();
        }

        float t3 = 16f + (levelNumber - 1) * 4f;
        float t2 = 26f + (levelNumber - 1) * 6f;
        hudLevelTitle.text = $"Уровень {levelNumber}";
        hudStarTargets.text = $"★★★ ≤ {t3:0} с   ★★ ≤ {t2:0} с";

        hudRoot.SetActive(true);
        playerBall.gameObject.SetActive(true);
        playerBall.BeginLevel(levelNumber, pts.Length, new Vector3(0f, 1.0f, -2.5f));
    }

    private void CreateBox(string title, Vector3 pos, Vector3 scale, Vector3 euler, Material m)
    {
        GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = title;
        b.transform.SetParent(activeArenaRoot.transform, false);
        b.transform.position = pos;
        b.transform.localScale = scale;
        b.transform.rotation = Quaternion.Euler(euler);
        b.GetComponent<Renderer>().sharedMaterial = m;
    }

    private GameObject MakeRect(string title, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(title);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return go;
    }

    private Text MakeLabel(Transform parent, string content, int size, FontStyle style, Color col, Vector2 pos, Vector2 box)
    {
        GameObject go = MakeRect("Text", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, box);
        Text t = go.AddComponent<Text>();
        t.font = uiFont;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = col;
        t.alignment = TextAnchor.MiddleCenter;
        t.text = content;
        return t;
    }

    private Button MakeButton(Transform parent, string name, string caption, Vector2 pos, Vector2 size, Color bgCol,
        UnityEngine.Events.UnityAction action)
    {
        GameObject go = MakeRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        Image img = go.AddComponent<Image>();
        img.color = bgCol;
        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(action);
        MakeLabel(go.transform, caption, 20, FontStyle.Bold, Color.white, Vector2.zero, size);
        return btn;
    }
}
