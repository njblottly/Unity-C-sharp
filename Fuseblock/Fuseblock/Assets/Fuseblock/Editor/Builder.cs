using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Fuseblock.EditorTools
{
    /// <summary>
    /// Rebuilds the whole prototype from code. You do not need this to play or to edit the game.
    /// Running it again replaces the generated art, prefabs and scenes, including any changes made by hand.
    /// </summary>
    public static partial class Builder
    {
        public const string MainScene = Base + "Scenes/Workshop.unity";
        public const string TestScene = Base + "Scenes/FusionTest.unity";

        [MenuItem("Tools/Fuseblock/Rebuild everything (replaces hand edits)")]
        static void RebuildMenu()
        {
            if (EditorUtility.DisplayDialog("Rebuild Fuseblock?",
                "This replaces the generated art, prefabs, recipes and both Fuseblock scenes. Changes you made to them by hand will be lost.", "Rebuild", "Cancel"))
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildAll();
        }

        public static void BuildAll()
        {
            BuildArt();
            BuildPrefabs();
            BuildWorkshopScene();
            BuildFusionTestScene();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(MainScene);
        }

        public static void BuildArt()
        {
            NameLayers();
            ArtForge.DrawAllSurfaces();
            ArtForge.DrawInterface();
            font = PixelFont.Build();
            SoundForge.MakeAll();
            MakeMaterials();
            AssetDatabase.SaveAssets();
        }

        public static void BuildPrefabs()
        {
            font = AssetDatabase.LoadAssetAtPath<Font>(ArtForge.Root + "Font/FuseblockPixel.fontsettings");
            if (M.Count == 0) MakeMaterials();
            BuildFrame();
            BuildSmallParts();
            BuildMaterialModels();
            MakeItems();
            MakeIcons();
            BuildEffects();
            BuildTrees();
            BuildRecipeViews();
            BuildBicyclePrefab();
            BuildPlayerPrefab();
            AssetDatabase.SaveAssets();
        }

        static void NameLayers()
        {
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = so.FindProperty("layers");
            void Name(int i, string n) { var p = layers.GetArrayElementAtIndex(i); if (string.IsNullOrEmpty(p.stringValue)) p.stringValue = n; }
            Name(PartLayer, "Part");
            Name(PlayerLayer, "Player");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- the player ----------

        static void BuildPlayerPrefab()
        {
            var root = new GameObject("Fuseblock game");
            var systems = Empty("Systems", root.transform, Vector3.zero).gameObject;
            var input = systems.AddComponent<GameInput>();
            input.controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Base + "Input/FuseblockControls.inputactions");
            systems.AddComponent<GameState>();
            var a = systems.AddComponent<GameAudio>();
            a.step = SoundForge.Clip("step"); a.hitStone = SoundForge.Clip("hit_stone"); a.hitSoft = SoundForge.Clip("hit_soft"); a.collect = SoundForge.Clip("collect");
            a.pickUp = SoundForge.Clip("pick_up"); a.putDown = SoundForge.Clip("put_down"); a.fuse = SoundForge.Clip("fuse"); a.reject = SoundForge.Clip("reject");
            a.detach = SoundForge.Clip("detach"); a.complete = SoundForge.Clip("complete"); a.stationStart = SoundForge.Clip("station_start");
            a.stationDone = SoundForge.Clip("station_done"); a.click = SoundForge.Clip("click"); a.finish = SoundForge.Clip("finish");

            var player = Empty("Player", root.transform, Vector3.zero).gameObject;
            player.layer = PlayerLayer;
            player.tag = "Player";
            var cc = player.AddComponent<CharacterController>();
            cc.radius = 0.3f; cc.height = 1.75f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.55f; cc.slopeLimit = 55f; cc.skinWidth = 0.03f;
            var motor = player.AddComponent<PlayerMotor>();
            motor.input = input;
            var camGo = Empty("Eyes", player.transform, new Vector3(0, 1.6f, 0)).gameObject;
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 260f; cam.fieldOfView = 68f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            motor.eye = cam;

            var satchel = player.AddComponent<Satchel>();
            var ghost = player.AddComponent<GhostPreview>();
            ghost.ghostMaterial = M["ghost"];
            var hands = player.AddComponent<PlayerHands>();
            hands.input = input; hands.satchel = satchel; hands.ghost = ghost;
            hands.handAnchor = Empty("Hands", camGo.transform, Vector3.zero);
            hands.fuseEffect = Fx("Fuse burst"); hands.completeEffect = Fx("Complete burst");
            hands.aimMask = (1 << 0) | (1 << PartLayer);

            // A little pick, held whenever the hands are empty.
            var f = new MeshForge { tiles = 4f };
            f.Box(0, 0.14f, 0, 0.032f, 0.42f, 0.032f, M["plank"]).Box(0, 0.35f, 0.02f, 0.045f, 0.055f, 0.2f, M["dark_steel"]);
            f.Box(0, 0.335f, 0.14f, 0.036f, 0.045f, 0.07f, M["steel"]).Box(0, 0.335f, -0.1f, 0.036f, 0.045f, 0.06f, M["steel"]);
            var toolPivot = Empty("Pick", camGo.transform, new Vector3(0.4f, -0.42f, 0.7f) * 0.45f, Quaternion.Euler(22, -28, -6));
            toolPivot.localScale = Vector3.one * (0.52f * 0.45f);
            var swing = Empty("Swing", toolPivot, Vector3.zero);
            var pick = f.Build("Tool_pick", swing);
            pick.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            hands.toolModel = swing;

            BuildHud(root.transform, input, hands, motor, satchel);
            SavePrefab(root, "Fuseblock game");
        }

        /// <summary>Adds the player, screen and systems to the open scene.</summary>
        static GameObject AddGame(Vector3 spawn, float yaw, Vector3 recovery)
        {
            var game = (GameObject)PrefabUtility.InstantiatePrefab(Prefab("Fuseblock game"));
            var motor = game.GetComponentInChildren<PlayerMotor>();
            var sp = Empty("Spawn point", null, spawn, Quaternion.Euler(0, yaw, 0));
            motor.transform.SetPositionAndRotation(spawn, Quaternion.Euler(0, yaw, 0));
            motor.spawnPoint = sp;
            game.GetComponentInChildren<GameState>().partRecoveryPoint = Empty("Lost parts come back here", null, recovery);
            foreach (var c in game.GetComponentsInChildren<Component>()) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            return game;
        }

        static void LightAndSky()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.82f);
            sun.intensity = 1.9f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.transform.rotation = Quaternion.Euler(44f, 38f, 0f);
            RenderSettings.sun = sun;

            string skyPath = Base + "Art/Materials/sky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null) { sky = new Material(Shader.Find("Skybox/Procedural")); AssetDatabase.CreateAsset(sky, skyPath); }
            sky.SetFloat("_SunSize", 0.04f);
            sky.SetFloat("_AtmosphereThickness", 0.9f);
            sky.SetColor("_SkyTint", new Color(0.55f, 0.55f, 0.52f));
            sky.SetColor("_GroundColor", new Color(0.62f, 0.68f, 0.7f));
            sky.SetFloat("_Exposure", 1.55f);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.7f, 0.8f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.57f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.32f, 0.28f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.82f, 0.86f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 190f;

            string volPath = Base + "Art/Workshop look.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(volPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, volPath);
                var tone = profile.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.Neutral);
                var bloom = profile.Add<Bloom>(); bloom.threshold.Override(1.1f); bloom.intensity.Override(0.35f); bloom.scatter.Override(0.5f);
                var vig = profile.Add<Vignette>(); vig.intensity.Override(0.18f);
                var col = profile.Add<ColorAdjustments>(); col.postExposure.Override(0.05f); col.saturation.Override(-8f); col.contrast.Override(6f);
                foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
                EditorUtility.SetDirty(profile);
            }
            var vol = new GameObject("Look").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        // ---------- scenes ----------

        public static void BuildWorkshopScene()
        {
            if (M.Count == 0) MakeMaterials();
            LoadItems();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            LightAndSky();
            var world = Empty("World", null, Vector3.zero);
            BuildTerrain(world);
            PlantThings(world);
            var shop = Empty("Workshop", null, Vector3.zero);
            BuildWorkbench(shop, new Vector3(-4.9f, 0, 2.2f));
            BuildFurnace(shop, new Vector3(-10.4f, 0, 1.6f));
            var stand = BuildStand(shop, new Vector3(3.6f, 0, 0.4f), 90f);
            stand.exitPose = Empty("Bicycle rolls to here", shop, new Vector3(0.6f, 0, 4.6f));
            BuildGathering(shop);

            // The ready-made saddle waits on a crate beside the stand.
            var crate = new MeshForge { tiles = 1.5f };
            crate.Box(6.1f, 0.35f, 1.6f, 0.7f, 0.7f, 0.7f, M["plank"]).Box(6.1f, 0.7f, 1.6f, 0.76f, 0.06f, 0.76f, M["plank_dark"]).Box(6.9f, 0.25f, 2f, 0.5f, 0.5f, 0.5f, M["plank"]);
            crate.Build("Saddle crate", shop, true);
            AddLoosePart("Saddle", new Vector3(6.1f, 0.74f, 1.6f), Quaternion.Euler(0, -140, 0));
            Signpost(shop, new Vector3(-2.2f, 0, 7.4f), 8f, "Trail", "wheel");

            AddGame(new Vector3(0.4f, 0.05f, -8.5f), 0f, new Vector3(2.5f, 1.5f, -2.5f));
            BuildFinish(world, Object.FindAnyObjectByType<Hud>());
            EditorSceneManager.SaveScene(scene, MainScene);
            AddToBuildList(MainScene);
        }

        /// <summary>The very first test: a frame on the stand and loose wheels on the floor.</summary>
        public static void BuildFusionTestScene()
        {
            if (M.Count == 0) MakeMaterials();
            LoadItems();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            LightAndSky();
            var f = new MeshForge { tiles = 1f };
            f.Box(0, -0.5f, 0, 24, 1, 24, M["trail"]);
            f.Build("Test floor", null, true);
            var stand = BuildStand(null, new Vector3(0, 0, 2f), 90f);
            stand.exitPose = Empty("Bicycle rolls to here", null, new Vector3(-3f, 0, 4f));
            var frame = AddLoosePart("Frame", stand.framePoint.transform.position, stand.framePoint.transform.rotation);
            var start = stand.gameObject.AddComponent<StartFused>();
            start.part = frame; start.point = stand.framePoint;
            AddLoosePart("Rim", new Vector3(-1.6f, 0.1f, -0.2f), Quaternion.Euler(0, 0, 90));
            AddLoosePart("Tyre", new Vector3(-2.6f, 0.1f, -0.2f), Quaternion.Euler(0, 0, 90));
            AddLoosePart("Rim", new Vector3(1.6f, 0.1f, -0.2f), Quaternion.Euler(0, 0, 90));
            AddLoosePart("Tyre", new Vector3(2.6f, 0.1f, -0.2f), Quaternion.Euler(0, 0, 90));
            AddLoosePart("Handlebars", new Vector3(-3f, 0.02f, 1.2f), Quaternion.identity);
            AddLoosePart("Saddle", new Vector3(3f, 0.02f, 1.2f), Quaternion.identity);
            AddLoosePart("Reflector", new Vector3(3.6f, 0.02f, 0.4f), Quaternion.Euler(90, 0, 0));
            AddGame(new Vector3(0, 0.05f, -2.5f), 0f, new Vector3(0, 1.5f, -1f));
            EditorSceneManager.SaveScene(scene, TestScene);
            AddToBuildList(TestScene);
        }

        static FusePart AddLoosePart(string prefab, Vector3 pos, Quaternion rot)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(Prefab("Parts/" + prefab));
            g.transform.SetPositionAndRotation(pos, rot);
            return g.GetComponent<FusePart>();
        }

        static void LoadItems()
        {
            font = AssetDatabase.LoadAssetAtPath<Font>(ArtForge.Root + "Font/FuseblockPixel.fontsettings");
            void L(string key, string name) => Items[key] = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Base + "Data/Items/" + name + ".asset");
            L("ore", "Iron ore"); L("ingot", "Iron ingot"); L("rubber", "Rubber scrap"); L("sand", "Sand"); L("glass", "Glass"); L("frame", "Bicycle frame");
            L("bars", "Handlebars"); L("rim", "Wheel rim"); L("tyre", "Tyre"); L("lens", "Reflector"); L("saddle", "Saddle"); L("wheel", "Wheel");
        }

        static void AddToBuildList(string path)
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (list.Exists(s => s.path == path)) return;
            list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
