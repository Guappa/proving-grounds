using System.Linq;
using BS;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ColorUtility = UnityEngine.ColorUtility;

namespace TestField.Building
{
    // The arrival hall's directory and one board inside each area's way in, worded from FacilityLayout.json. Built once, then
    // edited in the scene, so a new status needs neither a new print nor a rebuilt hall.
    public static class StandingBoards
    {
        const string RootName = "Boards";
        const string NothingYet = "Tests are not built yet";
        const float Margin = 0.11f;
        static readonly Vector3 DirectorySpot = new Vector3(4.2f, 0f, -24f);
        // In the middle of the way in, facing whoever enters, with at least 1.1 m free on either side of it.
        static readonly Vector3 AreaSpot = new Vector3(0f, 0f, 4f);
        // From the gallery's west end.
        const float MixBoardGap = 1.5f;
        static readonly Color Quiet = new Color(0.66f, 0.69f, 0.71f);

        [MenuItem("Tools/Test Field/Build Boards")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, AddMissing);

        // Boards that already stand keep their words, except the directory, which lists every area.
        [MenuItem("Tools/Test Field/Bring Boards Up To Date")]
        public static void BringUpToDate()
        {
            var root = GameObject.Find(RootName);
            if (root == null) throw new System.InvalidOperationException($"No '{RootName}' in the open scene: run Tools > Test Field > Build Boards first.");
            AddMissing(root.transform);
            FootShadows.Lay();
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        static void AddMissing(Transform root)
        {
            var areas = FacilityLayout.Load();
            Directory(root, areas);
            // The lecture theatre holds no test and has a look of its own; the puzzle room's rules hang on the wall that faces its way in.
            foreach (var area in areas.Where(area => area.name != MeetingHall.Name && area.number != PuzzleRoomShell.Number && root.Find("Area" + area.Label) == null)) AreaBoard(root, area);
            if (root.Find("Mix") == null) MixBoard(root, FacilityLayout.Gallery());
            if (root.Find("Kit") == null) KitBoard(root);
        }

        static void AreaBoard(Transform root, FacilityLayout.Area area)
        {
            var ready = !string.IsNullOrEmpty(area.status);
            Board(root, "Area" + area.Label, area.Origin + area.Turn * AreaSpot, area.Turn, area.Label, area.name, area.purpose, ready ? area.status : NothingYet, ready ? ExperimentParts.Amber : Quiet);
        }

        // Things to carry from one room to another, and what to look for.
        static readonly (string Take, string To, string Ask)[] Mixes =
        {
            ("01  A crate", "10  The pool", "Does it float?"),
            ("09  The frost gun", "09  The cart's track", "Does the cart skid?"),
            ("11  The ball", "09  A trail of ice", "How far does it roll?"),
            ("11  The ball", "14  The lasers", "Do they notice it?"),
            ("12  The rod", "11  The ghost maze", "Which walls stop it?"),
            ("Hall  The phaser", "10  A friend on the boat", "Do they fall off?"),
        };

        static void MixBoard(Transform root, FacilityLayout.Area gallery)
        {
            const float middle = 1.7f, height = 0.74f, gap = 0.05f;
            var size = new Vector2(2.4f, 1.5f);
            var room = size.x - 2f * Margin;
            var board = Stand(root, "Mix", gallery.Origin + gallery.Turn * new Vector3(0f, 0f, gallery.depth - MixBoardGap), gallery.Turn.eulerAngles.y, "BayBoardStand", size, 1.65f, 2.115f, 1.29f);
            Print(board, "Title", "DOES IT MIX?", 1.1f, ExperimentParts.OffWhite, new Vector2(0f, 2.23f), new Vector2(room, 0.16f), TextAlignmentOptions.Left);
            var from = -room / 2f;
            foreach (var (heading, words, width) in new[]
                     { ("Take", Mixes.Select(mix => mix.Take.Replace("  ", "<pos=2.2em>")), 0.62f), ("To", Mixes.Select(mix => mix.To), 0.76f), ("Ask", Mixes.Select(mix => mix.Ask), 0.7f) })
            {
                Print(board, heading, $"<color=#{ColorUtility.ToHtmlStringRGB(ExperimentParts.Amber)}>{heading.ToUpperInvariant()}</color>\n" + string.Join("\n", words), 0.72f, Color.white,
                    new Vector2(from + width / 2f, middle), new Vector2(width, height), TextAlignmentOptions.TopLeft).lineSpacing = 12f;
                from += width + gap;
            }
            Print(board, "Note", "What you can carry works in every room, so try your own mixes too.\nThe numbers are the rooms.", 0.68f, ExperimentParts.OffWhite,
                new Vector2(0f, 1.12f), new Vector2(room, 0.28f), TextAlignmentOptions.TopLeft);
        }

        static void Board(Transform root, string part, Vector3 spot, Quaternion turn, string number, string name, string purpose, string status, Color statusColour)
        {
            const float centre = 1.42f;
            var numberWidth = number.Length > 0 ? 0.36f : 0f;
            var size = new Vector2(1.6f, 1.05f);
            var room = size.x - 2f * Margin;
            var board = Stand(root, part, spot, turn.eulerAngles.y, "AreaBoard", size, centre, 1.55f);
            if (number.Length > 0) Print(board, "Number", number, 2.5f, ExperimentParts.Amber, new Vector2(-room / 2f + numberWidth / 2f, 1.725f), new Vector2(numberWidth, 0.3f), TextAlignmentOptions.Left);
            Print(board, "Name", name, 1.05f, Color.white, new Vector2(numberWidth / 2f, 1.725f), new Vector2(room - numberWidth, 0.16f), TextAlignmentOptions.Left);
            Print(board, "Purpose", purpose, 0.8f, Color.white, new Vector2(0f, 1.38f), new Vector2(room, 0.12f), TextAlignmentOptions.Left);
            Print(board, "Status", status, 0.8f, statusColour, new Vector2(0f, 1.1f), new Vector2(room, 0.12f), TextAlignmentOptions.Left);
        }

        static void Directory(Transform root, FacilityLayout.Area[] areas)
        {
            const float centre = 1.5f, listMiddle = 1.58f, listHeight = 0.72f, footMiddle = 0.965f, footHeight = 0.34f, gap = 0.08f;
            var size = new Vector2(3.2f, 1.5f);
            var room = size.x - 2f * Margin;
            var column = (room - 2f * gap) / 3f;
            var old = root.Find("Directory");
            var board = Stand(root, "Directory", DirectorySpot, 0f, "DirectoryBoard", size, centre, 1.975f, 1.18f);
            board.SetAsFirstSibling();
            Print(board, "Title", "PROVING GROUNDS", 1.25f, ExperimentParts.OffWhite, new Vector2(0f, 2.08f), new Vector2(room, 0.18f), TextAlignmentOptions.Left);
            Column("Gallery", "First left", areas.Where(area => area.InGallery), -1, listMiddle, listHeight);
            Column("Left", "Further on, left", areas.Where(area => area.side == "west"), 0, listMiddle, listHeight, "<pos=1.9em>Guns");
            Column("Right", "Further on, right", areas.Where(area => area.side == "east" && area.name != MeetingHall.Name), 1, listMiddle, listHeight);
            Column("Meeting", "First right", areas.Where(area => area.name == MeetingHall.Name), -1, footMiddle, footHeight);
            Column("Outdoors", "Straight ahead", areas.Where(area => area.Outdoors), 0, footMiddle, footHeight);
            Column("Doorways", "Behind you", areas.Where(area => area.side == "south"), 1, footMiddle, footHeight);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            void Column(string name, string heading, System.Collections.Generic.IEnumerable<FacilityLayout.Area> listed, int place, float middle, float tall, params string[] first)
            {
                var amber = ColorUtility.ToHtmlStringRGB(ExperimentParts.Amber);
                var words = $"<color=#{amber}>{heading}</color>\n" + string.Join("\n", first.Concat(listed.Select(area => $"{area.Label}<pos=1.9em>{area.name}")));
                Print(board, name, words, 0.85f, Color.white, new Vector2(place * (column + gap), middle), new Vector2(column, tall), TextAlignmentOptions.TopLeft).lineSpacing = 8f;
            }
        }

        const string KitPage = "https://github.com/Guappa/AltspaceVR-Kit", KoFiPage = "https://ko-fi.com/guappa";
        internal const string KoFiPicture = "Assets/TestField/Textures/KoFiButton.png";
        // Across the hall from the directory.
        static readonly Vector3 KitSpot = new Vector3(-DirectorySpot.x, 0f, DirectorySpot.z);
        static readonly (string Heading, string[] Lines)[] KitSteps =
        {
            ("1 Start", new[] { "Open your agent in an", "empty folder and give", "it the kit’s link. It helps", "you set up." }),
            ("2 Ask", new[] { "“Create a cosy cabin", "world by a lake.”", "Or any other world.", "" }),
            ("3 It builds", new[] { "The agent opens the", "kit’s guide for each", "part, builds the world", "and checks it." }),
            ("4 Try it", new[] { "Walk around in it. Say", "what to change and", "what to add next.", "" }),
        };

        // All its words are two texts, so the whole board costs five draws.
        static void KitBoard(Transform root)
        {
            const float centre = 1.6f;
            var size = new Vector2(3.2f, 1.7f);
            var room = size.x - 2f * Margin;
            // Ko-fi's picture is 580 by 146, its corners rounded by a third of its height.
            var koFiButton = new Vector2(0.16f * 580f / 146f, 0.16f);
            var kitButton = new Vector2(koFiButton.x, 0.112f);
            var kitMiddle = new Vector2((room - kitButton.x) / 2f, 1.069f);
            var koFiMiddle = new Vector2(kitMiddle.x, 0.915f);
            var board = Stand(root, "Kit", KitSpot, 0f, "KitBoardStand", size, centre, 1.997f, 1.461f);
            ExperimentParts.Part(board, "KitBoardButton", BoardMeshes.FaceButton(kitMiddle, kitButton, 0.02f), ButtonMaterial(), false);
            ExperimentParts.Part(board, "KoFiButton", BoardMeshes.FaceButton(koFiMiddle, koFiButton, koFiButton.y * 0.33f), KoFiMaterial(), false);

            var amber = ColorUtility.ToHtmlStringRGB(ExperimentParts.Amber);
            var offWhite = ColorUtility.ToHtmlStringRGB(ExperimentParts.OffWhite);
            var slate = ColorUtility.ToHtmlStringRGB(ExperimentParts.Slate);
            string Across(System.Func<(string Heading, string[] Lines), string> words) => string.Concat(KitSteps.Select((step, place) => $"<pos={place * 254 / 10}.{place * 254 % 10}%>{words(step)}"));
            string Step(int line) => Across(step => step.Lines[line]);
            Rows(board, "Words", room, BoardMeshes.WordsDepth,
                (2.248f, 1.25f, offWhite, "BUILT WITH ALTSPACEVR-KIT"),
                (2.13f, 0.68f, offWhite, "A free kit for making Altspace worlds with an AI agent. You say what you want in plain words."),
                (2.05f, 0.68f, offWhite, "You need Unity and a coding agent, such as Claude Code or Codex."),
                (1.878f, 0.92f, amber, Across(step => step.Heading)),
                (1.768f, 0.7f, "FFFFFF", Step(0)), (1.684f, 0.7f, "FFFFFF", Step(1)), (1.6f, 0.7f, "FFFFFF", Step(2)), (1.516f, 0.7f, "FFFFFF", Step(3)),
                (1.358f, 0.76f, amber, "Get better results"),
                (1.26f, 0.7f, "FFFFFF", "Start with the world, then add one thing at a time.<pos=55.6%>Say how it should look and work."),
                (1.168f, 0.7f, "FFFFFF", "Show a picture of what you mean.<pos=55.6%>Test with a friend before you share it."));
            Rows(board, "Foot", room, BoardMeshes.ButtonWordsDepth,
                (1.045f, 0.68f, "FFFFFF", $"github.com/Guappa/AltspaceVR-Kit<pos=80.7%><color=#{slate}>OPEN THE PAGE</color>"),
                (0.9f, 0.68f, "FFFFFF", "ko-fi.com/guappa"),
                (0.822f, 0.56f, ColorUtility.ToHtmlStringRGB(Quiet), "Also in this world: water and frost gun by AltPlay, video screen by Fire-V-Player"));
            OpensPage(board, "Open page", kitMiddle, kitButton, "OpenKitPage", KitPage);
            OpensPage(board, "Open Ko-fi", koFiMiddle, koFiButton, "OpenKoFiPage", KoFiPage);
        }

        // Unlit, so the amber stays as bright as the words whatever the hall's light.
        static Material ButtonMaterial() => ExperimentParts.MaterialOnce("BoardButton", "Universal Render Pipeline/Unlit", made => made.SetColor("_BaseColor", ExperimentParts.Amber));

        static Material KoFiMaterial() => ExperimentParts.MaterialOnce("KoFiButton", "Universal Render Pipeline/Unlit", made => FacilityBuilder.SetTexture(made, KoFiPicture));

        // One text whose every line stands on a height of its own above the floor.
        internal static void Rows(Transform board, string name, float room, float depth, params (float Height, float Size, string Colour, string Words)[] rows)
        {
            const float metresPerUnit = 0.1f, below = 0.03f;
            var words = string.Concat(rows.Select((row, place) => System.FormattableString.Invariant($"<color=#{row.Colour}><size={row.Size}>{row.Words}</size></color>")
                + (place + 1 < rows.Length ? System.FormattableString.Invariant($"<line-height={(row.Height - rows[place + 1].Height) / metresPerUnit}>\n") : "")));
            var letters = FacilityFont.Load().faceInfo;
            var top = rows[0].Height + rows[0].Size * metresPerUnit * letters.ascentLine / letters.pointSize;
            var bottom = rows[rows.Length - 1].Height - below;
            var text = Print(board, name, words, rows[0].Size, Color.white, new Vector2(0f, (top + bottom) / 2f), new Vector2(room, top - bottom), TextAlignmentOptions.TopLeft);
            text.transform.localPosition += Vector3.forward * (depth - BoardMeshes.WordsDepth);
        }

        // Reaches past the board's front, as a press goes to the nearest clickable collider.
        static void OpensPage(Transform board, string name, Vector2 middle, Vector2 size, string graph, string address)
        {
            const float reach = 0.05f;
            var button = ExperimentParts.Child(board, name, new Vector3(middle.x, middle.y, BoardMeshes.ButtonWordsDepth));
            button.layer = LayerMask.NameToLayer("UI");
            button.AddComponent<BoxCollider>().size = new Vector3(size.x, size.y, reach);
            button.AddComponent<BSObjectId>();
            ExperimentParts.Run(button, PageGraph(graph, address));
        }

        static ScriptGraphAsset PageGraph(string name, string address)
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/{name}.asset");
            var open = writer.Add(new MenuOpenUrl());
            writer.Feed(address, open.url);
            writer.InOrder(writer.Add(new OnClick()).trigger, open);
            return writer.Save();
        }

        static Transform Stand(Transform root, string name, Vector3 spot, float turn, string mesh, Vector2 size, float centre, params float[] lineHeights)
        {
            var board = ExperimentParts.Child(root, name, spot, turn).transform;
            ExperimentParts.Part(board, mesh, BoardMeshes.Standing(size, centre, size.x - 2f * Margin, lineHeights), FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Solid(board, "Solid", new Vector3(0f, centre, BoardMeshes.HousingDepth / 2f), new Vector3(size.x, size.y, BoardMeshes.HousingDepth));
            return board;
        }

        static TextMeshPro Print(Transform board, string name, string words, float size, Color colour, Vector2 middle, Vector2 room, TextAlignmentOptions alignment) =>
            ExperimentParts.Words(board, name, words, size, colour, new Vector3(middle.x, middle.y, BoardMeshes.WordsDepth), room, alignment);
    }
}
