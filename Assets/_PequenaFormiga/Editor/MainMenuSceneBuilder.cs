using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Gera a cena MainMenu (tela de início) do zero e a coloca como primeira cena do build.
/// Menu: Pequena Formiga/Demo/Criar Tela de Início. Rodar de novo recria a cena.
///
/// O fundo é um pequeno diorama: a formiga em primeiro plano, cercada de grama, pedras
/// e árvores gigantes do KayKit — a "perspectiva do minúsculo" do GDD.
/// </summary>
public static class MainMenuSceneBuilder
{
    public const string ScenePath = "Assets/_PequenaFormiga/Scenes/MainMenu.unity";
    private const string FormigaPrefab = "Assets/_PequenaFormiga/Prefabs/Formiga.prefab";
    private const string ForestPrefabs = "Assets/_PequenaFormiga/Prefabs/Environment/Forest";
    private const string GroundMaterialPath = "Assets/_PequenaFormiga/Materials/Environment/MenuGround.mat";

    // Fontes da interface (nome do .ttf em Art/UI/Fonts). Vazio = LiberationSans padrão.
    public const string DefaultTitleFont = "LuckiestGuy-Regular";
    public const string DefaultBodyFont = "Baloo2-Variable";
    private static TMP_FontAsset titleFont, bodyFont;

    private static readonly Color Cream = new Color(1f, 0.96f, 0.86f);
    private static readonly Color Accent = new Color(1f, 0.78f, 0.25f);

