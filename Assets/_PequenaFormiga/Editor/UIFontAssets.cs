using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Cria as Font Assets do TextMeshPro a partir dos .ttf em Art/UI/Fonts, já com todos os
/// caracteres do português, e um material de título (contorno + sombra) para cada fonte.
/// As fontes ficam estáticas: não mudam sozinhas durante o jogo (evita sujeira no git).
/// </summary>
public static class UIFontAssets
{
    public const string FontsFolder = "Assets/_PequenaFormiga/Art/UI/Fonts";

    private const string Characters =
        " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
        "ÀÁÂÃÇÉÊÍÓÔÕÚÜàáâãçéêíóôõúü·–—…“”‘’ºª°×";

    /// <summary>Carrega (ou cria) a Font Asset de um .ttf. Ex.: GetOrCreate("LilitaOne-Regular").</summary>
    public static TMP_FontAsset GetOrCreate(string ttfName)
    {
        string ttfPath = $"{FontsFolder}/{ttfName}.ttf";
        string assetPath = $"{FontsFolder}/{ttfName} SDF.asset";

        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;

        var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (font == null)
        {
            Debug.LogError($"[UIFontAssets] Fonte não encontrada: {ttfPath}");
            return null;
        }

        var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, enableMultiAtlasSupport: false);
        fa.name = $"{ttfName} SDF";
        AssetDatabase.CreateAsset(fa, assetPath);

        fa.atlasTextures[0].name = $"{ttfName} Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = $"{ttfName} Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);

        if (!fa.TryAddCharacters(Characters, out string missing))
            Debug.LogWarning($"[UIFontAssets] {ttfName}: caracteres ausentes na fonte: {missing}");

        fa.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        Debug.Log($"[UIFontAssets] Criada {assetPath}");
        return fa;
    }

    /// <summary>Material da fonte com contorno escuro e sombra, para títulos sobre o cenário.</summary>
    public static Material GetOrCreateTitleMaterial(TMP_FontAsset fa)
    {
        string path = $"{FontsFolder}/{Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(fa))} - Title.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(fa.material);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.10f, 0.12f, 0.06f, 1f));
        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.18f);
        mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
        mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.55f));
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
        mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.3f);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
