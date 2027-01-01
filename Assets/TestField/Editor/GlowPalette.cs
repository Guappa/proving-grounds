using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // One solid and one see-through material for everything that glows in a plain colour: the colour comes from a strip of cells instead.
    // It finds those parts itself. The builders still make a material for each look, and its colour is set there. Run this after any of them.
    public static class GlowPalette
    {
        const string MeshFolder = "Assets/TestField/Meshes/Glows", StripPath = "Assets/TestField/Textures/GlowStrip.asset", PlainShader = "Universal Render Pipeline/Unlit";
        // A cell's place is written into the meshes, so the strip keeps its width.
        const int Cells = 64;
        const float SameColour = 0.002f;
        static readonly string[] Settings = { "_Surface", "_Blend", "_SrcBlend", "_DstBlend", "_SrcBlendAlpha", "_DstBlendAlpha", "_ZWrite", "_Cull", "_AlphaClip", "_BlendOp" };

        [MenuItem("Tools/Test Field/Merge Glows")]
        public static void Merge()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before merging the glows: changes made while playing are thrown away.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != FacilityBuilder.ScenePath) throw new InvalidOperationException($"Open {FacilityBuilder.ScenePath} first: the glows are merged in that scene.");
            Material solid = ExperimentParts.MaterialOnce("Glows", PlainShader, made => made.SetColor("_BaseColor", Color.white)), sheer = LayerPanels.Glass("GlowsSeeThrough", Color.white);
            var strip = Strip();
            var colours = strip.GetPixels();
            var changing = ChangedInPlay(scene);
            var kept = new HashSet<string>();
            var merged = new HashSet<Material>();
            var swapped = 0;
            foreach (var renderer in SoundFitter.All<MeshRenderer>(scene))
            {
                var materials = renderer.sharedMaterials;
                var targets = materials.Select(material => TargetFor(material, solid, sheer)).ToArray();
                if (targets.All(target => target == null) || !renderer.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) continue;
                if (changing.Contains(renderer))
                {
                    kept.Add(renderer.name);
                    continue;
                }
                var cells = materials.Select((material, index) => targets[index] == null ? -1 : CellFor(colours, material.GetColor("_BaseColor").linear)).ToArray();
                filter.sharedMesh = Painted(filter.sharedMesh, cells);
                merged.UnionWith(materials.Where((_, index) => targets[index] != null));
                renderer.sharedMaterials = materials.Select((material, index) => targets[index] ?? material).ToArray();
                EditorUtility.SetDirty(filter);
                EditorUtility.SetDirty(renderer);
                swapped++;
            }
            strip.SetPixels(colours);
            strip.Apply();
            Keep(strip);
            foreach (var material in new[] { solid, sheer })
            {
                material.SetTexture("_BaseMap", strip);
                Keep(material);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            var left = kept.Count == 0 ? "" : $" Left as they are, since a graph or an Animator may change their look in play: {string.Join(", ", kept)}.";
            Debug.Log($"Glows: {swapped} parts in {merged.Count} materials ({string.Join(", ", merged.Select(material => material.name))}) share two now.{left}");
        }

        // Null for anything that isn't a plain colour drawn exactly as one of the two is.
        static Material TargetFor(Material look, Material solid, Material sheer)
        {
            if (look == null || look == solid || look == sheer || look.shader != solid.shader) return null;
            if (look.GetTexturePropertyNames().Any(name => look.GetTexture(name) != null)) return null;
            return new[] { solid, sheer }.FirstOrDefault(target => look.renderQueue == target.renderQueue && look.shaderKeywords.OrderBy(word => word).SequenceEqual(target.shaderKeywords.OrderBy(word => word))
                && Settings.All(setting => !look.HasProperty(setting) || Mathf.Approximately(look.GetFloat(setting), target.GetFloat(setting))));
        }

        // A tint set in play would be laid over the strip's colour, so whatever may get one keeps its own material.
        static HashSet<Renderer> ChangedInPlay(Scene scene)
        {
            var found = new HashSet<Renderer>();
            foreach (var animator in SoundFitter.All<Animator>(scene)) found.UnionWith(animator.GetComponentsInChildren<Renderer>(true));
            foreach (var tinted in SoundFitter.All<BSMaterial>(scene)) found.UnionWith(tinted.GetComponents<Renderer>());
            foreach (var machine in SoundFitter.All<ScriptMachine>(scene).Where(machine => machine.nest.macro != null && ChangesLooks(machine.nest.macro)))
            {
                // A graph on a scene root holds its room's things in variables; one further down may also search its own parts.
                found.UnionWith(machine.transform.parent == null ? machine.GetComponents<Renderer>() : machine.GetComponentsInChildren<Renderer>(true));
                foreach (var variables in machine.GetComponents<Variables>()) found.UnionWith(NamedIn(variables));
            }
            return found;
        }

        static bool ChangesLooks(ScriptGraphAsset graph) => graph.graph.units.Any(unit => unit.GetType().Name.Contains("Material")
            || unit is MemberUnit reach && reach.member != null && (reach.member.targetType == typeof(Material) || reach.member.targetType == typeof(MaterialPropertyBlock) || reach.member.name.IndexOf("material", StringComparison.OrdinalIgnoreCase) >= 0));

        static IEnumerable<Renderer> NamedIn(Variables variables)
        {
            var property = new SerializedObject(variables).GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                if (property.objectReferenceValue is Renderer renderer) yield return renderer;
                else if (property.objectReferenceValue is GameObject holder && holder != variables.gameObject)
                    foreach (var part in holder.GetComponentsInChildren<Renderer>(true)) yield return part;
            }
        }

        // Half floats, as some glows are brighter than white. An empty cell is wholly clear.
        static Texture2D Strip()
        {
            var strip = AssetDatabase.LoadAssetAtPath<Texture2D>(StripPath);
            if (strip != null) return strip;
            strip = new Texture2D(Cells, 1, TextureFormat.RGBAHalf, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            strip.SetPixels(new Color[Cells]);
            AssetDatabase.CreateAsset(strip, StripPath);
            return strip;
        }

        static int CellFor(Color[] colours, Color wanted)
        {
            var same = Array.FindIndex(colours, colour => Enumerable.Range(0, 4).All(channel => Mathf.Abs(colour[channel] - wanted[channel]) < SameColour));
            if (same >= 0) return same;
            var free = Array.FindIndex(colours, colour => colour.a <= 0f);
            if (free < 0) throw new InvalidOperationException($"All {Cells} colours of {StripPath} are taken. Delete it and {MeshFolder}, take the scene back to before the glows were merged, then merge again.");
            colours[free] = wanted;
            return free;
        }

        static void Keep(UnityEngine.Object asset)
        {
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        // A copy of the mesh with each glowing part's texture place in its cell. Its original stays for the builders and for things in other looks.
        static Mesh Painted(Mesh source, int[] cells)
        {
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out var guid, out long id))
                throw new InvalidOperationException($"The mesh '{source.name}' is stored in the scene and not in a file, so its painted copy can't be told from others. Save it as an asset in its builder.");
            var copy = UnityEngine.Object.Instantiate(source);
            copy.name = $"{source.name}-{string.Join("-", cells.Where(cell => cell >= 0))}";
            // Two meshes may bear the same name, so the file is called after the asset it came from.
            var path = $"{MeshFolder}/{copy.name}-{guid.Substring(0, 8)}{id:x}.asset";
            var places = copy.uv.Length == copy.vertexCount ? copy.uv : new Vector2[copy.vertexCount];
            var painted = new HashSet<int>();
            for (var part = 0; part < Mathf.Min(cells.Length, copy.subMeshCount); part++)
            {
                if (cells[part] < 0) continue;
                foreach (var corner in copy.GetIndices(part)) if (painted.Add(corner)) places[corner] = new Vector2((cells[part] + 0.5f) / Cells, 0.5f);
            }
            for (var part = 0; part < copy.subMeshCount; part++)
                if ((part >= cells.Length || cells[part] < 0) && copy.GetIndices(part).Any(painted.Contains))
                    throw new InvalidOperationException($"{source.name}'s glowing part shares corners with a part in another material, so painting it would change that part too. Split the two in its builder.");
            copy.uv = places;
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                Directory.CreateDirectory(MeshFolder);
                AssetDatabase.CreateAsset(copy, path);
                return copy;
            }
            EditorUtility.CopySerialized(copy, saved);
            UnityEngine.Object.DestroyImmediate(copy);
            Keep(saved);
            return saved;
        }
    }
}
