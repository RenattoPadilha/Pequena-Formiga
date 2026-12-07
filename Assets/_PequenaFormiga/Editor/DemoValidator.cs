using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Confere se o projeto está pronto para jogar a demo do começo ao fim.
/// Menu: Pequena Formiga/Demo/Validar. Também roda em batch:
///   Unity -batchmode -quit -projectPath . -executeMethod DemoValidator.ValidateBatch
/// </summary>
public static class DemoValidator
{
    [MenuItem("Pequena Formiga/Demo/Validar")]
    public static void ValidateMenu()
    {
        int errors = Validate();
        if (errors == 0)
            Debug.Log("[DemoValidator] Tudo certo para a demo.");
        else
            Debug.LogError($"[DemoValidator] {errors} problema(s) encontrados. Veja o Console.");
    }

    public static void ValidateBatch()
    {
        int errors = Validate();
        Debug.Log($"[DemoValidator] RESULTADO: {errors} erro(s)");
        EditorApplication.Exit(errors == 0 ? 0 : 1);
    }

    private static int Validate()
    {
        int errors = 0;
        var buildScenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path))
            .ToList();

        Debug.Log($"[DemoValidator] Cenas no build: {string.Join(", ", buildScenes)}");

        foreach (var guid in AssetDatabase.FindAssets("t:LevelData"))
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelData>(AssetDatabase.GUIDToAssetPath(guid));
            if (level == null) continue;

            string state = level.IsLocked ? "bloqueada" : "jogável";
            Debug.Log($"[DemoValidator] Fase {level.LevelNumber} '{level.LevelName}' → {level.SceneName} ({state})");

            if (!level.IsLocked && !buildScenes.Contains(level.SceneName))
            {
                Debug.LogError($"[DemoValidator] Fase jogável '{level.LevelName}' aponta para a cena '{level.SceneName}', que não está no build.");
                errors++;
            }
        }

        if (buildScenes.Count == 0 || buildScenes[0] != "MainMenu")
        {
            Debug.LogError("[DemoValidator] A primeira cena do build deve ser MainMenu (tela de início).");
            errors++;
        }

        if (!buildScenes.Contains("Map"))
        {
            Debug.LogError("[DemoValidator] A cena Map não está no build.");
            errors++;
        }

        return errors;
    }
}
