using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Monta o objetivo da fase no Jardim Selvagem: 5 comidas espalhadas pelo paredão,
/// o formigueiro de entrega, o ObjectiveManager, o inventário da formiga e o contador na HUD.
/// Menu: Pequena Formiga/Demo/Montar Objetivo do Jardim. Pode rodar de novo: refaz tudo.
///
/// Usa os componentes do Pedro (CollectibleItem, AntInventory, ObjectiveManager, Anthill).
/// </summary>
public static class JardimDemoSetup
{
    private const string ScenePath = "Assets/_PequenaFormiga/Scenes/JardimSelvagem.unity";
    private const string PrefabFolder = "Assets/_PequenaFormiga/Prefabs/Gameplay";
    private const string MaterialFolder = "Assets/_PequenaFormiga/Materials/Gameplay";
    private const string RootName = "Objetivo da Fase";
    private const int RequiredFood = 5;

    // Onde ficam as comidas: em cima de plataformas do paredão (nome do objeto) ou no chão (x, z).
    private static readonly string[] FoodOnPlatforms =
    {
        "Plataforma (5)",          // y ≈ 4  — primeira subida, ensina a escalar
        "Plataforma (6)",          // y ≈ 8
        "Complex Platform (2)",    // y ≈ 15
        "Plataforma (3)",          // y ≈ 23 — a mais alta, exige fôlego
    };
    private static readonly Vector2 FoodOnGround = new Vector2(6f, -62f); // no caminho, ensina a coletar

