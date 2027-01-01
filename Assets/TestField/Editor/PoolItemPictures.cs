using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Pictures of loose items on the pool's floor beside the tiles, from the deck, the slope and under water, without Play mode. All is put back afterwards.
    public static class PoolItemPictures
    {
        const string Folder = "Temp/pool-items";
        const int Wide = 1600, High = 900;
        const float Level = -0.15f, Deep = 2.5f, Slope = 2.5f / 16f, Clear = 0.005f;
        // As many as the water's own cells in PoolShape.hlsl.
        const int CellsWide = 196, CellsAcross = 84;
        static readonly Vector2 Size = new Vector2(28f, 12f);
        // One of each kind there is, and where along the pool it lies: from the deep end up the slope, the last ones half out of the water.
        static readonly (string path, float along, float across)[] Kinds =
        {
            ("TreasureDive/Treasure bar", -29.2f, 87.2f), ("TreasureDive/Treasure cup", -28f, 86.6f), ("LookSample/Crate20Kg", -26.6f, 87.6f), ("LookSample/Ball4Kg", -25.4f, 86.4f), ("LookSample/Mallet5Kg", -24.2f, 87.4f),
            ("PhaserRange/Phaser", -23f, 86.6f), ("SecretTorch/Hand lamp", -21.8f, 87.4f), ("VaultHeist/Vault plug", -20.4f, 86.8f), ("HotPotato/Hot potato", -18.8f, 87.6f), ("LookSample/Crate2Kg", -8f, 87f), ("SharedAndYours/Shared table/Shared ball", -7.4f, 88f), ("AltPlayFrost/Frost crystal 1", -24.6f, 88.4f), ("TreasureDive/Treasure coin", -27.5f, 85f),
        };
        static readonly (string name, Vector3 eye, Vector3 at, float view)[] Views =
        {
            ("deck", new Vector3(-28f, 1.65f, 82.2f), new Vector3(-27f, -2.3f, 87f), 60f), ("cup", new Vector3(-28f, 1.65f, 82.4f), new Vector3(-28f, -2.4f, 86.6f), 24f),
            ("slope", new Vector3(-6f, 1.5f, 87.5f), new Vector3(-13f, -1f, 87.3f), 62f), ("under", new Vector3(-23f, -1.2f, 91f), new Vector3(-25.5f, -2.3f, 87f), 75f),
        };

        public static string Take(string name)
        {
            Directory.CreateDirectory(Folder);
            var moved = new List<(Transform item, Vector3 spot, Quaternion turn)>();
            var camera = new GameObject("Pool item camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            var film = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var picture = new Texture2D(Wide, High, TextureFormat.RGB24, false);
            var water = StillWater();
            var drawn = new[] { "Lining", "Surface" }.Select(part => GameObject.Find("AltPlayPool/" + part).GetComponent<Renderer>()).ToList();
            var wet = WetLook.Coat();
            var dry = new List<(Renderer part, Material[] looks)>();
            try
            {
                foreach (var (path, along, across) in Kinds)
                {
                    var item = GameObject.Find(path).transform;
                    moved.Add((item, item.position, item.rotation));
                    item.SetPositionAndRotation(new Vector3(along, 0f, across), Quaternion.Euler(0f, 35f, 0f));
                    var foot = Solids(item).Min(solid => solid.bounds.min.y);
                    item.position += Vector3.up * (Mathf.Max(-2.5f, (along + 5f) * 2.5f / 16f) + Clear - foot);
                }
                foreach (var part in moved.SelectMany(entry => entry.item.GetComponentsInChildren<MeshRenderer>()).Where(WetLook.Takes))
                {
                    dry.Add((part, part.sharedMaterials));
                    part.sharedMaterials = new[] { part.sharedMaterial, wet };
                    drawn.Add(part);
                }
                var still = new MaterialPropertyBlock();
                still.SetTexture("_Surf", water);
                still.SetTexture("_Foam", Texture2D.blackTexture);
                foreach (var part in drawn) part.SetPropertyBlock(still);
                (camera.targetTexture, camera.nearClipPlane, camera.farClipPlane) = (film, 0.05f, 900f);
                foreach (var (view, eye, at, angle) in Views)
                {
                    camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
                    camera.fieldOfView = angle;
                    camera.Render();
                    RenderTexture.active = film;
                    picture.ReadPixels(new Rect(0f, 0f, Wide, High), 0, 0);
                    File.WriteAllBytes($"{Folder}/{name}-{view}.png", picture.EncodeToPNG());
                }
            }
            finally
            {
                foreach (var part in drawn) part.SetPropertyBlock(null);
                foreach (var (part, looks) in dry) part.sharedMaterials = looks;
                foreach (var (item, spot, turn) in moved) item.SetPositionAndRotation(spot, turn);
                Physics.SyncTransforms();
                RenderTexture.active = null;
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(film);
                Object.DestroyImmediate(picture);
                Object.DestroyImmediate(water);
            }
            return Folder;
        }

        // The water's own picture of itself (height, depth, slope), as good as calm: it moves only in Play mode.
        static Texture2D StillWater()
        {
            var water = new Texture2D(CellsWide, CellsAcross, TextureFormat.RGBAFloat, false, true) { wrapMode = TextureWrapMode.Clamp };
            var cells = new Color[CellsWide * CellsAcross];
            for (var index = 0; index < cells.Length; index++)
            {
                float x = ((index % CellsWide + 0.5f) / CellsWide - 0.5f) * Size.x, z = ((index / CellsWide + 0.5f) / CellsAcross - 0.5f) * Size.y;
                var depth = Level - Mathf.Max(-Deep, (x - Size.x / 2f) * Slope);
                cells[index] = new Color(Level, depth, 0.02f * Mathf.Sin(2.1f * x + z), 0.02f * Mathf.Sin(1.7f * z - 0.6f * x));
            }
            water.SetPixels(cells);
            water.Apply();
            return water;
        }

        static IEnumerable<Collider> Solids(Transform item)
        {
            Physics.SyncTransforms();
            return item.GetComponentsInChildren<Collider>().Where(solid => !solid.isTrigger);
        }
    }
}
