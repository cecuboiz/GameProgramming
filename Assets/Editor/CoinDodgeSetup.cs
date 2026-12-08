using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Editor tools: Unity menu  Tools > CoinDodge.
// They build scenes inside Unity, so scene files are never edited from outside.
public static class CoinDodgeSetup
{
    const string GameScene = "Assets/Scenes/SampleScene.unity";
    const string MenuScene = "Assets/Scenes/MainMenu.unity";
    const string PrefabDir = "Assets/RPG Monster DUO PBR Polyart/Prefabs/PolyartDefault/";
    const string TurtlePrefab = PrefabDir + "TurtleShellPolyart.prefab";
    const string SlimePrefab = PrefabDir + "SlimePolyart.prefab";

    const string TitlePlaceholder = "GAME TITLE";

    static readonly Color Background = new Color(0.11f, 0.14f, 0.22f);
    static readonly Color TitleColor = new Color(1f, 0.85f, 0.2f);
    static readonly Color ButtonNormal = new Color(0.12f, 0.16f, 0.28f, 0.92f);
    static readonly Color ButtonHighlight = new Color(1f, 0.62f, 0.15f, 1f);
    static readonly Color ButtonPressed = new Color(0.8f, 0.45f, 0.1f, 1f);
    static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.65f);

    // ------------------------------------------------------------------ #05

    [MenuItem("Tools/CoinDodge/1. Setup Monster Models (#05)")]
    static void SetupMonsterModels()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(GameScene);

        bool ok = AssignModel("Player", TurtlePrefab) & AssignModel("Enemy", SlimePrefab);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorUtility.DisplayDialog("CoinDodge",
            ok ? "Player = TurtleShell, Enemy = Slime. Scene saved." : "Something was missing, see Console.", "OK");
    }

    static bool AssignModel(string objectName, string prefabPath)
    {
        var go = GameObject.Find(objectName);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (go == null) { Debug.LogError("Not found in scene: " + objectName); return false; }
        if (prefab == null) { Debug.LogError("Prefab not found: " + prefabPath); return false; }

        var model = go.GetComponent<CharacterModel>();
        if (model == null) model = Undo.AddComponent<CharacterModel>(go);
        Undo.RecordObject(model, "Assign model");
        model.modelPrefab = prefab;
        EditorUtility.SetDirty(model);
        return true;
    }

    // ------------------------------------------------------------------ #06

    [MenuItem("Tools/CoinDodge/2. Build Main Menu (#06)")]
    static void BuildMainMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Camera + light
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
        camGo.transform.position = new Vector3(0, 1.6f, -7f);
        camGo.transform.LookAt(new Vector3(0, 1.1f, 0));

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(45, 20, 0);

        // Stage + big turtle on the left
        var stage = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stage.name = "Stage";
        stage.transform.position = new Vector3(-2.3f, -0.05f, 0);
        stage.transform.localScale = new Vector3(3.2f, 0.05f, 3.2f);
        stage.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("Assets/Materials/MenuStage.mat", new Color(0.25f, 0.55f, 0.4f));

        Transform turtle = null;
        var turtlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TurtlePrefab);
        if (turtlePrefab != null)
        {
            var t = (GameObject)PrefabUtility.InstantiatePrefab(turtlePrefab);
            t.name = "Turtle (showcase)";
            t.transform.position = new Vector3(-2.3f, 0, 0);
            t.transform.rotation = Quaternion.Euler(0, 160, 0);
            t.transform.localScale = Vector3.one * 2.2f;
            turtle = t.transform;
        }
        else Debug.LogError("Turtle prefab not found: " + TurtlePrefab);

        // UI
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var canvas = canvasGo.transform;

        var menu = canvasGo.AddComponent<MainMenu>();
        menu.showcaseModel = turtle;

        var title = CreateText(canvas, "Title", TitlePlaceholder, 110, TitleColor, new Vector2(430, 340), new Vector2(1100, 180));
        title.fontStyle = FontStyle.Bold;
        var outline = title.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0, 0, 0, 0.8f);
        outline.effectDistance = new Vector2(4, -4);

        // Main buttons
        var main = CreateEmptyPanel(canvas, "Main Panel");
        AddButton(main, "NEW GAME", new Vector2(430, 130), menu.NewGame);
        AddButton(main, "UNLOCK FULL GAME", new Vector2(430, 10), menu.OpenUnlock);
        AddButton(main, "SETTINGS", new Vector2(430, -110), menu.OpenSettings);
        AddButton(main, "CREDITS", new Vector2(430, -230), menu.OpenCredits);
        menu.mainPanel = main.gameObject;

        // Unlock full game
        var unlock = CreateBoxPanel(canvas, "Unlock Panel", "FULL GAME", menu);
        CreateText(unlock, "Body",
            "More worlds, more monsters\nand new ball evolutions\nare coming in the full version!\n\nStay tuned.",
            36, Color.white, new Vector2(0, 20), new Vector2(680, 320));
        menu.unlockPanel = unlock.gameObject;

        // Settings
        var settings = CreateBoxPanel(canvas, "Settings Panel", "SETTINGS", menu);
        CreateText(settings, "Volume Label", "Master Volume", 36, Color.white, new Vector2(0, 120), new Vector2(600, 60));
        var res = UiResources();
        var sliderGo = DefaultControls.CreateSlider(res);
        sliderGo.transform.SetParent(settings, false);
        SetRect(sliderGo.GetComponent<RectTransform>(), new Vector2(0, 60), new Vector2(500, 30));
        var slider = sliderGo.GetComponent<Slider>();
        slider.minValue = 0; slider.maxValue = 1; slider.value = 1;
        UnityEventTools.AddPersistentListener(slider.onValueChanged, new UnityAction<float>(menu.SetVolume));
        menu.volumeSlider = slider;

        var toggleGo = DefaultControls.CreateToggle(res);
        toggleGo.name = "Fullscreen Toggle";
        toggleGo.transform.SetParent(settings, false);
        SetRect(toggleGo.GetComponent<RectTransform>(), new Vector2(0, -40), new Vector2(200, 25));
        toggleGo.transform.localScale = Vector3.one * 2f;
        var label = toggleGo.GetComponentInChildren<Text>();
        label.text = "Fullscreen";
        label.color = Color.white;
        label.fontSize = 18;
        var toggle = toggleGo.GetComponent<Toggle>();
        UnityEventTools.AddPersistentListener(toggle.onValueChanged, new UnityAction<bool>(menu.SetFullscreen));
        menu.fullscreenToggle = toggle;
        menu.settingsPanel = settings.gameObject;

        // Credits
        var credits = CreateBoxPanel(canvas, "Credits Panel", "CREDITS", menu);
        CreateText(credits, "Body",
            "Game Design & Development\n(your name)\n\n" +
            "3D Monsters\nRPG Monster Duo PBR Polyart - Dungeon Mason\n\n" +
            "Made with Unity 6\nAI assistant: Claude (Anthropic)",
            30, Color.white, new Vector2(0, 10), new Vector2(700, 360));
        menu.creditsPanel = credits.gameObject;

        unlock.gameObject.SetActive(false);
        settings.gameObject.SetActive(false);
        credits.gameObject.SetActive(false);

        EditorSceneManager.SaveScene(scene, MenuScene);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScene, true),
            new EditorBuildSettingsScene(GameScene, true),
        };

        EditorUtility.DisplayDialog("CoinDodge", "Main menu built and saved:\n" + MenuScene + "\n\nBuild order: MainMenu -> SampleScene", "OK");
    }

    // ------------------------------------------------------------------ helpers

    static Material GetOrCreateMaterial(string path, Color color)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            AssetDatabase.CreateFolder("Assets", "Materials");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        mat = new Material(shader);
        mat.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static DefaultControls.Resources UiResources()
    {
        return new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
        };
    }

    static void SetRect(RectTransform rt, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    static Text CreateText(Transform parent, string name, string content, int size, Color color, Vector2 position, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        SetRect(go.GetComponent<RectTransform>(), position, box);
        var text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    static Transform CreateEmptyPanel(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return go.transform;
    }

    // Dark box on the right side with a header and a BACK button.
    static Transform CreateBoxPanel(Transform parent, string name, string header, MainMenu menu)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        SetRect(go.GetComponent<RectTransform>(), new Vector2(430, -60), new Vector2(780, 580));
        var img = go.GetComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        img.type = Image.Type.Sliced;
        img.color = PanelColor;

        var h = CreateText(go.transform, "Header", header, 56, TitleColor, new Vector2(0, 230), new Vector2(700, 80));
        h.fontStyle = FontStyle.Bold;
        AddButton(go.transform, "BACK", new Vector2(0, -225), menu.ShowMain, new Vector2(300, 80));
        return go.transform;
    }

    static Button AddButton(Transform parent, string label, Vector2 position, UnityAction onClick, Vector2? size = null)
    {
        var go = DefaultControls.CreateButton(UiResources());
        go.name = label + " Button";
        go.transform.SetParent(parent, false);
        SetRect(go.GetComponent<RectTransform>(), position, size ?? new Vector2(580, 95));

        go.GetComponent<Image>().color = Color.white;
        var button = go.GetComponent<Button>();
        var colors = button.colors;
        colors.normalColor = ButtonNormal;
        colors.highlightedColor = ButtonHighlight;
        colors.selectedColor = ButtonNormal;
        colors.pressedColor = ButtonPressed;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        var text = go.GetComponentInChildren<Text>();
        text.text = label;
        text.fontSize = 42;
        text.fontStyle = FontStyle.Bold;
        text.color = Color.white;

        UnityEventTools.AddPersistentListener(button.onClick, onClick);
        return button;
    }
}
