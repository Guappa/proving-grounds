using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace TestField.Building
{
    // The one typeface on every sign, board and button, drawn from a single sheet so all of them share one material.
    public static class FacilityFont
    {
        const string SourcePath = "Assets/ThirdParty/Roboto/Roboto-Medium.ttf", Folder = "Assets/TestField/Fonts", AssetPath = Folder + "/Facility SDF.asset", AccentsPath = Folder + "/Facility Accents SDF.asset";
        const int LetterSize = 80, Spread = 8, SheetSize = 768;
        // Only typed names use the accents, so they take less room on a sheet of their own.
        const int AccentSize = 40, AccentSpread = 4, AccentSheetSize = 512;
        const string Symbols = "°–—‘’“”…•";

        public static TMP_FontAsset Load()
        {
            var saved = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
            return saved != null ? saved : Make();
        }

        static TMP_FontAsset Make()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/TestField", "Fonts");
            var font = Save(Letters(), AssetPath);
            font.fallbackFontAssetTable = new List<TMP_FontAsset> { Save(Accents(), AccentsPath) };
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        public static TMP_FontAsset Letters() => Sheet(Between(0x20, 0x7E) + Symbols, LetterSize, Spread, SheetSize);

        public static TMP_FontAsset Accents() => Sheet(new string(Between(0xA1, 0xFF).Except(Symbols).ToArray()), AccentSize, AccentSpread, AccentSheetSize);

        static string Between(int first, int last) => new string(Enumerable.Range(first, last - first + 1).Select(code => (char)code).ToArray());

        static TMP_FontAsset Sheet(string letters, int letterSize, int spread, int sheetSize)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(SourcePath);
            if (source == null) throw new InvalidOperationException($"The signs' typeface is missing at {SourcePath}. Restore it from git, then build again.");
            var font = TMP_FontAsset.CreateFontAsset(source, letterSize, spread, GlyphRenderMode.SDFAA, sheetSize, sheetSize, AtlasPopulationMode.Dynamic, false);
            if (!font.TryAddCharacters(letters, out var missing)) Debug.LogWarning($"{SourcePath} left out these characters, which are drawn in the default typeface: {missing}");
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.material.shader = TMP_Settings.defaultFontAsset.material.shader;
            // Drawn from the front only, so no words ever show mirrored from behind.
            font.material.SetFloat("_CullMode", (float)UnityEngine.Rendering.CullMode.Back);
            return font;
        }

        public static TMP_FontAsset Save(TMP_FontAsset font, string path)
        {
            var name = System.IO.Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(font, path);
            font.atlasTexture.name = name + " Atlas";
            font.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            return font;
        }
    }
}
