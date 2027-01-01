using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Draws each room's still metal and still words as one mesh apiece. The originals stay with their colliders and only stop drawing,
    // so the pieces can be taken apart, changed and joined again. Joining comes last before a bake.
    static class JoinedPieces
    {
        const string RootName = "Joined", Words = "words", MeshFolder = "Assets/TestField/Meshes/Joined", Record = "ProjectSettings/TestFieldJoinedPieces.txt";
        const string LedgerFolder = "ProjectSettings/AltspaceVRKitGenerators";

        [MenuItem("Tools/Test Field/Join Still Pieces")]
        static void LogJoin() => Debug.Log(Join());

        [MenuItem("Tools/Test Field/Take Joined Pieces Apart")]
        static void LogTakeApart() => Debug.Log($"Took {TakeApart()} pieces apart.");

        // After changing what a board says. No bake lights the words, so this leaves the joined metal and its light alone.
        [MenuItem("Tools/Test Field/Redraw Joined Words")]
        static void LogRedraw() => Debug.Log(RedrawWords());

        public static string RedrawWords()
        {
            var holder = SceneManager.GetActiveScene().GetRootGameObjects().First(root => root.name == RootName).transform;
            var rooms = Rooms();
            var written = Originals().Where(piece => piece.TryGetComponent<TextMeshPro>(out _)).ToLookup(piece => $"{(RoomOf(piece, rooms) ?? piece.transform.root).name} {Words}");
            var redrawn = 0;
            foreach (var joined in holder.Cast<Transform>().Where(part => written.Contains(part.name)))
            {
                Refill(joined.GetComponent<MeshFilter>().sharedMesh, CombineWords(joined, written[joined.name].ToArray()));
                redrawn++;
            }
            AssetDatabase.SaveAssets();
            return $"Redrew {redrawn} of {written.Count} rooms' words.";
        }

        public static string Join()
        {
            TakeApart();
            Directory.CreateDirectory(MeshFolder);
            var named = NamedByGraphs();
            var rooms = Rooms();
            var pieces = Places().SelectMany(place => place.GetComponentsInChildren<MeshRenderer>().Where(piece => piece.enabled).Select(piece => (place, room: RoomOf(piece, rooms) ?? place, piece))).ToArray();
            var holder = new GameObject(RootName).transform;
            var retired = new List<MeshRenderer>();
            foreach (var group in pieces.Where(item => IsStillMesh(item.piece)).GroupBy(item => (item.room, material: item.piece.sharedMaterial, item.piece.scaleInLightmap)))
                retired.AddRange(JoinMeshes(holder, group.Key.room, group.Select(item => item.piece).ToArray()));
            foreach (var group in pieces.Where(item => IsStillWords(item.piece, item.place, named)).GroupBy(item => item.room))
                retired.AddRange(JoinWords(holder, group.Key, group.Select(item => item.piece).ToArray()));
            foreach (var piece in retired) piece.enabled = false;
            File.WriteAllLines(Record, retired.Select(piece => GlobalObjectId.GetGlobalObjectIdSlow(piece).ToString()));
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(holder.gameObject.scene);
            return $"Joined {retired.Count} pieces into {holder.childCount}.";
        }

        public static int TakeApart()
        {
            var joined = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(root => root.name == RootName);
            if (joined == null) return 0;
            var originals = Originals();
            foreach (var piece in originals) piece.enabled = true;
            Object.DestroyImmediate(joined);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return originals.Length;
        }

        static MeshRenderer[] Originals()
        {
            if (!File.Exists(Record)) throw new FileNotFoundException($"{Record} names the pieces that '{RootName}' stands in for. Restore it from git, then try again.");
            return File.ReadAllLines(Record).Select(Find).Where(piece => piece != null).ToArray();
        }

        static MeshRenderer Find(string id) => GlobalObjectId.TryParse(id, out var parsed) ? GlobalObjectId.GlobalObjectIdentifierToObjectSlow(parsed) as MeshRenderer : null;

        // A generated root keeps its pieces: its generator would take a renderer switched off here for a hand edit.
        static IEnumerable<Transform> Places() => SceneManager.GetActiveScene().GetRootGameObjects().Select(root => root.transform)
            .Where(root => root.name != RootName && !File.Exists($"{LedgerFolder}/{root.name}.json"));

        static Renderer[] Rooms() => SceneManager.GetActiveScene().GetRootGameObjects().Where(root => root.name.StartsWith("Area") || root.name == "Hall" || root.name == "Gallery")
            .Select(root => root.transform.Find("Shell")).Where(shell => shell != null).Select(shell => shell.GetComponent<Renderer>()).ToArray();

        // An outdoor area's shell is a low rim, so height doesn't count.
        static Transform RoomOf(Renderer piece, Renderer[] rooms)
        {
            var middle = piece.bounds.center;
            var shell = rooms.FirstOrDefault(room => room.bounds.Contains(new Vector3(middle.x, room.bounds.center.y, middle.z)));
            return shell == null ? null : shell.transform.parent;
        }

        static bool IsStillMesh(MeshRenderer piece) =>
            GameObjectUtility.AreStaticEditorFlagsSet(piece.gameObject, StaticEditorFlags.ContributeGI) && piece.receiveGI == ReceiveGI.Lightmaps && piece.sharedMaterials.Length == 1 &&
            piece.GetComponentInParent<Rigidbody>() == null && piece.GetComponentInParent<Animator>() == null && piece.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null;

        static bool IsStillWords(MeshRenderer piece, Transform place, HashSet<GameObject> named)
        {
            if (!piece.TryGetComponent<TextMeshPro>(out var words) || named.Contains(piece.gameObject) || words.font != FacilityFont.Load() || words.textInfo.materialCount > 1) return false;
            for (var holder = piece.transform.parent; holder != null; holder = holder.parent)
            {
                if (IsButton(holder)) continue;
                if (holder.GetComponent<Rigidbody>() != null || holder.GetComponent<Animator>() != null || holder.GetComponent<BSObjectId>() != null || holder.GetComponent<BSBillboard>() != null) return false;
                if (named.Contains(holder.gameObject) && !HoldsBakedPiece(holder)) return false;
                if (holder == place) break;
            }
            return true;
        }

        // Its cap moves under the finger and its label stays on the console.
        static bool IsButton(Transform holder) => holder.Cast<Transform>().Any(part => part.name.StartsWith("ButtonCap"));

        // What the bake lights never moves, so neither does its holder, whatever a graph reads from it.
        static bool HoldsBakedPiece(Transform holder) => holder.GetComponentsInChildren<MeshRenderer>().Any(IsStillMesh);

        static HashSet<GameObject> NamedByGraphs()
        {
            var named = new HashSet<GameObject>();
            foreach (var variables in Object.FindObjectsByType<Variables>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            foreach (var declaration in variables.declarations)
                Note(declaration.value);
            return named;

            void Note(object value)
            {
                if (value is GameObject thing) named.Add(thing);
                else if (value is Component part && part != null) named.Add(part.gameObject);
                else if (value is IEnumerable list && !(value is string) && !(value is Object)) foreach (var item in list) Note(item);
            }
        }

        static IEnumerable<MeshRenderer> JoinMeshes(Transform holder, Transform place, MeshRenderer[] pieces)
        {
            if (pieces.Length < 2) return Enumerable.Empty<MeshRenderer>();
            var joined = Holder(holder, place, pieces[0].sharedMaterial.name);
            var toPlace = joined.transform.worldToLocalMatrix;
            var mesh = Combine(pieces.Select(piece => (piece.GetComponent<MeshFilter>().sharedMesh, toPlace * piece.transform.localToWorldMatrix)));
            LightmapUnwrap.Spaced(mesh, pieces[0].scaleInLightmap);
            LentLight.Lend(mesh, pieces[0].scaleInLightmap);
            var renderer = Draw(joined, mesh, pieces[0]);
            renderer.scaleInLightmap = pieces[0].scaleInLightmap;
            GameObjectUtility.SetStaticEditorFlags(joined, GameObjectUtility.GetStaticEditorFlags(pieces[0].gameObject));
            return pieces;
        }

        static IEnumerable<MeshRenderer> JoinWords(Transform holder, Transform place, MeshRenderer[] pieces)
        {
            var joined = Holder(holder, place, Words);
            Draw(joined, CombineWords(joined.transform, pieces), pieces[0]);
            SightLimits.Limit(joined, pieces.Max(piece => SightLimits.ReadableFrom(piece.GetComponent<TextMeshPro>().fontSize)));
            return pieces;
        }

        static Mesh CombineWords(Transform joined, MeshRenderer[] pieces)
        {
            var words = pieces.Select(piece => piece.GetComponent<TextMeshPro>()).ToArray();
            foreach (var text in words) text.ForceMeshUpdate(true, true);
            return Combine(words.Select(text => (Letters(text), joined.worldToLocalMatrix * text.transform.localToWorldMatrix)));
        }

        // TextMesh Pro keeps empty places for letters to come; a joined mesh carries only the letters there are.
        static Mesh Letters(TextMeshPro text)
        {
            var letters = Object.Instantiate(text.mesh);
            letters.triangles = letters.triangles.Take(text.textInfo.meshInfo[0].vertexCount / 4 * 6).ToArray();
            letters.Optimize();
            return letters;
        }

        static Mesh Combine(IEnumerable<(Mesh mesh, Matrix4x4 toPlace)> parts)
        {
            var pieces = parts.Select(part => new CombineInstance { mesh = part.mesh, transform = part.toPlace }).ToArray();
            var isLarge = pieces.Sum(piece => piece.mesh.vertexCount) > ushort.MaxValue;
            var mesh = new Mesh { indexFormat = isLarge ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.CombineMeshes(pieces, true, true);
            return mesh;
        }

        static GameObject Holder(Transform holder, Transform place, string kind)
        {
            // Its mesh file takes this name too, and one room can hold two groups of a kind that differ in their lightmap detail.
            var name = GameObjectUtility.GetUniqueNameForSibling(holder, $"{place.name} {kind}");
            var joined = new GameObject(name);
            joined.transform.SetParent(holder, false);
            joined.transform.SetPositionAndRotation(place.position, place.rotation);
            return joined;
        }

        static MeshRenderer Draw(GameObject joined, Mesh mesh, MeshRenderer like)
        {
            var path = $"{MeshFolder}/{joined.name.Replace(" ", "")}.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null) AssetDatabase.CreateAsset(saved = mesh, path);
            else Refill(saved, mesh);
            saved.name = Path.GetFileNameWithoutExtension(path);
            joined.AddComponent<MeshFilter>().sharedMesh = saved;
            var renderer = joined.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = like.sharedMaterial;
            renderer.shadowCastingMode = like.shadowCastingMode;
            renderer.receiveShadows = like.receiveShadows;
            renderer.receiveGI = like.receiveGI;
            renderer.lightProbeUsage = like.lightProbeUsage;
            renderer.reflectionProbeUsage = like.reflectionProbeUsage;
            return renderer;
        }

        // EditorUtility.CopySerialized writes the file but leaves the old shape on the graphics card.
        static void Refill(Mesh saved, Mesh mesh)
        {
            // Unity can hand back words without letters just after scripts reload, and signs without words look like nothing went wrong.
            if (mesh.vertexCount == 0) throw new System.InvalidOperationException($"'{saved.name}' came out empty, so its saved shape was kept. Run Join Still Pieces again.");
            saved.Clear(false);
            saved.indexFormat = mesh.indexFormat;
            saved.CombineMeshes(new[] { new CombineInstance { mesh = mesh } }, true, false);
            EditorUtility.SetDirty(saved);
        }
    }
}