    [MenuItem("Pequena Formiga/Demo/Montar Objetivo do Jardim")]
    public static void SetupMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Setup();
    }

    public static void SetupBatch()
    {
        Setup();
        string preview = System.Environment.GetEnvironmentVariable("PF_PREVIEW_DIR");
        if (!string.IsNullOrEmpty(preview)) RenderPreviews(preview);
        EditorApplication.Exit(0);
    }

    private static void Setup()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var foodPrefab = GetOrCreateFoodPrefab();
        var anthillPrefab = GetOrCreateAnthillPrefab();

        // Refaz do zero se já existir.
        var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
        if (old) Object.DestroyImmediate(old);
        var root = new GameObject(RootName);

        // ---------------- Formiga: inventário e camada dos coletáveis
        var ant = Object.FindFirstObjectByType<AntController3d>();
        var inventory = ant.GetComponent<AntInventory>() ?? ant.gameObject.AddComponent<AntInventory>();
        var antSo = new SerializedObject(ant);
        antSo.FindProperty("collectibleLayer").intValue = 1 << LayerMask.NameToLayer("Collectible");
        antSo.ApplyModifiedPropertiesWithoutUndo();

        // ---------------- Objetivo
        var objective = new GameObject("ObjectiveManager").AddComponent<ObjectiveManager>();
        objective.transform.SetParent(root.transform);
        var objSo = new SerializedObject(objective);
        objSo.FindProperty("playerInventory").objectReferenceValue = inventory;
        objSo.FindProperty("requiredFood").intValue = RequiredFood;
        objSo.ApplyModifiedPropertiesWithoutUndo();

        // ---------------- Formigueiro: no lugar do bloco provisório "Anthill"
        var placeholder = GameObject.Find("Scenario/Anthill Area/Anthill");
        Vector3 anthillPos = placeholder ? placeholder.transform.position : new Vector3(-2f, 0f, -86f);
        if (placeholder) placeholder.SetActive(false);
        var anthill = (GameObject)PrefabUtility.InstantiatePrefab(anthillPrefab, root.transform);
        anthill.transform.position = SurfaceBelow(new Vector3(anthillPos.x, anthillPos.y + 5f, anthillPos.z));
        var hillSo = new SerializedObject(anthill.GetComponent<Anthill>());
        hillSo.FindProperty("objectiveManager").objectReferenceValue = objective;
        hillSo.ApplyModifiedPropertiesWithoutUndo();

        // ---------------- Comidas
        var foods = new GameObject("Comidas").transform;
        foods.SetParent(root.transform);
        int placed = 0;
        PlaceFood(foodPrefab, foods, SurfaceBelow(new Vector3(FoodOnGround.x, 10f, FoodOnGround.y)), ref placed);
        foreach (var name in FoodOnPlatforms)
        {
            var platform = GameObject.Find(name);
            if (!platform) { Debug.LogWarning($"[JardimDemoSetup] Plataforma não encontrada: {name}"); continue; }
            var b = GetBounds(platform);
            PlaceFood(foodPrefab, foods, SurfaceBelow(new Vector3(b.center.x, b.max.y + 1f, b.center.z)), ref placed);
        }
        if (placed < RequiredFood)
            Debug.LogError($"[JardimDemoSetup] Só {placed} comidas colocadas; o objetivo pede {RequiredFood}.");

        // ---------------- HUD: contador de comida e referências
        SetupHud(inventory, objective);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[JardimDemoSetup] Pronto: {placed} comidas, formigueiro em {anthill.transform.position}");
    }

    private static void PlaceFood(GameObject prefab, Transform parent, Vector3 surface, ref int count)
    {
        var food = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        food.name = $"Comida {count + 1}";
        food.transform.position = surface;
        count++;
        Debug.Log($"[JardimDemoSetup] {food.name} em {surface}");
    }

    private static void SetupHud(AntInventory inventory, ObjectiveManager objective)
    {
        var hud = Object.FindFirstObjectByType<HUDController>();
        if (!hud) { Debug.LogError("[JardimDemoSetup] HUDController não encontrado na cena."); return; }

        var objectiveText = hud.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == "ObjectiveText");
        var foodText = hud.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == "FoodText");
        if (!foodText && objectiveText)
        {
            var go = Object.Instantiate(objectiveText.gameObject, objectiveText.transform.parent);
            go.name = "FoodText";
            go.transform.SetSiblingIndex(objectiveText.transform.GetSiblingIndex() + 1);
            foodText = go.GetComponent<TMP_Text>();
            foodText.text = $"Comida: 0/{RequiredFood}";
        }

        var so = new SerializedObject(hud);
        so.FindProperty("playerInventory").objectReferenceValue = inventory;
        so.FindProperty("foodLabel").objectReferenceValue = foodText;
        so.FindProperty("objectiveManager").objectReferenceValue = objective;
        so.FindProperty("requiredFood").intValue = RequiredFood;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ Prefabs

    private static GameObject GetOrCreateFoodPrefab()
    {
        string path = $"{PrefabFolder}/Comida.prefab";
        EnsureFolder(PrefabFolder);

        var root = new GameObject("Comida");
        root.layer = LayerMask.NameToLayer("Collectible");
        var item = root.AddComponent<CollectibleItem>();
        var itemSo = new SerializedObject(item);
        itemSo.FindProperty("type").enumValueIndex = (int)CollectibleType.ObjectiveFood;
        itemSo.ApplyModifiedPropertiesWithoutUndo();
        var col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(0.9f, 0.9f, 0.9f);
        col.center = new Vector3(0f, 0.45f, 0f);

        // Visual: cubo de açúcar levemente brilhante, flutuando acima do chão.
        var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        visual.name = "Visual";
        visual.layer = root.layer;
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        visual.transform.localRotation = Quaternion.Euler(12f, 30f, 8f);
        visual.transform.localScale = Vector3.one * 0.7f;
        visual.GetComponent<MeshRenderer>().sharedMaterial = GetOrCreateMaterial("Comida",
            new Color(1f, 0.98f, 0.92f), new Color(1f, 0.85f, 0.55f) * 0.9f);
        visual.AddComponent<CollectibleBob>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject GetOrCreateAnthillPrefab()
    {
        string path = $"{PrefabFolder}/Formigueiro.prefab";
        EnsureFolder(PrefabFolder);

        var root = new GameObject("Formigueiro");
        root.AddComponent<Anthill>();
        var trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 4.5f;
        trigger.center = new Vector3(0f, 1f, 0f);

        // Monte de terra com a entrada escura no topo.
        var dirt = GetOrCreateMaterial("Formigueiro_Terra", new Color(0.42f, 0.28f, 0.16f), Color.black);
        var hole = GetOrCreateMaterial("Formigueiro_Entrada", new Color(0.05f, 0.03f, 0.02f), Color.black);

        var mound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        mound.name = "Monte";
        mound.transform.SetParent(root.transform, false);
        mound.transform.localPosition = new Vector3(0f, -0.4f, 0f);
        mound.transform.localScale = new Vector3(6f, 3.2f, 6f);
        mound.GetComponent<MeshRenderer>().sharedMaterial = dirt;
        Object.DestroyImmediate(mound.GetComponent<Collider>());

        var entrance = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        entrance.name = "Entrada";
        entrance.transform.SetParent(root.transform, false);
        entrance.transform.localPosition = new Vector3(0f, 1.15f, 0f);
        entrance.transform.localScale = new Vector3(1.6f, 0.05f, 1.6f);
        entrance.GetComponent<MeshRenderer>().sharedMaterial = hole;
        Object.DestroyImmediate(entrance.GetComponent<Collider>());

        // Torrões de terra em volta.
        var rng = new System.Random(3);
        for (int i = 0; i < 7; i++)
        {
            var clod = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            clod.name = $"Torrão {i + 1}";
            clod.transform.SetParent(root.transform, false);
            float a = i / 7f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.5f;
            float r = 3.2f + (float)rng.NextDouble() * 0.8f;
            clod.transform.localPosition = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            clod.transform.localScale = Vector3.one * (0.5f + (float)rng.NextDouble() * 0.5f);
            clod.GetComponent<MeshRenderer>().sharedMaterial = dirt;
            Object.DestroyImmediate(clod.GetComponent<Collider>());
        }

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static Material GetOrCreateMaterial(string name, Color baseColor, Color emission)
    {
        EnsureFolder(MaterialFolder);
        string path = $"{MaterialFolder}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Smoothness", 0.15f);
        if (emission.maxColorComponent > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ------------------------------------------------------------------ Utilidades

    private static Vector3 SurfaceBelow(Vector3 from)
    {
        var hits = Physics.RaycastAll(from, Vector3.down, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            .Where(h => !h.collider.GetComponentInParent<AntController3d>() && !h.collider.GetComponentInParent<CollectibleItem>())
            .OrderBy(h => h.distance);
        var hit = hits.FirstOrDefault();
        if (hit.collider == null)
        {
            Debug.LogWarning($"[JardimDemoSetup] Nenhuma superfície abaixo de {from}");
            return from;
        }
        return hit.point;
    }

    private static Bounds GetBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0)
        {
            var cs = go.GetComponentsInChildren<Collider>(true);
            if (cs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var cb = cs[0].bounds; foreach (var c in cs) cb.Encapsulate(c.bounds); return cb;
        }
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // ------------------------------------------------------------------ Prévia

    private static void RenderPreviews(string dir)
    {
        Directory.CreateDirectory(dir);
        var lightGo = new GameObject("Luz prévia");
        // Vista geral do paredão a partir do formigueiro.
        Shot(dir, "jardim_paredao.png", new Vector3(2f, 14f, -78f), new Vector3(-2f, 12f, -42f), 55f);
        // Vista do formigueiro de perto.
        Shot(dir, "jardim_formigueiro.png", new Vector3(10f, 6f, -76f), new Vector3(-2f, 0.5f, -86f), 50f);
        Object.DestroyImmediate(lightGo);
    }

    private static void Shot(string dir, string file, Vector3 pos, Vector3 look, float fov)
    {
        var go = new GameObject("Câmera prévia");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 2000f;
        go.transform.position = pos;
        go.transform.LookAt(look);
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(go);
    }
}
