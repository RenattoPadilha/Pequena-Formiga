using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Ferramenta de apoio (batch): descreve uma cena (objetos raiz, áreas, formiga) e salva
/// uma vista de cima e uma vista geral em PNG. Usada para planejar o level design por código.
///   PF_SCENE=JardimSelvagem PF_OUT=/caminho  Unity -batchmode -executeMethod SceneInspector.InspectBatch
/// </summary>
public static class SceneInspector
{
    public static void InspectBatch()
    {
        string sceneName = System.Environment.GetEnvironmentVariable("PF_SCENE") ?? "JardimSelvagem";
        string outDir = System.Environment.GetEnvironmentVariable("PF_OUT") ?? Path.GetFullPath("Logs");
        Directory.CreateDirectory(outDir);

        EditorSceneManager.OpenScene($"Assets/_PequenaFormiga/Scenes/{sceneName}.unity");

        var sb = new StringBuilder();
        Bounds all = default; bool first = true;
        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            Describe(root.transform, 0, sb);
            var b = GetBounds(root);
            if (b.size == Vector3.zero) continue;
            if (first) { all = b; first = false; } else all.Encapsulate(b);
        }
        sb.AppendLine($"WORLD BOUNDS center={all.center} size={all.size}");
        File.WriteAllText(Path.Combine(outDir, $"{sceneName}_tree.txt"), sb.ToString());

        // Vista pela câmera principal da cena, como o jogador vê ao dar Play.
        var main = Camera.main ? Camera.main : Object.FindFirstObjectByType<Camera>();
        if (main) RenderCamera(main, Path.Combine(outDir, $"{sceneName}_camera.png"));

        RenderTopDown(all, Path.Combine(outDir, $"{sceneName}_top.png"));
        Debug.Log($"[SceneInspector] Saída em {outDir}");
        EditorApplication.Exit(0);
    }

    private static void Describe(Transform t, int depth, StringBuilder sb)
    {
        if (depth > 3) return;
        var b = GetBounds(t.gameObject);
        var comps = string.Join(",", t.GetComponents<Component>()
            .Where(c => c && !(c is Transform) && !(c is MeshFilter) && !(c is MeshRenderer))
            .Select(c => c.GetType().Name));
        sb.AppendLine($"{new string(' ', depth * 2)}{t.name} [layer {LayerMask.LayerToName(t.gameObject.layer)}] " +
                      $"pos={t.position} scale={t.lossyScale} bounds.c={b.center} bounds.s={b.size} {comps}");
        if (t.childCount > 25 && depth >= 1) { sb.AppendLine($"{new string(' ', depth * 2 + 2)}... {t.childCount} filhos"); return; }
        foreach (Transform c in t) Describe(c, depth + 1, sb);
    }

    private static void RenderTopDown(Bounds b, string file)
    {
        var go = new GameObject("TopCam");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = Mathf.Max(b.size.x / (16f / 9f), b.size.z) * 0.55f;
        cam.transform.position = b.center + Vector3.up * (b.size.y + 50f);
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = b.size.y + 200f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;

        var rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        File.WriteAllBytes(file, tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(go);
        Debug.Log($"[SceneInspector] top: x[{b.min.x:F2},{b.max.x:F2}] z[{b.min.z:F2},{b.max.z:F2}] ortho={cam.orthographicSize:F2}");
    }

    private static void RenderCamera(Camera cam, string file)
    {
        var rt = new RenderTexture(1600, 900, 24);
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        File.WriteAllBytes(file, tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = prev;
        Object.DestroyImmediate(rt);
    }

    private static Bounds GetBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
