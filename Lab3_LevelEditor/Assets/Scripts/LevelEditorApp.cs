using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class LevelEditorApp : MonoBehaviour
{
    public struct TemplateSpec
    {
        public string typeId;
        public string title;
        public int category;
        public Color baseColor;
        public Color iconAccent;

        public TemplateSpec(string typeId, string title, int category, Color baseColor, Color iconAccent)
        {
            this.typeId = typeId;
            this.title = title;
            this.category = category;
            this.baseColor = baseColor;
            this.iconAccent = iconAccent;
        }
    }

    public Transform levelContainer;
    public Collider workingFloorCollider;
    public InfoPanelController infoPanel;
    public Transform objectListContent;
    public Dropdown categoryDropdown;
    public Text statusBanner;

    private readonly List<GameObject> categoryPanels = new List<GameObject>();
    private readonly List<TemplateSpec> catalog = new List<TemplateSpec>();
    private Camera mainCam;
    private Shader litShader;
    private Font uiFont;
    private Material selectedMat;
    private Material intersectMat;
    private int spawnSerial = 1;

    public string DefaultSavePath => Path.Combine(Application.persistentDataPath, "saved_level_scene.json");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitEditor()
    {
        if (Object.FindAnyObjectByType<LevelEditorApp>() != null)
            return;

        foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            Destroy(root);

        GameObject go = new GameObject("UIBuilder");
        go.AddComponent<LevelEditorApp>();
    }

    private void Start()
    {
        Application.targetFrameRate = 60;
        GlobalEditorData.Objects.Clear();
        EditorCursor.Clear();

        GameObject probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
        litShader = probe.GetComponent<Renderer>().sharedMaterial.shader;
        Destroy(probe);

        uiFont = Font.CreateDynamicFontFromOSFont("Arial", 16);
        if (uiFont == null)
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        selectedMat = MakeMat(new Color(0.98f, 0.84f, 0.20f));
        intersectMat = MakeMat(new Color(0.92f, 0.20f, 0.20f));

        PopulateCatalog();
        Build3DWorkspace();
        BuildEditorUI();
        SwitchCategoryPanel(0);
    }

    private Material MakeMat(Color c)
    {
        Material m = new Material(litShader);
        m.color = c;
        if (m.HasProperty("_BaseColor"))
            m.SetColor("_BaseColor", c);
        return m;
    }

    private void PopulateCatalog()
    {
        // Категория 0: Примитивы
        catalog.Add(new TemplateSpec("Cube", "Куб", 0, new Color(0.32f, 0.58f, 0.86f), new Color(0.42f, 0.68f, 0.96f)));
        catalog.Add(new TemplateSpec("Sphere", "Сфера", 0, new Color(0.28f, 0.72f, 0.56f), new Color(0.38f, 0.84f, 0.66f)));
        catalog.Add(new TemplateSpec("Cylinder", "Цилиндр", 0, new Color(0.76f, 0.54f, 0.30f), new Color(0.88f, 0.66f, 0.40f)));
        catalog.Add(new TemplateSpec("Capsule", "Капсула", 0, new Color(0.64f, 0.44f, 0.82f), new Color(0.74f, 0.56f, 0.92f)));

        // Категория 1: Строения
        catalog.Add(new TemplateSpec("WallBlock", "Стена", 1, new Color(0.62f, 0.64f, 0.68f), new Color(0.74f, 0.76f, 0.80f)));
        catalog.Add(new TemplateSpec("Tower", "Башня", 1, new Color(0.54f, 0.46f, 0.40f), new Color(0.68f, 0.58f, 0.50f)));
        catalog.Add(new TemplateSpec("Arch", "Арка", 1, new Color(0.72f, 0.64f, 0.52f), new Color(0.84f, 0.76f, 0.62f)));
        catalog.Add(new TemplateSpec("Column", "Колонна", 1, new Color(0.78f, 0.78f, 0.82f), new Color(0.88f, 0.88f, 0.92f)));

        // Категория 2: Природа и декор
        catalog.Add(new TemplateSpec("Tree", "Дерево", 2, new Color(0.24f, 0.64f, 0.32f), new Color(0.32f, 0.78f, 0.42f)));
        catalog.Add(new TemplateSpec("Rock", "Валун", 2, new Color(0.46f, 0.48f, 0.52f), new Color(0.58f, 0.60f, 0.64f)));
        catalog.Add(new TemplateSpec("LampPost", "Фонарь", 2, new Color(0.88f, 0.76f, 0.28f), new Color(0.98f, 0.86f, 0.38f)));
    }

    private void Build3DWorkspace()
    {
        RenderSettings.ambientLight = new Color(0.44f, 0.48f, 0.54f);

        GameObject sunGo = new GameObject("Directional Light");
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.15f;
        sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        mainCam = camGo.AddComponent<Camera>();
        mainCam.clearFlags = CameraClearFlags.SolidColor;
        mainCam.backgroundColor = new Color(0.14f, 0.18f, 0.24f);
        mainCam.fieldOfView = 50f;
        camGo.transform.position = new Vector3(0f, 13.5f, -13.5f);
        camGo.transform.rotation = Quaternion.Euler(44f, 0f, 0f);

        levelContainer = new GameObject("Level").transform;

        // рабочая плоскость с BoxCollider для позиционирования объектов по осям X и Z
        GameObject floorGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floorGo.name = "Рабочая плоскость";
        floorGo.transform.position = new Vector3(0f, -0.25f, 0f);
        floorGo.transform.localScale = new Vector3(18f, 0.5f, 18f);
        floorGo.GetComponent<Renderer>().sharedMaterial = MakeMat(new Color(0.24f, 0.29f, 0.35f));
        workingFloorCollider = floorGo.GetComponent<Collider>();

        // координатная сетка на рабочей поверхности
        Material lineMat = MakeMat(new Color(0.31f, 0.37f, 0.44f));
        GameObject gridRoot = new GameObject("GridLines");
        for (int i = -8; i <= 8; i += 2)
        {
            GameObject gx = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gx.transform.SetParent(gridRoot.transform, false);
            gx.transform.position = new Vector3(i, 0.01f, 0f);
            gx.transform.localScale = new Vector3(0.04f, 0.01f, 18f);
            Destroy(gx.GetComponent<Collider>());
            gx.GetComponent<Renderer>().sharedMaterial = lineMat;

            GameObject gz = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gz.transform.SetParent(gridRoot.transform, false);
            gz.transform.position = new Vector3(0f, 0.01f, i);
            gz.transform.localScale = new Vector3(18f, 0.01f, 0.04f);
            Destroy(gz.GetComponent<Collider>());
            gz.GetComponent<Renderer>().sharedMaterial = lineMat;
        }
    }

    private void Update()
    {
        if (mainCam == null)
            return;

        bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        // Задание 5: новый объект следует за курсором мыши до первого нажатия ЛКМ
        if (EditorCursor.IsPlacingNew && EditorCursor.SelectedEntry != null)
        {
            if (TryRaycastFloor(Input.mousePosition, out Vector3 hitPt))
            {
                EditorCursor.SetHorizontalPosition(hitPt);
                infoPanel.RefreshCoordsLabel();
            }

            if (Input.GetMouseButtonDown(0) && !pointerOverUI)
            {
                EditorCursor.IsPlacingNew = false;
                SetStatus($"Объект «{EditorCursor.SelectedEntry.customName}» размещён в сцене.");
            }
            return;
        }

        // выбор и перетаскивание существующих объектов мышью (Selector)
        if (!pointerOverUI && Input.GetMouseButtonDown(0))
        {
            Ray ray = mainCam.ScreenPointToRay(Input.mousePosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, 100f);
            EditableModel hitModel = null;
            float bestDist = float.MaxValue;

            foreach (RaycastHit h in hits)
            {
                EditableModel m = h.collider.GetComponentInParent<EditableModel>();
                if (m != null && h.distance < bestDist)
                {
                    bestDist = h.distance;
                    hitModel = m;
                }
            }

            if (hitModel != null && hitModel.entry != null)
            {
                EditorCursor.Select(hitModel.entry);
                EditorCursor.IsDraggingExisting = true;
                infoPanel.ShowForEntry(hitModel.entry);
                SetStatus($"Выбран объект «{hitModel.entry.customName}». Удерживайте ЛКМ для перемещения по X/Z.");
            }
            else
            {
                EditorCursor.Clear();
                infoPanel.Hide();
                SetStatus("Выделение снято.");
            }
        }

        if (EditorCursor.IsDraggingExisting && Input.GetMouseButton(0) && !pointerOverUI)
        {
            if (TryRaycastFloor(Input.mousePosition, out Vector3 pt))
            {
                EditorCursor.SetHorizontalPosition(pt);
                infoPanel.RefreshCoordsLabel();
            }
        }

        if (Input.GetMouseButtonUp(0))
        {
            EditorCursor.IsDraggingExisting = false;
        }

        // вертикальное перемещение также доступно клавишами Q / E
        if (EditorCursor.SelectedEntry != null && (EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null))
        {
            if (Input.GetKey(KeyCode.E))
                infoPanel.AdjustHeightStep(2.0f * Time.deltaTime);
            if (Input.GetKey(KeyCode.Q))
                infoPanel.AdjustHeightStep(-2.0f * Time.deltaTime);
        }
    }

    public bool TryRaycastFloor(Vector3 screenPos, out Vector3 floorPoint)
    {
        Ray ray = mainCam.ScreenPointToRay(screenPos);
        if (workingFloorCollider != null && workingFloorCollider.Raycast(ray, out RaycastHit hit, 150f))
        {
            floorPoint = new Vector3(
                Mathf.Clamp(hit.point.x, -8.2f, 8.2f),
                0f,
                Mathf.Clamp(hit.point.z, -8.2f, 8.2f));
            return true;
        }
        floorPoint = Vector3.zero;
        return false;
    }

    public SceneObjectEntry CreateSceneObject(string typeId, SavedItemData saved = null, bool followMouseUntilClick = false)
    {
        TemplateSpec spec = catalog.Find(t => t.typeId == typeId);
        if (string.IsNullOrEmpty(spec.typeId))
            spec = catalog[0];

        GameObject obj = InstantiateTemplateGeometry(spec);
        obj.transform.SetParent(levelContainer, false);

        string displayName;
        if (saved != null)
        {
            displayName = saved.name;
            obj.transform.position = saved.position;
            obj.transform.rotation = saved.rotation;
            obj.transform.localScale = saved.scale;
        }
        else
        {
            displayName = $"{spec.title}_{spawnSerial++}";
            float baseY = DefaultElevation(spec.typeId);
            obj.transform.position = new Vector3(0f, baseY, 0f);
        }
        obj.name = displayName;

        EditableModel editable = obj.GetComponent<EditableModel>();
        editable.InitializeMaterials(MakeMat(spec.baseColor), selectedMat, intersectMat);

        // создаём связанную кнопку в списке объектов слева
        GameObject itemBtnGo = MakeRect($"Item_{displayName}", objectListContent,
            new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 34f));
        LayoutElement le = itemBtnGo.AddComponent<LayoutElement>();
        le.preferredHeight = 34f;
        Image itemBg = itemBtnGo.AddComponent<Image>();
        itemBg.color = new Color(0.18f, 0.27f, 0.42f, 0.96f);
        Button itemBtn = itemBtnGo.AddComponent<Button>();
        itemBtn.targetGraphic = itemBg;
        Text itemTxt = MakeText(itemBtnGo.transform, displayName, 15, FontStyle.Normal, Color.white,
            Vector2.zero, new Vector2(190f, 30f), TextAnchor.MiddleLeft);
        itemTxt.rectTransform.anchoredPosition = new Vector2(6f, 0f);

        SceneObjectEntry entry = new SceneObjectEntry(displayName, spec.typeId, obj, itemBtn, itemTxt);
        editable.entry = entry;
        GlobalEditorData.Objects.Add(entry);

        itemBtn.onClick.AddListener(() =>
        {
            EditorCursor.IsPlacingNew = false;
            EditorCursor.Select(entry);
            infoPanel.ShowForEntry(entry);
            SetStatus($"Выбран в списке: «{entry.customName}».");
        });

        if (followMouseUntilClick)
        {
            EditorCursor.Select(entry);
            EditorCursor.IsPlacingNew = true;
            infoPanel.ShowForEntry(entry);
            SetStatus($"Размещение «{entry.customName}»: переместите курсор и нажмите ЛКМ для фиксации.");
        }

        return entry;
    }

    private float DefaultElevation(string typeId)
    {
        switch (typeId)
        {
            case "Cylinder":
            case "Capsule":
            case "Column":
                return 1.0f;
            case "Tower":
            case "Tree":
            case "LampPost":
                return 0.0f;
            case "Arch":
                return 0.0f;
            default:
                return 0.5f;
        }
    }

    private GameObject InstantiateTemplateGeometry(TemplateSpec spec)
    {
        GameObject root;
        if (spec.typeId == "Cube")
        {
            root = GameObject.CreatePrimitive(PrimitiveType.Cube);
        }
        else if (spec.typeId == "Sphere")
        {
            root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        }
        else if (spec.typeId == "Cylinder")
        {
            root = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        }
        else if (spec.typeId == "Capsule")
        {
            root = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        }
        else if (spec.typeId == "WallBlock")
        {
            root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.transform.localScale = new Vector3(2.8f, 1.4f, 0.55f);
        }
        else if (spec.typeId == "Column")
        {
            root = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            root.transform.localScale = new Vector3(0.65f, 1.15f, 0.65f);
        }
        else if (spec.typeId == "Rock")
        {
            root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            root.transform.localScale = new Vector3(1.35f, 0.85f, 1.15f);
        }
        else
        {
            // составные шаблоны: Башня, Арка, Дерево, Фонарь
            root = new GameObject(spec.typeId);
            BoxCollider bc = root.AddComponent<BoxCollider>();

            if (spec.typeId == "Tower")
            {
                bc.center = new Vector3(0f, 1.3f, 0f);
                bc.size = new Vector3(1.4f, 2.6f, 1.4f);
                AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 1.0f, 0f), new Vector3(1.3f, 2.0f, 1.3f));
                AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 2.25f, 0f), new Vector3(1.5f, 0.3f, 1.5f));
            }
            else if (spec.typeId == "Arch")
            {
                bc.center = new Vector3(0f, 1.1f, 0f);
                bc.size = new Vector3(2.6f, 2.2f, 0.7f);
                AddPart(root.transform, PrimitiveType.Cube, new Vector3(-0.95f, 0.95f, 0f), new Vector3(0.5f, 1.9f, 0.6f));
                AddPart(root.transform, PrimitiveType.Cube, new Vector3(0.95f, 0.95f, 0f), new Vector3(0.5f, 1.9f, 0.6f));
                AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 2.0f, 0f), new Vector3(2.5f, 0.45f, 0.65f));
            }
            else if (spec.typeId == "Tree")
            {
                bc.center = new Vector3(0f, 1.25f, 0f);
                bc.size = new Vector3(1.5f, 2.5f, 1.5f);
                AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.6f, 0f), new Vector3(0.35f, 0.6f, 0.35f));
                AddPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 1.75f, 0f), new Vector3(1.55f, 1.45f, 1.55f));
            }
            else
            {
                bc.center = new Vector3(0f, 1.25f, 0f);
                bc.size = new Vector3(0.8f, 2.5f, 0.8f);
                AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.05f, 0f), new Vector3(0.18f, 1.05f, 0.18f));
                AddPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 2.25f, 0f), new Vector3(0.55f, 0.55f, 0.55f));
            }
        }

        // переводим коллайдер в режим триггера и добавляем кинематическое тело для отслеживания пересечений
        foreach (Collider col in root.GetComponentsInChildren<Collider>())
        {
            if (col.gameObject == root)
                col.isTrigger = true;
            else
                Destroy(col);
        }
        Collider rootCol = root.GetComponent<Collider>();
        if (rootCol != null)
            rootCol.isTrigger = true;

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        root.AddComponent<EditableModel>();
        return root;
    }

    private void AddPart(Transform parent, PrimitiveType pt, Vector3 localPos, Vector3 localScale)
    {
        GameObject part = GameObject.CreatePrimitive(pt);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
    }

    public void SwitchCategoryPanel(int index)
    {
        for (int i = 0; i < categoryPanels.Count; i++)
        {
            categoryPanels[i].SetActive(i == index);
        }
    }

    public void SaveSceneToJson(string customPath = null)
    {
        string path = string.IsNullOrEmpty(customPath) ? DefaultSavePath : customPath;
        SavedSceneContainer container = new SavedSceneContainer();
        foreach (SceneObjectEntry entry in GlobalEditorData.Objects)
        {
            if (entry.instance == null)
                continue;
            Transform tr = entry.instance.transform;
            container.list.Add(new SavedItemData
            {
                name = entry.customName,
                type = entry.typeId,
                position = tr.position,
                rotation = tr.rotation,
                scale = tr.localScale,
            });
        }

        string json = JsonUtility.ToJson(container, true);
        File.WriteAllText(path, json);
        SetStatus($"Сцена сохранена ({container.list.Count} объ.): {Path.GetFileName(path)}");
    }

    public void LoadSceneFromJson(string customPath = null)
    {
        string path = string.IsNullOrEmpty(customPath) ? DefaultSavePath : customPath;
        if (!File.Exists(path))
        {
            SetStatus("Файл сохранения не найден.");
            return;
        }

        string json = File.ReadAllText(path);
        SavedSceneContainer container = JsonUtility.FromJson<SavedSceneContainer>(json);
        ClearScene();

        if (container != null && container.list != null)
        {
            foreach (SavedItemData item in container.list)
            {
                CreateSceneObject(item.type, item, followMouseUntilClick: false);
            }
            SetStatus($"Сцена загружена из файла ({container.list.Count} объ.).");
        }
    }

    public void ClearScene()
    {
        EditorCursor.Clear();
        infoPanel.Hide();

        foreach (SceneObjectEntry entry in GlobalEditorData.Objects)
        {
            if (entry.listButton != null)
                Destroy(entry.listButton.gameObject);
            if (entry.instance != null)
                Destroy(entry.instance);
        }
        GlobalEditorData.Objects.Clear();
    }

    private void SetStatus(string msg)
    {
        if (statusBanner != null)
            statusBanner.text = msg;
    }

    private void BuildEditorUI()
    {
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

        // верхняя панель: заголовок, кнопки «Сохранить», «Загрузить», «Очистить»
        GameObject topBar = MakeRect("TopBar", canvasGo.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, -26f), new Vector2(0f, 52f));
        topBar.AddComponent<Image>().color = new Color(0.08f, 0.12f, 0.19f, 0.96f);

        Text appTitle = MakeText(topBar.transform, "РЕДАКТОР ТРЁХМЕРНЫХ СЦЕН", 20, FontStyle.Bold,
            new Color(0.94f, 0.84f, 0.32f), new Vector2(-410f, 0f), new Vector2(400f, 40f), TextAnchor.MiddleLeft);

        MakeButton(topBar.transform, "BtnSave", "Сохранить", new Vector2(235f, 0f), new Vector2(130f, 36f),
            new Color(0.18f, 0.54f, 0.34f), () => SaveSceneToJson());
        MakeButton(topBar.transform, "BtnLoad", "Загрузить", new Vector2(375f, 0f), new Vector2(130f, 36f),
            new Color(0.20f, 0.44f, 0.70f), () => LoadSceneFromJson());
        MakeButton(topBar.transform, "BtnClear", "Очистить", new Vector2(515f, 0f), new Vector2(130f, 36f),
            new Color(0.58f, 0.24f, 0.26f), () => { ClearScene(); SetStatus("Сцена очищена."); });

        // левая панель: список добавленных объектов
        GameObject leftPanel = MakeRect("LeftObjectList", canvasGo.transform, new Vector2(0f, 0f), new Vector2(0f, 1f),
            new Vector2(122f, -26f), new Vector2(236f, -64f));
        leftPanel.AddComponent<Image>().color = new Color(0.09f, 0.14f, 0.22f, 0.93f);

        MakeText(leftPanel.transform, "Список объектов сцены", 17, FontStyle.Bold, Color.white,
            new Vector2(0f, 294f), new Vector2(216f, 30f), TextAnchor.MiddleCenter);

        GameObject listViewport = MakeRect("ListViewport", leftPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -14f), new Vector2(214f, 575f));
        listViewport.AddComponent<Image>().color = new Color(0.06f, 0.09f, 0.15f, 0.90f);
        listViewport.AddComponent<Mask>().showMaskGraphic = true;

        GameObject listContent = MakeRect("ListContent", listViewport.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
            Vector2.zero, new Vector2(0f, 560f));
        listContent.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
        VerticalLayoutGroup vlgList = listContent.AddComponent<VerticalLayoutGroup>();
        vlgList.spacing = 5f;
        vlgList.padding = new RectOffset(6, 6, 6, 6);
        vlgList.childForceExpandWidth = true;
        vlgList.childForceExpandHeight = false;
        vlgList.childControlWidth = true;
        vlgList.childControlHeight = true;
        ContentSizeFitter csf = listContent.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect listScroll = listViewport.AddComponent<ScrollRect>();
        listScroll.content = listContent.GetComponent<RectTransform>();
        listScroll.viewport = listViewport.GetComponent<RectTransform>();
        listScroll.horizontal = false;
        listScroll.vertical = true;
        objectListContent = listContent.transform;

        // правая панель: Dropdown переключения категорий + 3 панели шаблонов объектов
        GameObject rightPanel = MakeRect("RightTemplatesPanel", canvasGo.transform, new Vector2(1f, 0f), new Vector2(1f, 1f),
            new Vector2(-132f, -26f), new Vector2(256f, -64f));
        rightPanel.AddComponent<Image>().color = new Color(0.09f, 0.14f, 0.22f, 0.93f);

        MakeText(rightPanel.transform, "Категория шаблонов", 17, FontStyle.Bold, Color.white,
            new Vector2(0f, 294f), new Vector2(232f, 28f), TextAnchor.MiddleCenter);

        categoryDropdown = BuildDropdown(rightPanel.transform, new Vector2(0f, 256f), new Vector2(232f, 36f),
            new List<string> { "Примитивы", "Строения", "Природа и декор" });
        categoryDropdown.onValueChanged.AddListener(SwitchCategoryPanel);

        for (int cat = 0; cat < 3; cat++)
        {
            GameObject catPanel = MakeRect($"CategoryPanel_{cat}", rightPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -34f), new Vector2(234f, 520f));
            catPanel.AddComponent<Image>().color = new Color(0.06f, 0.09f, 0.15f, 0.90f);
            VerticalLayoutGroup vlg = catPanel.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            foreach (TemplateSpec spec in catalog)
            {
                if (spec.category != cat)
                    continue;
                string capturedType = spec.typeId;
                CreateTemplateButton(catPanel.transform, spec, () =>
                {
                    CreateSceneObject(capturedType, null, followMouseUntilClick: true);
                });
            }

            categoryPanels.Add(catPanel);
        }

        // нижняя информационная панель выбранного объекта (переименование, вращение, высота Y, удаление)
        BuildInfoPanel(canvasGo.transform);

        // строка состояния
        GameObject statusBg = MakeRect("StatusBar", canvasGo.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(-5f, -72f), new Vector2(730f, 32f));
        statusBg.AddComponent<Image>().color = new Color(0.06f, 0.10f, 0.17f, 0.84f);
        statusBanner = MakeText(statusBg.transform,
            "Выберите шаблон справа для добавления объекта (фиксация первым нажатием ЛКМ).",
            15, FontStyle.Normal, new Color(0.84f, 0.91f, 1f), Vector2.zero, new Vector2(710f, 28f), TextAnchor.MiddleCenter);
    }

    private void CreateTemplateButton(Transform parent, TemplateSpec spec, UnityEngine.Events.UnityAction onClick)
    {
        GameObject row = MakeRect($"Tpl_{spec.typeId}", parent, Vector2.zero, Vector2.right, Vector2.zero, new Vector2(0f, 56f));
        LayoutElement le = row.AddComponent<LayoutElement>();
        le.preferredHeight = 56f;

        Image bg = row.AddComponent<Image>();
        bg.color = new Color(0.16f, 0.24f, 0.38f, 0.98f);
        Button btn = row.AddComponent<Button>();
        btn.targetGraphic = bg;
        btn.onClick.AddListener(onClick);

        // пиктограмма объекта
        GameObject iconFrame = MakeRect("Icon", row.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(32f, 0f), new Vector2(40f, 40f));
        Image iconImg = iconFrame.AddComponent<Image>();
        iconImg.sprite = BuildIconSprite(spec.typeId, spec.iconAccent);

        Text lbl = MakeText(row.transform, spec.title, 17, FontStyle.Bold, Color.white,
            new Vector2(24f, 0f), new Vector2(146f, 40f), TextAnchor.MiddleLeft);
    }

    private Sprite BuildIconSprite(string typeId, Color accent)
    {
        const int S = 48;
        Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        Color bg = new Color(0.08f, 0.12f, 0.20f, 1f);
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float nx = (x - S * 0.5f) / (S * 0.36f);
                float ny = (y - S * 0.5f) / (S * 0.36f);
                bool inside;
                if (typeId == "Sphere" || typeId == "Rock" || typeId == "Tree")
                    inside = (nx * nx + ny * ny) <= 1f;
                else if (typeId == "Cylinder" || typeId == "Column" || typeId == "LampPost")
                    inside = Mathf.Abs(nx) <= 0.55f && Mathf.Abs(ny) <= 0.92f;
                else
                    inside = Mathf.Abs(nx) <= 0.85f && Mathf.Abs(ny) <= 0.85f;

                tex.SetPixel(x, y, inside ? accent : bg);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f));
    }

    private void BuildInfoPanel(Transform canvas)
    {
        GameObject panel = MakeRect("InfoPanel", canvas, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-5f, 92f), new Vector2(730f, 168f));
        panel.AddComponent<Image>().color = new Color(0.09f, 0.14f, 0.23f, 0.96f);

        infoPanel = gameObject.AddComponent<InfoPanelController>();
        infoPanel.panelRoot = panel;

        MakeText(panel.transform, "ИНФОРМАЦИОННАЯ ПАНЕЛЬ ОБЪЕКТА", 16, FontStyle.Bold,
            new Color(0.95f, 0.84f, 0.32f), new Vector2(-190f, 64f), new Vector2(330f, 24f), TextAnchor.MiddleLeft);

        infoPanel.typeLabelText = MakeText(panel.transform, "Шаблон: Cube", 15, FontStyle.Normal,
            new Color(0.78f, 0.86f, 0.96f), new Vector2(90f, 64f), new Vector2(200f, 24f), TextAnchor.MiddleLeft);

        infoPanel.coordsLabelText = MakeText(panel.transform, "Координаты: (0.0; 0.50; 0.0)", 15, FontStyle.Normal,
            new Color(0.78f, 0.86f, 0.96f), new Vector2(245f, 64f), new Vector2(230f, 24f), TextAnchor.MiddleRight);

        // Задание 2: поле переименования выбранного объекта (InputField)
        MakeText(panel.transform, "Имя объекта:", 16, FontStyle.Normal, Color.white,
            new Vector2(-295f, 24f), new Vector2(120f, 28f), TextAnchor.MiddleLeft);
        infoPanel.nameInputField = BuildInputField(panel.transform, new Vector2(-120f, 24f), new Vector2(215f, 32f));
        infoPanel.nameInputField.onValueChanged.AddListener(infoPanel.OnNameEdited);

        // Задание 3: вращение выбранного объекта (Slider)
        infoPanel.rotationValueText = MakeText(panel.transform, "Поворот Y: 0°", 15, FontStyle.Normal, Color.white,
            new Vector2(-280f, -20f), new Vector2(150f, 26f), TextAnchor.MiddleLeft);
        infoPanel.rotationSlider = BuildSlider(panel.transform, new Vector2(-85f, -20f), new Vector2(220f, 22f), 0f, 360f);
        infoPanel.rotationSlider.onValueChanged.AddListener(infoPanel.OnRotationSliderChanged);

        // Задание 4: перемещение выбранного объекта по вертикали (Slider + кнопки шага)
        infoPanel.heightValueText = MakeText(panel.transform, "Высота Y: 0.50 м", 15, FontStyle.Normal, Color.white,
            new Vector2(-280f, -58f), new Vector2(150f, 26f), TextAnchor.MiddleLeft);
        infoPanel.heightSlider = BuildSlider(panel.transform, new Vector2(-85f, -58f), new Vector2(220f, 22f), 0f, 5.5f);
        infoPanel.heightSlider.onValueChanged.AddListener(infoPanel.OnHeightSliderChanged);

        MakeButton(panel.transform, "BtnUpY", "Вверх (+Y)", new Vector2(125f, -20f), new Vector2(115f, 32f),
            new Color(0.20f, 0.44f, 0.68f), () => infoPanel.AdjustHeightStep(0.5f));
        MakeButton(panel.transform, "BtnDownY", "Вниз (-Y)", new Vector2(125f, -58f), new Vector2(115f, 32f),
            new Color(0.20f, 0.44f, 0.68f), () => infoPanel.AdjustHeightStep(-0.5f));

        MakeButton(panel.transform, "BtnDeleteObj", "Удалить объект", new Vector2(275f, -38f), new Vector2(155f, 52f),
            new Color(0.66f, 0.22f, 0.24f), infoPanel.DeleteSelected);

        panel.SetActive(false);
    }

    private InputField BuildInputField(Transform parent, Vector2 pos, Vector2 size)
    {
        GameObject go = MakeRect("NameInputField", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        Image bg = go.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.08f, 0.14f, 1f);

        Text txt = MakeText(go.transform, "", 16, FontStyle.Normal, Color.white, Vector2.zero,
            size - new Vector2(16f, 6f), TextAnchor.MiddleLeft);
        Text placeholder = MakeText(go.transform, "Введите имя...", 15, FontStyle.Italic,
            new Color(0.55f, 0.62f, 0.72f), Vector2.zero, size - new Vector2(16f, 6f), TextAnchor.MiddleLeft);

        InputField input = go.AddComponent<InputField>();
        input.targetGraphic = bg;
        input.textComponent = txt;
        input.placeholder = placeholder;
        return input;
    }

    private Slider BuildSlider(Transform parent, Vector2 pos, Vector2 size, float min, float max)
    {
        GameObject root = MakeRect("Slider", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        root.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.14f, 1f);

        GameObject fillArea = MakeRect("Fill Area", root.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-10f, -8f));
        GameObject fill = MakeRect("Fill", fillArea.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = new Color(0.24f, 0.58f, 0.88f, 1f);

        GameObject handleArea = MakeRect("Handle Slide Area", root.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-12f, 0f));
        GameObject handle = MakeRect("Handle", handleArea.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(14f, 0f));
        Image handleImg = handle.AddComponent<Image>();
        handleImg.color = new Color(0.92f, 0.95f, 1f, 1f);

        Slider sl = root.AddComponent<Slider>();
        sl.minValue = min;
        sl.maxValue = max;
        sl.fillRect = fill.GetComponent<RectTransform>();
        sl.handleRect = handle.GetComponent<RectTransform>();
        sl.targetGraphic = handleImg;
        return sl;
    }

    private Dropdown BuildDropdown(Transform parent, Vector2 pos, Vector2 size, List<string> options)
    {
        GameObject root = MakeRect("CategoryDropdown", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        Image rootBg = root.AddComponent<Image>();
        rootBg.color = new Color(0.16f, 0.28f, 0.46f, 1f);

        Text captionText = MakeText(root.transform, options[0], 16, FontStyle.Bold, Color.white,
            new Vector2(-10f, 0f), size - new Vector2(34f, 4f), TextAnchor.MiddleLeft);
        MakeText(root.transform, "▼", 14, FontStyle.Bold, new Color(0.85f, 0.92f, 1f),
            new Vector2(size.x * 0.5f - 18f, 0f), new Vector2(24f, 24f), TextAnchor.MiddleCenter);

        GameObject template = MakeRect("Template", root.transform, new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0f, -2f), new Vector2(0f, 120f));
        template.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
        template.AddComponent<Image>().color = new Color(0.10f, 0.16f, 0.28f, 0.98f);
        ScrollRect sr = template.AddComponent<ScrollRect>();

        GameObject viewport = MakeRect("Viewport", template.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        viewport.AddComponent<Image>().color = new Color(0.10f, 0.16f, 0.28f, 1f);
        viewport.AddComponent<Mask>().showMaskGraphic = true;

        GameObject content = MakeRect("Content", viewport.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
            Vector2.zero, new Vector2(0f, 36f));
        content.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);

        GameObject item = MakeRect("Item", content.transform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
            Vector2.zero, new Vector2(0f, 34f));
        Toggle itemToggle = item.AddComponent<Toggle>();
        Image itemBg = item.AddComponent<Image>();
        itemBg.color = new Color(0.16f, 0.26f, 0.42f, 1f);
        itemToggle.targetGraphic = itemBg;

        Text itemLabel = MakeText(item.transform, "Option", 15, FontStyle.Normal, Color.white,
            new Vector2(6f, 0f), new Vector2(size.x - 20f, 30f), TextAnchor.MiddleLeft);

        sr.content = content.GetComponent<RectTransform>();
        sr.viewport = viewport.GetComponent<RectTransform>();
        sr.horizontal = false;
        sr.vertical = true;

        Dropdown dd = root.AddComponent<Dropdown>();
        dd.targetGraphic = rootBg;
        dd.template = template.GetComponent<RectTransform>();
        dd.captionText = captionText;
        dd.itemText = itemLabel;
        dd.ClearOptions();
        dd.AddOptions(options);
        template.SetActive(false);

        return dd;
    }

    private GameObject MakeRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return go;
    }

    private Text MakeText(Transform parent, string str, int size, FontStyle style, Color col,
        Vector2 pos, Vector2 box, TextAnchor align)
    {
        GameObject go = MakeRect("Label", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, box);
        Text t = go.AddComponent<Text>();
        t.font = uiFont;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = col;
        t.alignment = align;
        t.text = str;
        return t;
    }

    private Button MakeButton(Transform parent, string name, string caption, Vector2 pos, Vector2 size,
        Color col, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = MakeRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        Image img = go.AddComponent<Image>();
        img.color = col;
        Button b = go.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(onClick);
        MakeText(go.transform, caption, 15, FontStyle.Bold, Color.white, Vector2.zero, size, TextAnchor.MiddleCenter);
        return b;
    }
}