    [MenuItem("Pequena Formiga/Demo/Criar Tela de Início")]
    public static void BuildMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
        EditorSceneManager.OpenScene(ScenePath);
    }

    public static void BuildBatch()
    {
        Build();
        if (System.Environment.GetEnvironmentVariable("PF_DEBUG") == "1")
        {
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                Debug.Log($"[MenuDebug] R {GetPath(r.transform)} size={r.bounds.size} center={r.bounds.center} mat={(r.sharedMaterial ? r.sharedMaterial.name : "null")}");
            foreach (var t in Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None))
                Debug.Log($"[MenuDebug] T {t.name} font={(t.font ? t.font.name : "null")} mat={(t.fontSharedMaterial ? t.fontSharedMaterial.name : "null")} verts={t.textInfo?.characterCount}");
        }
        // Caminho da prévia pode vir da variável de ambiente (usado na automação).
        string preview = System.Environment.GetEnvironmentVariable("PF_PREVIEW_PATH");
        CaptureScreenshot(string.IsNullOrEmpty(preview) ? Path.GetFullPath("Logs/MainMenu_preview.png") : preview);
        EditorApplication.Exit(0);
    }

    private static void Build()
    {
        string tf = System.Environment.GetEnvironmentVariable("PF_FONT_TITLE") ?? DefaultTitleFont;
        string bf = System.Environment.GetEnvironmentVariable("PF_FONT_BODY") ?? DefaultBodyFont;
        titleFont = string.IsNullOrEmpty(tf) ? null : UIFontAssets.GetOrCreate(tf);
        bodyFont = string.IsNullOrEmpty(bf) ? null : UIFontAssets.GetOrCreate(bf);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var ant = CreateAnt();
        float h = GetBounds(ant).size.y; // altura da formiga: unidade de medida do diorama
        float r = Mathf.Max(GetBounds(ant).size.x, GetBounds(ant).size.z);

        CreateLighting();
        CreateGround(ant.transform.position, h);
        var cam = CreateCamera(ant.transform, h, r);
        CreateScenery(ant.transform.position, h, cam.transform.position);
        CreateUI(cam);
        Canvas.ForceUpdateCanvases();
        foreach (var t in Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None)) t.ForceMeshUpdate();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildAsFirst(ScenePath);
        Debug.Log($"[MainMenuSceneBuilder] Cena criada em {ScenePath} (altura da formiga: {h:F3})");
    }

    // ------------------------------------------------------------------ Formiga

    private static GameObject CreateAnt()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FormigaPrefab);
        var ant = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        PrefabUtility.UnpackPrefabInstance(ant, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        ant.name = "Formiga (decoração)";

        // Só o visual: tira scripts, física e colisão para ela não reagir ao teclado no menu.
        foreach (var mb in ant.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
        foreach (var rb in ant.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
        foreach (var col in ant.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
        foreach (var anim in ant.GetComponentsInChildren<Animator>(true)) anim.applyRootMotion = false;

        ant.transform.position = Vector3.zero;
        ant.transform.rotation = Quaternion.Euler(0f, 140f, 0f);
        // Apoia a formiga no chão (y = 0).
        var b = GetBounds(ant);
        ant.transform.position += Vector3.up * (-b.min.y);
        return ant;
    }

    // ------------------------------------------------------------------ Cenário

    private static void CreateLighting()
    {
        var sun = new GameObject("Sol").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.92f, 0.78f);
        sun.intensity = 1.3f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(38f, -35f, 0f);

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.86f);
        RenderSettings.ambientEquatorColor = new Color(0.50f, 0.58f, 0.44f);
        RenderSettings.ambientGroundColor = new Color(0.26f, 0.24f, 0.18f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.70f, 0.80f, 0.74f);
        RenderSettings.skybox = null;
    }

    private static void CreateGround(Vector3 center, float h)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, GroundMaterialPath);
        }
        mat.SetColor("_BaseColor", new Color(0.33f, 0.47f, 0.22f));
        mat.SetFloat("_Smoothness", 0f);
        mat.SetFloat("_SpecularHighlights", 0f);
        mat.SetFloat("_EnvironmentReflections", 0f);
        mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        EditorUtility.SetDirty(mat);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Chão";
        Object.DestroyImmediate(ground.GetComponent<Collider>());
        ground.transform.position = new Vector3(center.x, 0f, center.z);
        ground.transform.localScale = Vector3.one * h * 40f; // plano padrão tem 10 x 10
        ground.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static Vector3 cameraPos;
    private static Vector3[] viewTargets;

    private static void CreateScenery(Vector3 c, float h, Vector3 camPos)
    {
        // Pontos que precisam ficar visíveis: a formiga e a área do título.
        cameraPos = camPos;
        viewTargets = new[] { c + Vector3.up * h * 0.5f, c + Vector3.up * h, c + new Vector3(h, h * 0.3f, 0f), c + new Vector3(-h, h * 0.3f, 0f) };

        var rng = new System.Random(7);
        var root = new GameObject("Cenário").transform;

        var trees = LoadPrefabs("Tree");
        var rocks = LoadPrefabs("Rock");
        var bushes = LoadPrefabs("Bush");
        var grass = LoadPrefabs("Grass");

        // Árvores gigantes ao fundo e dos lados (a câmera olha para -Z).
        PlaceRing(root, trees, rng, c, 9, minRadius: 26f * h, maxRadius: 60f * h, minH: 45f * h, maxH: 80f * h, arcFrom: 100f, arcTo: 260f);
        // Arbustos no meio do caminho.
        PlaceRing(root, bushes, rng, c, 10, minRadius: 9f * h, maxRadius: 24f * h, minH: 6f * h, maxH: 12f * h, arcFrom: 95f, arcTo: 265f);
        // Sem pedras: vistas tão de perto, o atlas do KayKit mostra texto na superfície.
        // Grama alta em volta da formiga e em primeiro plano.
        PlaceRing(root, grass, rng, c, 26, minRadius: 2.2f * h, maxRadius: 12f * h, minH: 1.8f * h, maxH: 3.8f * h, arcFrom: 0f, arcTo: 360f);
    }

    private static List<GameObject> LoadPrefabs(string category)
    {
        return AssetDatabase.FindAssets("t:Prefab", new[] { $"{ForestPrefabs}/{category}" })
            .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(p => p != null && p.name.EndsWith("_Color1")) // ignora variações "_Mesh"
            .ToList();
    }

    private static void PlaceRing(Transform root, List<GameObject> prefabs, System.Random rng, Vector3 c, int count,
        float minRadius, float maxRadius, float minH, float maxH, float arcFrom, float arcTo)
    {
        if (prefabs.Count == 0) return;
        for (int i = 0; i < count; i++)
        {
            float t = (i + (float)rng.NextDouble()) / count;
            float angle = Mathf.Lerp(arcFrom, arcTo, t) * Mathf.Deg2Rad;
            float radius = Mathf.Lerp(minRadius, maxRadius, (float)rng.NextDouble());
            var pos = c + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
            float height = Mathf.Lerp(minH, maxH, (float)rng.NextDouble());
            Place(root, prefabs[rng.Next(prefabs.Count)], pos, height, (float)rng.NextDouble() * 360f);
        }
    }

    private static void Place(Transform root, GameObject prefab, Vector3 pos, float targetHeight, float yaw)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        float size = GetBounds(go).size.y;
        if (size > 0.0001f) go.transform.localScale *= targetHeight / size;
        var b = GetBounds(go);
        go.transform.position += Vector3.up * (pos.y - b.min.y);

        // Não deixa nada tampar a formiga nem encostar na câmera.
        b = GetBounds(go);
        bool blocks = b.Contains(cameraPos) || b.SqrDistance(cameraPos) < targetHeight * targetHeight * 0.1f;
        foreach (var t in viewTargets)
        {
            var dir = t - cameraPos;
            if (b.IntersectRay(new Ray(cameraPos, dir), out float d) && d < dir.magnitude) blocks = true;
        }
        if (blocks) Object.DestroyImmediate(go);
    }

    // ------------------------------------------------------------------ Câmera

    private static Camera CreateCamera(Transform ant, float h, float r)
    {
        var go = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = RenderSettings.fogColor;
        cam.fieldOfView = 50f;
        cam.nearClipPlane = Mathf.Max(0.001f, h * 0.05f);
        cam.farClipPlane = h * 400f;
        go.AddComponent<AudioListener>();

        RenderSettings.fogStartDistance = h * 20f;
        RenderSettings.fogEndDistance = h * 90f;

        // Baixa, quase na altura da formiga, olhando para cima: tudo parece enorme.
        // A formiga fica no terço direito da tela; o título ocupa a esquerda.
        var target = ant.position + Vector3.up * (h * 0.6f);
        go.transform.position = target + new Vector3(3.6f * h, 0.8f * h, 6.2f * h);
        go.transform.LookAt(target + new Vector3(2.3f * h, 1.1f * h, 0f));

        var drift = go.AddComponent<MenuCameraDrift>();
        var pivot = new GameObject("Alvo da câmera").transform;
        pivot.position = target;
        var so = new SerializedObject(drift);
        so.FindProperty("target").objectReferenceValue = pivot;
        so.FindProperty("lookOffset").vector3Value = new Vector3(2.3f * h, 1.1f * h, 0f);
        so.FindProperty("swingDegrees").floatValue = 8f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return cam;
    }

    // ------------------------------------------------------------------ Interface

    private static void CreateUI(Camera cam)
    {
        var canvasGo = new GameObject("Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // Faixa escura à esquerda para o texto ler bem sobre o cenário.
        var shade = CreateRect("Sombra", canvasGo.transform, new Vector2(0, 0), new Vector2(0.48f, 1), Vector2.zero, Vector2.zero);
        var shadeImg = shade.gameObject.AddComponent<RawImage>();
        shadeImg.texture = CreateHorizontalFade();
        shadeImg.color = new Color(0.05f, 0.07f, 0.04f, 0.78f);
        shadeImg.raycastTarget = false;

        var title = CreateText("Título", canvasGo.transform, "Pequena\nFormiga", 150, titleFont ? FontStyles.Normal : FontStyles.Bold, Cream, display: true);
        Anchor(title.rectTransform, new Vector2(0, 1), new Vector2(130, -150), new Vector2(900, 380));
        title.lineSpacing = -18f;
        title.fontSharedMaterial = titleFont ? UIFontAssets.GetOrCreateTitleMaterial(titleFont)
            : (LoadTmpMaterial("LiberationSans SDF - Drop Shadow") ?? title.fontSharedMaterial);

        var tagline = CreateText("Subtítulo", canvasGo.transform,
            "O que para nós é só um jardim tranquilo,\npara ela é um campo de batalha.", 34, FontStyles.Italic, new Color(1, 1, 1, 0.85f));
        Anchor(tagline.rectTransform, new Vector2(0, 1), new Vector2(136, -540), new Vector2(900, 110));
        tagline.lineSpacing = bodyFont ? -28f : 0f; // a Baloo 2 tem entrelinha alta

        var play = CreateButton("Botão Jogar", canvasGo.transform, "Jogar", new Vector2(136, -700));
        var quit = CreateButton("Botão Sair", canvasGo.transform, "Sair", new Vector2(136, -810));

        // Teclado: cima/baixo alterna entre os botões.
        SetVerticalNavigation(play, quit);

        var hint = CreateText("Dica", canvasGo.transform, "Setas para escolher  ·  Enter para confirmar", 24, FontStyles.Normal, new Color(1, 1, 1, 0.6f));
        Anchor(hint.rectTransform, new Vector2(0, 0), new Vector2(136, 120), new Vector2(900, 40));

        var credits = CreateText("Créditos", canvasGo.transform, "Jogos Digitais · UFPE · 2026.2", 22, FontStyles.Normal, new Color(1, 1, 1, 0.5f));
        Anchor(credits.rectTransform, new Vector2(1, 0), new Vector2(-60, 60), new Vector2(600, 36));
        credits.alignment = TextAlignmentOptions.BottomRight;

        var controller = canvasGo.AddComponent<MainMenuController>();
        var so = new SerializedObject(controller);
        so.FindProperty("playButton").objectReferenceValue = play;
        so.FindProperty("quitButton").objectReferenceValue = quit;
        so.ApplyModifiedPropertiesWithoutUndo();

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private static Button CreateButton(string name, Transform parent, string label, Vector2 pos)
    {
        var rt = CreateRect(name, parent, new Vector2(0, 1), new Vector2(0, 1), pos, new Vector2(380, 88));
        rt.pivot = new Vector2(0, 1);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        img.type = Image.Type.Sliced;
        img.color = Color.white;

        var btn = rt.gameObject.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = new Color(0.08f, 0.10f, 0.06f, 0.70f);
        colors.highlightedColor = Accent;
        colors.selectedColor = Accent;
        colors.pressedColor = new Color(0.85f, 0.62f, 0.15f);
        colors.fadeDuration = 0.08f;
        btn.colors = colors;

        var text = CreateText("Texto", rt, label, 44, titleFont ? FontStyles.Normal : FontStyles.Bold, Cream, display: true);
        var trt = text.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(36, 0); trt.offsetMax = Vector2.zero;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        return btn;
    }

    private static void SetVerticalNavigation(Button top, Button bottom)
    {
        top.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = bottom, selectOnUp = bottom };
        bottom.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = top, selectOnDown = top };
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, string content, float size, FontStyles style, Color color, bool display = false)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        var custom = display ? titleFont : bodyFont;
        t.font = custom ? custom
            : TMP_Settings.defaultFontAsset != null ? TMP_Settings.defaultFontAsset
            : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        t.text = content;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAlignmentOptions.TopLeft;
        t.raycastTarget = false;
        return t;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static Material LoadTmpMaterial(string name)
    {
        return AssetDatabase.FindAssets($"\"{name}\" t:Material")
            .Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)))
            .FirstOrDefault(m => m != null && m.name == name);
    }

    // Degradê horizontal (opaco à esquerda → transparente à direita), salvo como asset.
    private static Texture2D CreateHorizontalFade()
    {
        const string path = "Assets/_PequenaFormiga/Art/UI/MenuFade.png";
        if (!File.Exists(path))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var tex = new Texture2D(256, 4, TextureFormat.RGBA32, false);
            for (int x = 0; x < 256; x++)
            {
                float a = 1f - Mathf.SmoothStep(0f, 1f, x / 255f);
                for (int y = 0; y < 4; y++) tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ------------------------------------------------------------------ Utilidades

    private static Bounds GetBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    private static string GetPath(Transform t) => t.parent ? GetPath(t.parent) + "/" + t.name : t.name;

    private static void AddToBuildAsFirst(string path)
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    public static void CaptureScreenshot(string file)
    {
        const int W = 1920, H = 1080;
        var cam = Camera.main ? Camera.main : Object.FindFirstObjectByType<Camera>();
        var scene = RenderToTexture(cam, W, H);

        // A interface (Overlay) não aparece em Camera.Render: desenha com uma câmera temporária
        // de fundo transparente e combina por cima.
        var canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas)
        {
            var uiCam = new GameObject("UI Capture").AddComponent<Camera>();
            uiCam.clearFlags = CameraClearFlags.SolidColor;
            uiCam.backgroundColor = new Color(0, 0, 0, 0);
            uiCam.cullingMask = 1 << 5; // camada UI
            uiCam.transform.position = new Vector3(0, -10000, 0);
            var mode = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = uiCam;
            canvas.planeDistance = 1f;
            foreach (var t in canvas.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
            Canvas.ForceUpdateCanvases();
            var ui = RenderToTexture(uiCam, W, H);
            canvas.renderMode = mode;
            canvas.worldCamera = null;
            Object.DestroyImmediate(uiCam.gameObject);

            var a = scene.GetPixels();
            var b = ui.GetPixels();
            for (int i = 0; i < a.Length; i++)
                a[i] = Color.Lerp(a[i], new Color(b[i].r, b[i].g, b[i].b, 1f), b[i].a);
            scene.SetPixels(a);
            Object.DestroyImmediate(ui);
        }

        File.WriteAllBytes(file, scene.EncodeToPNG());
        Object.DestroyImmediate(scene);
        Debug.Log($"[MainMenuSceneBuilder] Prévia salva em {file}");
    }

    private static Texture2D RenderToTexture(Camera cam, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        return tex;
    }
}
