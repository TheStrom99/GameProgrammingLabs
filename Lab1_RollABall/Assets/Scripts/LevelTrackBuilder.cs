using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class LevelTrackBuilder : MonoBehaviour
{
    public int currentLevel = 1;
    public const int TotalLevels = 3;

    public Movement playerMovement;
    public FollowBehaviour cameraFollow;
    public Text scoreLabel;
    public Text timerLabel;
    public Text winLabel;
    public Text levelLabel;
    public Text mechanicHintLabel;

    private GameObject trackRoot;
    private Shader litShader;
    private Font uiFont;
    private Vector3 startPos;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitScene()
    {
        if (Object.FindAnyObjectByType<LevelTrackBuilder>() != null)
            return;

        // очищаем стартовую сцену шаблона и собираем игровую сцену лабораторной работы
        foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            Destroy(root);

        GameObject host = new GameObject("GameController");
        host.AddComponent<LevelTrackBuilder>();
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

        SetupEnvironmentAndUI();
        BuildLevel(currentLevel);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) BuildLevel(1);
        if (Input.GetKeyDown(KeyCode.Alpha2)) BuildLevel(2);
        if (Input.GetKeyDown(KeyCode.Alpha3)) BuildLevel(3);
        if (Input.GetKeyDown(KeyCode.R)) RestartCurrentLevel();
    }

    public void RestartCurrentLevel()
    {
        BuildLevel(currentLevel);
    }

    public void LoadNextLevel()
    {
        int next = currentLevel + 1;
        if (next > TotalLevels)
            next = 1;
        BuildLevel(next);
    }

    private Material MakeMat(Color c)
    {
        Material m = new Material(litShader);
        m.color = c;
        if (m.HasProperty("_BaseColor"))
            m.SetColor("_BaseColor", c);
        return m;
    }

    private void SetupEnvironmentAndUI()
    {
        RenderSettings.ambientLight = new Color(0.42f, 0.46f, 0.54f);

        GameObject sunGo = new GameObject("Directional Light");
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.97f, 0.90f);
        sun.intensity = 1.15f;
        sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(48f, -34f, 0f);

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.22f, 0.32f);
        cam.fieldOfView = 54f;
        camGo.transform.rotation = Quaternion.Euler(40f, 0f, 0f);
        cameraFollow = camGo.AddComponent<FollowBehaviour>();
        cameraFollow.offset = new Vector3(0f, 9.2f, -9.8f);

        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = "Сфера";
        sphere.GetComponent<Renderer>().sharedMaterial = MakeMat(new Color(0.18f, 0.58f, 0.95f));
        Rigidbody rb = sphere.AddComponent<Rigidbody>();
        rb.mass = 1.0f;
        rb.linearDamping = 0.35f;
        rb.angularDamping = 0.45f;

        cameraFollow.player = sphere;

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

        // подложки верхней панели для читаемости на фоне сцены
        CreatePanel(canvasGo.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -16f), new Vector2(370f, 74f));
        CreatePanel(canvasGo.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -16f), new Vector2(220f, 52f));

        levelLabel = CreateText(canvasGo.transform, "LevelText", new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(30f, -22f), new Vector2(345f, 32f), 20, TextAnchor.MiddleLeft, new Color(0.82f, 0.92f, 1f));
        scoreLabel = CreateText(canvasGo.transform, "ScoreText", new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(30f, -52f), new Vector2(345f, 30f), 20, TextAnchor.MiddleLeft, Color.white);
        timerLabel = CreateText(canvasGo.transform, "TimerText", new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-30f, -26f), new Vector2(195f, 32f), 21, TextAnchor.MiddleRight, new Color(1f, 0.93f, 0.55f));
        mechanicHintLabel = CreateText(canvasGo.transform, "HintText", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 22f), new Vector2(1120f, 32f), 16, TextAnchor.MiddleCenter, new Color(0.84f, 0.88f, 0.94f));
        winLabel = CreateText(canvasGo.transform, "WinText", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 20f), new Vector2(620f, 120f), 30, TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.35f));

        playerMovement = sphere.AddComponent<Movement>();
        playerMovement.scoreText = scoreLabel;
        playerMovement.timerText = timerLabel;
        playerMovement.winText = winLabel;
        playerMovement.levelText = levelLabel;
        playerMovement.levelBuilder = this;
    }

    private Image CreatePanel(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)
    {
        GameObject go = new GameObject("PanelBg");
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = anchorMin;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        Image img = go.AddComponent<Image>();
        img.color = new Color(0.06f, 0.09f, 0.14f, 0.78f);
        return img;
    }

    private Text CreateText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 anchoredPos, Vector2 size, int fontSize, TextAnchor align, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = anchorMin;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        Text txt = go.AddComponent<Text>();
        txt.font = uiFont;
        txt.fontSize = fontSize;
        txt.alignment = align;
        txt.color = color;
        Shadow sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.75f);
        sh.effectDistance = new Vector2(1.5f, -1.5f);
        return txt;
    }

    public void BuildLevel(int levelIndex)
    {
        currentLevel = Mathf.Clamp(levelIndex, 1, TotalLevels);
        if (trackRoot != null)
            Destroy(trackRoot);

        trackRoot = new GameObject($"Уровень_{currentLevel}");
        GameObject wallsRoot = new GameObject("Стены");
        wallsRoot.transform.SetParent(trackRoot.transform, false);
        GameObject pickupsRoot = new GameObject("Собираемые объекты");
        pickupsRoot.transform.SetParent(trackRoot.transform, false);

        Material floorMat = MakeMat(new Color(0.28f, 0.33f, 0.40f));
        Material floorAltMat = MakeMat(new Color(0.23f, 0.28f, 0.35f));
        Material wallMat = MakeMat(new Color(0.46f, 0.52f, 0.60f));
        Material bridgeMat = MakeMat(new Color(0.44f, 0.35f, 0.25f));
        Material pickupMat = MakeMat(new Color(1.0f, 0.78f, 0.14f));
        Material boostMat = MakeMat(new Color(0.18f, 0.82f, 0.42f));
        Material slowMat = MakeMat(new Color(0.92f, 0.44f, 0.16f));
        Material windMat = MakeMat(new Color(0.35f, 0.80f, 1.0f));

        List<Vector3> pickupCoords = new List<Vector3>();

        if (currentLevel == 1)
        {
            // Уровень 1: стартовая площадка -> наклонный спуск -> промежуточная платформа -> узкий мост -> нижний остров
            startPos = new Vector3(0f, 2.6f, 0f);
            AddPlatform("Старт", new Vector3(0f, 1.8f, 0f), new Vector3(9f, 0.5f, 9f), Vector3.zero, floorMat);
            AddBorderWalls(wallsRoot.transform, new Vector3(0f, 2.35f, 0f), 9f, 9f, wallMat, openNorth: true);

            // наклонный спуск с перепадом высоты с 1.8 до 0.0
            AddPlatform("Наклонный спуск", new Vector3(0f, 0.9f, 8.2f), new Vector3(4.2f, 0.4f, 8.0f),
                new Vector3(13.0f, 0f, 0f), floorAltMat);

            AddPlatform("Средняя площадка", new Vector3(0f, 0f, 15.6f), new Vector3(8.5f, 0.5f, 7.5f), Vector3.zero, floorMat);
            AddSpeedPad(new Vector3(0f, 0.28f, 15.6f), new Vector3(2.8f, 0.08f, 2.4f), 1.65f, boostMat);

            // узкий проход без бортиков (можно упасть вниз)
            AddPlatform("Узкий мост", new Vector3(0f, 0f, 23.8f), new Vector3(1.85f, 0.35f, 9.0f), Vector3.zero, bridgeMat);

            // финальная площадка после ступеньки вниз (перепад высот)
            AddPlatform("Финишная площадка", new Vector3(0f, -1.1f, 32.5f), new Vector3(9.5f, 0.5f, 8.5f), Vector3.zero, floorAltMat);
            AddBorderWalls(wallsRoot.transform, new Vector3(0f, -0.55f, 32.5f), 9.5f, 8.5f, wallMat, openSouth: true);

            pickupCoords.AddRange(new[]
            {
                new Vector3(-2.2f, 2.7f, 1.5f),
                new Vector3(2.2f, 2.7f, 1.5f),
                new Vector3(0f, 1.65f, 8.0f),
                new Vector3(-2.4f, 0.9f, 15.6f),
                new Vector3(2.4f, 0.9f, 15.6f),
                new Vector3(0f, 0.85f, 23.8f),
                new Vector3(-2.5f, -0.2f, 32.8f),
                new Vector3(2.5f, -0.2f, 32.8f),
            });

            levelLabel.text = "Уровень 1 из 3: Каскад";
            mechanicHintLabel.text = "Соберите все кубы. Зелёная плита ускоряет шар; падение с моста перезапускает уровень.";
        }
        else if (currentLevel == 2)
        {
            // Уровень 2: боковой ветер на длинном перешейке + диагональные узкие переходы + замедляющая зона
            startPos = new Vector3(0f, 1.0f, 0f);
            AddPlatform("Старт_2", new Vector3(0f, 0f, 0f), new Vector3(8.5f, 0.5f, 8.0f), Vector3.zero, floorMat);
            AddBorderWalls(wallsRoot.transform, new Vector3(0f, 0.55f, 0f), 8.5f, 8.0f, wallMat, openNorth: true);

            // длинный проход в зоне бокового ветра
            AddPlatform("Ветровой мост", new Vector3(0f, 0f, 10.5f), new Vector3(3.0f, 0.4f, 13.0f), Vector3.zero, bridgeMat);
            AddWindZone(new Vector3(0f, 1.2f, 10.5f), new Vector3(4.5f, 2.5f, 11.5f), Vector3.right, 7.2f, windMat);

            AddPlatform("Поворотный остров", new Vector3(0f, 0f, 20.5f), new Vector3(7.5f, 0.5f, 7.0f), Vector3.zero, floorAltMat);
            AddSpeedPad(new Vector3(1.8f, 0.28f, 20.5f), new Vector3(2.5f, 0.08f, 2.5f), 0.55f, slowMat);

            // наклонный подъём вправо-вперёд и верхняя терраса
            AddPlatform("Подъём", new Vector3(6.5f, 0.95f, 24.5f), new Vector3(7.2f, 0.4f, 3.0f),
                new Vector3(0f, -28f, 14f), floorMat);
            AddPlatform("Верхняя терраса", new Vector3(12.2f, 1.85f, 27.8f), new Vector3(8.5f, 0.5f, 8.5f), Vector3.zero, floorMat);

            pickupCoords.AddRange(new[]
            {
                new Vector3(-2.0f, 0.9f, 1.2f),
                new Vector3(2.0f, 0.9f, 1.2f),
                new Vector3(0f, 0.9f, 7.2f),
                new Vector3(-0.6f, 0.9f, 10.5f),
                new Vector3(0f, 0.9f, 13.8f),
                new Vector3(-2.0f, 0.9f, 20.5f),
                new Vector3(1.8f, 0.9f, 20.5f),
                new Vector3(6.5f, 1.9f, 24.5f),
                new Vector3(10.5f, 2.75f, 28.0f),
                new Vector3(14.0f, 2.75f, 28.0f),
            });

            levelLabel.text = "Уровень 2 из 3: Боковой ветер";
            mechanicHintLabel.text = "Голубые маркеры обозначают зону бокового ветра, оранжевая плита гасит скорость перед подъёмом.";
        }
        else
        {
            // Уровень 3: зигзагообразные узкие балки, трамплинный перепад с ускорителем и встречный ветер
            startPos = new Vector3(0f, 2.5f, 0f);
            AddPlatform("Старт_3", new Vector3(0f, 1.6f, 0f), new Vector3(8.0f, 0.5f, 7.5f), Vector3.zero, floorMat);
            AddSpeedPad(new Vector3(0f, 1.88f, 1.8f), new Vector3(2.6f, 0.08f, 2.6f), 1.85f, boostMat);

            AddPlatform("Узкая балка 1", new Vector3(-3.2f, 1.6f, 8.2f), new Vector3(1.7f, 0.35f, 9.5f),
                new Vector3(0f, -22f, 0f), bridgeMat);
            AddPlatform("Средний уступ", new Vector3(-5.5f, 0.4f, 15.8f), new Vector3(7.0f, 0.5f, 6.5f), Vector3.zero, floorAltMat);

            AddPlatform("Наклонный мост", new Vector3(0.5f, -0.35f, 20.5f), new Vector3(8.5f, 0.38f, 2.2f),
                new Vector3(0f, 32f, -10f), bridgeMat);
            AddWindZone(new Vector3(0.5f, 0.8f, 20.5f), new Vector3(7.5f, 2.4f, 3.6f), Vector3.back, 6.8f, windMat);

            AddPlatform("Нижний зал", new Vector3(6.8f, -1.1f, 25.2f), new Vector3(9.5f, 0.5f, 9.0f), Vector3.zero, floorMat);
            AddSpeedPad(new Vector3(4.5f, -0.82f, 23.5f), new Vector3(2.4f, 0.08f, 2.4f), 0.55f, slowMat);
            AddBorderWalls(wallsRoot.transform, new Vector3(6.8f, -0.55f, 25.2f), 9.5f, 9.0f, wallMat, openSouth: true);

            pickupCoords.AddRange(new[]
            {
                new Vector3(-2.0f, 2.5f, -1.0f),
                new Vector3(2.0f, 2.5f, -1.0f),
                new Vector3(0f, 2.5f, 2.0f),
                new Vector3(-2.6f, 2.45f, 7.2f),
                new Vector3(-4.0f, 2.45f, 10.2f),
                new Vector3(-7.0f, 1.3f, 15.8f),
                new Vector3(-4.0f, 1.3f, 15.8f),
                new Vector3(0.5f, 0.6f, 20.5f),
                new Vector3(4.2f, -0.2f, 23.8f),
                new Vector3(9.2f, -0.2f, 23.8f),
                new Vector3(4.5f, -0.2f, 27.6f),
                new Vector3(9.0f, -0.2f, 27.6f),
            });

            levelLabel.text = "Уровень 3 из 3: Зигзаг";
            mechanicHintLabel.text = "Комбинация узких балок, перепадов высоты, ускоряющих/замедляющих плит и встречного ветра.";
        }

        foreach (Vector3 pos in pickupCoords)
        {
            AddPickup(pickupsRoot.transform, pos, pickupMat);
        }

        playerMovement.fallLimitY = -4.5f;
        playerMovement.transform.position = startPos;
        playerMovement.ResetState(pickupCoords.Count);
    }

    private GameObject AddPlatform(string title, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
    {
        GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
        p.name = title;
        p.transform.SetParent(trackRoot.transform, false);
        p.transform.position = pos;
        p.transform.localScale = scale;
        p.transform.rotation = Quaternion.Euler(euler);
        p.GetComponent<Renderer>().sharedMaterial = mat;
        return p;
    }

    private void AddBorderWalls(Transform parent, Vector3 center, float sizeX, float sizeZ, Material mat,
        bool openNorth = false, bool openSouth = false)
    {
        float t = 0.45f;
        float h = 1.1f;
        if (!openNorth)
            MakeWall(parent, center + new Vector3(0f, 0f, sizeZ * 0.5f), new Vector3(sizeX, h, t), mat);
        if (!openSouth)
            MakeWall(parent, center + new Vector3(0f, 0f, -sizeZ * 0.5f), new Vector3(sizeX, h, t), mat);
        MakeWall(parent, center + new Vector3(-sizeX * 0.5f, 0f, 0f), new Vector3(t, h, sizeZ), mat);
        MakeWall(parent, center + new Vector3(sizeX * 0.5f, 0f, 0f), new Vector3(t, h, sizeZ), mat);
    }

    private void MakeWall(Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cube);
        w.name = "Стена";
        w.transform.SetParent(parent, false);
        w.transform.position = pos;
        w.transform.localScale = scale;
        w.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private void AddPickup(Transform parent, Vector3 pos, Material mat)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "Подбираемый";
        cube.transform.SetParent(parent, false);
        cube.transform.position = pos;
        cube.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
        cube.transform.rotation = Quaternion.Euler(45f, 45f, 45f);
        cube.GetComponent<Renderer>().sharedMaterial = mat;

        BoxCollider col = cube.GetComponent<BoxCollider>();
        col.isTrigger = true;

        Rigidbody krb = cube.AddComponent<Rigidbody>();
        krb.isKinematic = true;
        krb.useGravity = false;

        cube.AddComponent<Rotator>();
    }

    private void AddSpeedPad(Vector3 pos, Vector3 scale, float mult, Material mat)
    {
        GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pad.name = mult > 1f ? "Ускоритель" : "Замедлитель";
        pad.transform.SetParent(trackRoot.transform, false);
        pad.transform.position = pos;
        pad.transform.localScale = scale;
        pad.GetComponent<Renderer>().sharedMaterial = mat;
        pad.GetComponent<BoxCollider>().isTrigger = true;

        SpeedPad sp = pad.AddComponent<SpeedPad>();
        sp.multiplier = mult;
        sp.duration = 2.6f;
    }

    private void AddWindZone(Vector3 pos, Vector3 scale, Vector3 dir, float force, Material postMat)
    {
        GameObject wz = new GameObject("Ветровая зона");
        wz.transform.SetParent(trackRoot.transform, false);
        wz.transform.position = pos;
        BoxCollider bc = wz.AddComponent<BoxCollider>();
        bc.size = scale;
        bc.isTrigger = true;

        WindZoneArea area = wz.AddComponent<WindZoneArea>();
        area.windDirection = dir;
        area.windForce = force;

        // визуальные направляющие полосы ветра над мостом
        for (int i = -1; i <= 1; i++)
        {
            GameObject stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stripe.name = "ИндикаторВетра";
            stripe.transform.SetParent(wz.transform, false);
            stripe.transform.localPosition = new Vector3(0f, -0.7f, i * (scale.z * 0.28f));
            stripe.transform.localScale = new Vector3(2.2f, 0.08f, 0.18f);
            Destroy(stripe.GetComponent<Collider>());
            stripe.GetComponent<Renderer>().sharedMaterial = postMat;
        }
    }
}
