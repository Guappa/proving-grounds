using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Every clip of the world's own sounds: how loud, how far it carries and how it is stored. Made by tools/sounds.
    public sealed class WorldSound
    {
        const string Folder = "Assets/TestField/Audio/Everywhere";
        const int BelowVoices = 200, BesideVoices = 128;

        public readonly string Name;
        public readonly float Volume, FullUntil, SilentFrom;
        public readonly bool Loops;
        // Nobody notices if its first play waits for the clip, so joining doesn't wait for it.
        readonly bool loadsWhenPlayed;

        WorldSound(string name, float volume, float fullUntil, float silentFrom, bool loops, bool loadsWhenPlayed = false)
        {
            Name = name;
            Volume = volume;
            FullUntil = fullUntil;
            SilentFrom = silentFrom;
            Loops = loops;
            this.loadsWhenPlayed = loadsWhenPlayed;
        }

        bool Positioned => SilentFrom > 0f;

        static WorldSound Everywhere(string name, float volume, bool loops) => new WorldSound(name, volume, 0f, 0f, loops);
        static WorldSound Loop(string name, float volume, float fullUntil, float silentFrom) => new WorldSound(name, volume, fullUntil, silentFrom, true);
        static WorldSound Once(string name, float volume, float silentFrom) => new WorldSound(name, volume, 1f, silentFrom, false);

        static WorldSound Whenever(string name, float volume, float silentFrom) => new WorldSound(name, volume, 1f, silentFrom, false, true);

        public static readonly WorldSound
            Underwater = Everywhere("Underwater", 0.4f, true),
            CartMotor = Loop("CartMotor", 0.26f, 1.5f, 22f),
            CartWhine = Loop("CartWhine", 0.13f, 1.5f, 22f),
            CartTyres = Loop("CartTyres", 0.12f, 1.5f, 16f),
            BoatMotor = Loop("BoatMotor", 0.21f, 1.5f, 22f),
            BoatWhine = Loop("BoatWhine", 0.105f, 1.5f, 22f),
            BoatWash = Loop("BoatWash", 0.105f, 1.5f, 20f),
            DoorSlide = Loop("DoorSlide", 0.35f, 1f, 12f),
            DoorStop = Once("DoorStop", 0.3f, 14f),
            ButtonPress = Once("ButtonPress", 0.45f, 8f),
            GripBar = Once("GripBar", 0.35f, 8f),
            BallBounce = Once("BallBounce", 0.5f, 20f),
            CrateHit = Once("CrateHit", 0.8f, 18f),
            HeavyCrateHit = Once("HeavyCrateHit", 0.5f, 25f),
            MalletHit = Once("MalletHit", 0.4f, 25f),
            MetalHit = Once("MetalHit", 0.8f, 16f),
            VehicleBump = Once("VehicleBump", 0.6f, 20f),
            HullBump = Once("HullBump", 0.45f, 20f),
            CartHonk = Once("CartHonk", 0.55f, 45f),
            CartHonkHeld = Loop("CartHonkHeld", 0.55f, 1f, 45f),
            PropSplash = Once("PropSplash", 0.42f, 22f),
            PlayerSplash = Everywhere("PlayerSplash", 0.48f, false),
            GoUnder = Everywhere("GoUnder", 0.3f, false),
            ComeUp = Everywhere("ComeUp", 0.35f, false),
            SwimFlow = Everywhere("SwimFlow", 0.27f, true),
            SwimPull = Everywhere("SwimPull", 0.125f, false),
            SwimBubbles = Everywhere("SwimBubbles", 0.125f, false),
            Teleport = Everywhere("Teleport", 0.22f, false);

        // For the games: their graphs play these through SoundGraphs.
        public static readonly WorldSound
            ChainSwing = Loop("ChainSwing", 0.35f, 1.5f, 18f),
            WreckingHit = Once("WreckingHit", 0.6f, 40f),
            TowerFall = Once("TowerFall", 0.5f, 35f),
            CatapultLoad = Once("CatapultLoad", 0.4f, 14f),
            CatapultFire = Once("CatapultFire", 0.55f, 35f),
            PotatoTick = Loop("PotatoTick", 0.45f, 1f, 16f),
            PotatoPop = Once("PotatoPop", 0.5f, 30f),
            MoonAir = Loop("MoonAir", 0.3f, 3f, 18f),
            SpeedPad = Once("SpeedPad", 0.28f, 18f),
            GrappleFire = Once("GrappleFire", 0.45f, 22f),
            GrappleReel = Loop("GrappleReel", 0.4f, 1.5f, 18f),
            HoverBall = Loop("HoverBall", 0.18f, 1f, 10f),
            TorchClick = Once("TorchClick", 0.4f, 6f),
            SecretFound = Whenever("SecretFound", 0.25f, 12f),
            LaserHum = Loop("LaserHum", 0.3f, 2f, 11f),
            LaserTrip = Once("LaserTrip", 0.4f, 25f),
            VaultDial = Once("VaultDial", 0.4f, 8f),
            VaultOpen = Once("VaultOpen", 0.5f, 30f),
            GhostPass = Whenever("GhostPass", 0.2f, 12f),
            TreasureLift = Once("TreasureLift", 0.45f, 16f),
            GateChime = Once("GateChime", 0.25f, 30f),
            CountBeep = Once("CountBeep", 0.25f, 30f),
            GoBeep = Once("GoBeep", 0.35f, 30f),
            GameWin = Whenever("GameWin", 0.28f, 30f),
            GameLose = Whenever("GameLose", 0.28f, 30f),
            StageChime = Whenever("StageChime", 0.25f, 45f),
            PanelBreak = Once("PanelBreak", 0.5f, 28f),
            TrainWheels = Loop("TrainWheels", 0.3f, 1.5f, 14f),
            TrainWhistle = Whenever("TrainWhistle", 0.25f, 25f);

        static readonly WorldSound[] All =
        {
            Underwater, CartMotor, CartWhine, CartTyres, BoatMotor, BoatWhine, BoatWash, DoorSlide, DoorStop, ButtonPress,
            GripBar,
            BallBounce, CrateHit, HeavyCrateHit, MalletHit, MetalHit, VehicleBump, HullBump, CartHonk, CartHonkHeld, PropSplash, PlayerSplash, GoUnder, ComeUp, SwimFlow, SwimPull, SwimBubbles, Teleport,
            ChainSwing, WreckingHit, TowerFall, CatapultLoad, CatapultFire, PotatoTick, PotatoPop, MoonAir, SpeedPad, GrappleFire, GrappleReel, HoverBall,
            TorchClick, SecretFound, LaserHum, LaserTrip, VaultDial, VaultOpen, GhostPass, TreasureLift, GateChime, CountBeep, GoBeep, GameWin, GameLose,
            StageChime, PanelBreak, TrainWheels, TrainWhistle,
        };

        // Name.wav, or its takes Name1.wav, Name2.wav and on.
        string[] Files()
        {
            var single = $"{Folder}/{Name}.wav";
            if (File.Exists(single)) return new[] { single };
            var takes = Enumerable.Range(1, 9).Select(take => $"{Folder}/{Name}{take}.wav").TakeWhile(File.Exists).ToArray();
            if (takes.Length == 0) throw new InvalidOperationException($"No clip for '{Name}' in {Folder}. Make it with: python tools/sounds/generate.py {Name}");
            return takes;
        }

        public List<AudioClip> Takes() => Files().Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToList();

        public AudioSource SourceOn(Transform parent, string holderName, Vector3 spot)
        {
            var holder = parent.Find(holderName);
            if (holder == null) holder = ExperimentParts.Child(parent, holderName, spot).transform;
            if (!holder.TryGetComponent<AudioSource>(out var source)) source = holder.gameObject.AddComponent<AudioSource>();
            source.clip = Loops ? Takes()[0] : null;
            source.loop = Loops;
            // A loop runs from the start and its graph only turns it up and down.
            source.playOnAwake = Loops;
            source.volume = Loops ? 0f : 1f;
            source.spatialBlend = Positioned ? 1f : 0f;
            source.dopplerLevel = 0f;
            source.bypassReverbZones = true;
            source.priority = Loops ? BelowVoices : BesideVoices;
            source.rolloffMode = AudioRolloffMode.Linear;
            if (Positioned) (source.minDistance, source.maxDistance) = (FullUntil, SilentFrom);
            EditorUtility.SetDirty(source);
            return source;
        }

        public static void ImportAll()
        {
            foreach (var sound in All)
                foreach (var path in sound.Files()) sound.SetImport(path);
        }

        void SetImport(string path)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            var wanted = new AudioImporterSampleSettings
            {
                loadType = Loops ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad,
                compressionFormat = Loops ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM,
                quality = 0.5f, preloadAudioData = !loadsWhenPlayed, sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
            };
            var inBackground = Loops || loadsWhenPlayed;
            var now = importer.defaultSampleSettings;
            var settings = new SerializedObject(importer);
            var normalize = settings.FindProperty("m_Normalize");
            if (now.loadType == wanted.loadType && now.compressionFormat == wanted.compressionFormat && importer.forceToMono == Positioned && importer.loadInBackground == inBackground && now.preloadAudioData == wanted.preloadAudioData && !normalize.boolValue) return;
            // Unity's Normalize would undo the levels set in the files.
            normalize.boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            importer.forceToMono = Positioned;
            importer.loadInBackground = inBackground;
            importer.defaultSampleSettings = wanted;
            importer.SaveAndReimport();
        }
    }
}
