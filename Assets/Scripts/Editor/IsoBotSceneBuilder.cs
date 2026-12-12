#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IsoBotSokoban.Editor
{
    /// <summary>
    /// One-click Editor builder that creates persistent procedural meshes/textures/materials in Assets/Generated/,
    /// builds the complete Level 01 3D environment directly in Edit Mode so it is immediately visible in Scene View & Hierarchy,
    /// configures URP Lighting, Pastel Skybox, Global Post-Processing Volume, Orbit/Zoom/Follow CameraRig,
    /// InputSystem EventSystem, Canvas HUD, and GameManager, then saves Assets/Scenes/IsoBotPuzzle.unity.
    /// </summary>
    public static class IsoBotSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/IsoBotPuzzle.unity";
        public const string SkyboxMatPath = "Assets/Materials/PastelSky.mat";
        public const string VolumeProfilePath = "Assets/Settings/IsoBotVolumeProfile.asset";
        public const string GeneratedRoot = "Assets/Generated";
        public const string GenMeshDir = "Assets/Generated/Meshes";
        public const string GenTexDir = "Assets/Generated/Textures";
        public const string GenMatDir = "Assets/Generated/Materials";

        [MenuItem("Tools/IsoBot Sokoban/Build Complete Game")]
        public static void BuildCompleteGameMenu()
        {
            string result = BuildAll();
            Debug.Log("[IsoBotSceneBuilder] " + result);
        }

        public static string BuildAll()
        {
            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/Materials");
            EnsureFolder("Assets/Settings");
            EnsureFolder(GeneratedRoot);
            EnsureFolder(GenMeshDir);
            EnsureFolder(GenTexDir);
            EnsureFolder(GenMatDir);

            // 1. Import TMP Essential Resources safely if missing
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                string cacheRoot = Path.GetFullPath("Library/PackageCache");
                if (Directory.Exists(cacheRoot))
                {
                    string[] matches = Directory.GetFiles(cacheRoot, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
                    if (matches.Length > 0)
                        AssetDatabase.ImportPackage(matches[0], false);
                }
            }

            // 2. Create Pastel Sky Gradient Skybox Material & URP Global Volume Profile
            Material skyMat = CreateOrUpdateSkyboxMaterial();
            VolumeProfile volProfile = CreateOrUpdateVolumeProfile();

            // 3. Persist procedural meshes, textures & materials to Assets/Generated/ so Scene View shows everything!
            var assets = SavePersistentEnvironmentAssets();

            // 4. Create fresh scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Environment lighting
            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = IsoPalette.AmbientSky;
            RenderSettings.ambientEquatorColor = IsoPalette.AmbientEquator;
            RenderSettings.ambientGroundColor = IsoPalette.AmbientGround;
            RenderSettings.fog = false;

            // 5. Main Camera (Orthographic Isometric with Orbit / Zoom / Follow + URP PostFX)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.55f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = true;

            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camData.antialiasingQuality = AntialiasingQuality.High;
            camData.volumeLayerMask = ~0;

            camGo.AddComponent<AudioListener>();
            var camRig = camGo.AddComponent<IsoCameraRig>();
            camRig.ConfigureForGrid(7, 7, true);

            // 6. Warm Sun Key Light + Cool Sky Fill Bounce
            var sunGo = new GameObject("SunKeyLight");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = IsoPalette.SunKeyLight;
            sun.intensity = 1.24f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.58f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.25f;
            sunGo.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
            RenderSettings.sun = sun;

            var fillGo = new GameObject("CoolBounceFill");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = IsoPalette.AmbientSky;
            fill.intensity = 0.26f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(28f, 145f, 0f);

            // 7. Global URP Post-Processing Volume
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = volProfile;

            // 8. EventSystem with InputSystemUIInputModule
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // 9. Game UI Canvas
            var canvasGo = new GameObject("GameCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            var hud = canvasGo.AddComponent<IsoHudController>();

            // 10. Audio & Core GameManager
            var audioGo = new GameObject("AudioManager");
            audioGo.AddComponent<SynthAudioManager>();

            var gmGo = new GameObject("SokobanGameManager");
            var gm = gmGo.AddComponent<SokobanGameManager>();
            var so = new SerializedObject(gm);
            so.FindProperty("cameraRig").objectReferenceValue = camRig;
            so.FindProperty("hud").objectReferenceValue = hud;
            so.ApplyModifiedPropertiesWithoutUndo();

            // 11. Build FULL Level 01 3D Environment directly into the scene (visible immediately in Scene View & Hierarchy!)
            BuildEditModeEnvironment(assets);

            // 12. Frame Scene View Camera directly onto the floating island so user sees it right away!
            FrameSceneViewOnIsland();

            // 13. Save Scene & Configure EditorBuildSettings
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return $"Built & saved {ScenePath} with full Edit-Mode 3D environment, Orbit/Zoom/Follow camera, and persistent assets in {GeneratedRoot}.";
        }

        // ==================== EDIT-MODE 3D ENVIRONMENT BUILDER ====================

        private class EnvAssets
        {
            public Mesh stoneTileMesh, crateMesh, boulderMesh, robotBodyMesh;
            public Mesh[] cloudMeshes;
            public Material stoneLightMat, stoneMidMat, mossBoulderMat, mossCapMat;
            public Material woodSideMat, robotBodyMat, robotSecMat, robotVisorMat, robotGlowMat;
            public Material gateSteelMat, gateFrameMat, gateAmberMat;
            public Material portalStoneMat, portalGoldMat, portalRuneMat, portalEnergyMat;
            public Material targetPlateMat, circuitMat, cloudMat;
            public Dictionary<PushRule, Material> crateTopMats = new Dictionary<PushRule, Material>();
        }

        private static EnvAssets SavePersistentEnvironmentAssets()
        {
            var a = new EnvAssets();
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Shader portalShader = Shader.Find("IsoBotSokoban/PortalEnergy") ?? urpLit;

            // Meshes
            a.stoneTileMesh = SaveMeshAsset(ProceduralMeshes.CreateBeveledBox(new Vector3(0.98f, 0.60f, 0.98f), 0.055f, "StoneTileBeveled"), $"{GenMeshDir}/StoneTileBeveled.asset");
            a.crateMesh = SaveMeshAsset(ProceduralMeshes.CreateBeveledBox(new Vector3(0.82f, 0.80f, 0.82f), 0.045f, "CrateBeveled"), $"{GenMeshDir}/CrateBeveled.asset");
            a.boulderMesh = SaveMeshAsset(ProceduralMeshes.CreateBeveledBox(new Vector3(0.46f, 0.40f, 0.46f), 0.065f, "BoulderBlockBeveled"), $"{GenMeshDir}/BoulderBlockBeveled.asset");
            a.robotBodyMesh = SaveMeshAsset(ProceduralMeshes.CreateBeveledBox(new Vector3(0.56f, 0.52f, 0.50f), 0.075f, "RobotBodyBeveled"), $"{GenMeshDir}/RobotBodyBeveled.asset");

            a.cloudMeshes = new Mesh[4];
            for (int i = 0; i < 4; i++)
                a.cloudMeshes[i] = SaveMeshAsset(ProceduralMeshes.GetFacetedCloudMesh(i), $"{GenMeshDir}/FacetedCloud_{i}.asset");

            // Textures saved as PNG so Unity serializes them cleanly into GitHub
            Texture2D stoneTex = SaveTexturePng(ProceduralTextures.GetStoneFloorTexture(), $"{GenTexDir}/StoneFloor.png");
            Texture2D woodSideTex = SaveTexturePng(ProceduralTextures.GetWoodSideTexture(SwitchColor.Green), $"{GenTexDir}/WoodCrateSide.png");
            Texture2D targetGreenTex = SaveTexturePng(ProceduralTextures.GetTargetPlateTexture(SwitchColor.Green), $"{GenTexDir}/TargetPlateGreen.png");

            // Materials
            a.stoneLightMat = SaveLitMat($"{GenMatDir}/StoneLight.mat", urpLit, IsoPalette.StoneLight, 0.22f, 0f, stoneTex);
            a.stoneMidMat = SaveLitMat($"{GenMatDir}/StoneMid.mat", urpLit, IsoPalette.StoneMid, 0.20f, 0f, stoneTex);
            a.mossBoulderMat = SaveLitMat($"{GenMatDir}/MossBoulder.mat", urpLit, IsoPalette.MossStone, 0.16f, 0f);
            a.mossCapMat = SaveLitMat($"{GenMatDir}/MossCap.mat", urpLit, IsoPalette.MossGreen, 0.18f, 0f);
            a.woodSideMat = SaveLitMat($"{GenMatDir}/WoodCrateSide.mat", urpLit, Color.white, 0.24f, 0.06f, woodSideTex);

            a.robotBodyMat = SaveLitMat($"{GenMatDir}/RobotBody.mat", urpLit, IsoPalette.RobotPrimary, 0.56f, 0.22f);
            a.robotSecMat = SaveLitMat($"{GenMatDir}/RobotSecondary.mat", urpLit, IsoPalette.RobotSecondary, 0.45f, 0.30f);
            a.robotVisorMat = SaveLitMat($"{GenMatDir}/RobotVisor.mat", urpLit, IsoPalette.RobotVisor, 0.85f, 0.15f);
            a.robotGlowMat = SaveEmissiveMat($"{GenMatDir}/RobotGlow.mat", urpLit, IsoPalette.RobotGlow, IsoPalette.RobotGlow * 2.2f);

            a.gateSteelMat = SaveLitMat($"{GenMatDir}/GateSteel.mat", urpLit, IsoPalette.GateSteel, 0.48f, 0.55f);
            a.gateFrameMat = SaveLitMat($"{GenMatDir}/GateFrame.mat", urpLit, IsoPalette.GateFrame, 0.35f, 0.45f);
            a.gateAmberMat = SaveEmissiveMat($"{GenMatDir}/GateStatusAmber.mat", urpLit, IsoPalette.UiWarnAmber, IsoPalette.UiWarnAmber * 1.2f);

            a.portalStoneMat = SaveLitMat($"{GenMatDir}/PortalStone.mat", urpLit, IsoPalette.PortalStone, 0.28f, 0.12f);
            a.portalGoldMat = SaveLitMat($"{GenMatDir}/PortalGold.mat", urpLit, IsoPalette.BrassGold, 0.65f, 0.65f);
            a.portalRuneMat = SaveEmissiveMat($"{GenMatDir}/PortalRune.mat", urpLit, IsoPalette.CircuitIdle, IsoPalette.CircuitIdle * 1.1f);

            a.portalEnergyMat = CreateOrLoadMat($"{GenMatDir}/PortalEnergy.mat", portalShader);
            a.portalEnergyMat.SetColor("_BaseColor", IsoPalette.CircuitIdle);
            a.portalEnergyMat.SetColor("_CoreColor", IsoPalette.CircuitActive);
            a.portalEnergyMat.SetFloat("_Intensity", 1.35f);
            a.portalEnergyMat.SetFloat("_Opacity", 0.42f);
            a.portalEnergyMat.SetFloat("_Speed", 1.0f);
            EditorUtility.SetDirty(a.portalEnergyMat);

            a.targetPlateMat = SaveLitMat($"{GenMatDir}/TargetPlateGreen.mat", urpLit, Color.white, 0.55f, 0f, targetGreenTex);
            a.targetPlateMat.EnableKeyword("_EMISSION");
            a.targetPlateMat.SetColor("_EmissionColor", IsoPalette.CircuitActive * 1.15f);
            EditorUtility.SetDirty(a.targetPlateMat);

            a.circuitMat = SaveEmissiveMat($"{GenMatDir}/CircuitGlow.mat", urpLit, IsoPalette.CircuitIdle, IsoPalette.CircuitIdle * 1.3f);

            a.cloudMat = SaveEmissiveMat($"{GenMatDir}/CloudSoft.mat", urpLit, IsoPalette.CloudLight, IsoPalette.CloudLight * 0.22f);

            PushRule[] rulesUsed = { PushRule.OnlyEast, PushRule.OnlyWest, PushRule.OnlyNorth, PushRule.OnlySouth };
            foreach (var r in rulesUsed)
            {
                Texture2D topTex = SaveTexturePng(ProceduralTextures.GetCrateTopTexture(r, SwitchColor.Green), $"{GenTexDir}/CrateTop_{r}.png");
                a.crateTopMats[r] = SaveLitMat($"{GenMatDir}/CrateTop_{r}.mat", urpLit, Color.white, 0.25f, 0.08f, topTex);
            }

            return a;
        }

        private static void BuildEditModeEnvironment(EnvAssets a)
        {
            var level = LevelCatalog.GetLevels()[0];
            int W = level.width;
            int H = level.height;

            var worldRoot = new GameObject("IsoBotWorld").transform;
            var islandRoot = new GameObject("LevelIsland").transform;
            islandRoot.SetParent(worldRoot, false);
            var tilesGroup = new GameObject("FloorTiles").transform;
            tilesGroup.SetParent(islandRoot, false);
            var wallsGroup = new GameObject("MossyStoneWalls").transform;
            wallsGroup.SetParent(islandRoot, false);
            var cratesGroup = new GameObject("WoodenCrates").transform;
            cratesGroup.SetParent(islandRoot, false);
            var gatesGroup = new GameObject("MetalGates").transform;
            gatesGroup.SetParent(islandRoot, false);
            var circuitsGroup = new GameObject("CircuitLines").transform;
            circuitsGroup.SetParent(islandRoot, false);
            var cloudsRoot = new GameObject("SkyClouds").transform;
            cloudsRoot.SetParent(worldRoot, false);

            var wallSet = new HashSet<Vector2Int>(level.walls);
            var targetSet = new HashSet<Vector2Int>();
            foreach (var t in level.targets) targetSet.Add(t.pos);

            // 1. Stone Island Floor Tiles + Mossy Stone Boulders + Target Plate
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    var pos = new Vector2Int(x, y);
                    Vector3 worldPos = GridHelper.GridToWorld(pos, W, H, 0f);

                    var tileGo = new GameObject($"Tile_{x}_{y}");
                    tileGo.transform.SetParent(tilesGroup, false);
                    tileGo.transform.position = worldPos;
                    tileGo.AddComponent<MeshFilter>().sharedMesh = a.stoneTileMesh;
                    tileGo.AddComponent<MeshRenderer>().sharedMaterial = (((x + y) & 1) == 0) ? a.stoneLightMat : a.stoneMidMat;

                    if (targetSet.Contains(pos))
                    {
                        var plate = CreateStaticPrimitive("GreenTargetPlate", PrimitiveType.Quad, tileGo.transform,
                            new Vector3(0f, 0.308f, 0f), new Vector3(0.84f, 0.84f, 1f), a.targetPlateMat);
                        plate.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    }

                    if (wallSet.Contains(pos))
                    {
                        BuildStaticBoulder(wallsGroup, $"MossyWall_{x}_{y}", worldPos + new Vector3(0f, GridHelper.TileTopY, 0f), x * 17 + y * 31, a);
                    }
                }
            }

            // 2. Glowing Circuit Ribbons
            float cy = GridHelper.TileTopY + 0.018f;
            for (int cIdx = 0; cIdx < level.circuits.Count; cIdx++)
            {
                var cDef = level.circuits[cIdx];
                for (int i = 0; i < cDef.waypoints.Length - 1; i++)
                {
                    Vector3 pA = GridHelper.GridToWorld(cDef.waypoints[i], W, H, cy);
                    Vector3 pB = GridHelper.GridToWorld(cDef.waypoints[i + 1], W, H, cy);
                    Vector3 diff = pB - pA;
                    if (diff.magnitude < 0.001f) continue;

                    var seg = CreateStaticPrimitive($"Circuit_{cIdx}_{i}", PrimitiveType.Quad, circuitsGroup,
                        (pA + pB) * 0.5f, new Vector3(0.068f, diff.magnitude + 0.05f, 1f), a.circuitMat);
                    seg.transform.rotation = Quaternion.LookRotation(diff.normalized, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
                }
            }

            // 3. Wooden Directional Crates
            for (int i = 0; i < level.crates.Count; i++)
            {
                var c = level.crates[i];
                var crateRoot = new GameObject($"WoodenCrate_{i}_{c.rule}").transform;
                crateRoot.SetParent(cratesGroup, false);
                crateRoot.position = GridHelper.GridToWorld(c.startPos, W, H);

                var body = new GameObject("Body");
                body.transform.SetParent(crateRoot, false);
                body.transform.localPosition = new Vector3(0f, 0.40f, 0f);
                body.AddComponent<MeshFilter>().sharedMesh = a.crateMesh;
                body.AddComponent<MeshRenderer>().sharedMaterial = a.woodSideMat;

                if (a.crateTopMats.TryGetValue(c.rule, out var topMat))
                {
                    var top = CreateStaticPrimitive("ArrowTop", PrimitiveType.Quad, body.transform,
                        new Vector3(0f, 0.404f, 0f), new Vector3(0.75f, 0.75f, 1f), topMat);
                    top.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
            }

            // 4. Sliding Metal Gates
            for (int i = 0; i < level.gates.Count; i++)
            {
                var g = level.gates[i];
                Vector3 pA = GridHelper.GridToWorld(g.tileA, W, H);
                Vector3 pB = GridHelper.GridToWorld(g.tileB, W, H);
                var gateRoot = new GameObject($"MetalGate_{i}").transform;
                gateRoot.SetParent(gatesGroup, false);
                gateRoot.position = (pA + pB) * 0.5f;
                gateRoot.rotation = Quaternion.LookRotation((pB - pA).normalized, Vector3.up);

                CreateStaticPrimitive("PostL", PrimitiveType.Cube, gateRoot, new Vector3(-0.46f, 0.38f, 0f), new Vector3(0.13f, 0.78f, 0.16f), a.gateFrameMat);
                CreateStaticPrimitive("PostR", PrimitiveType.Cube, gateRoot, new Vector3( 0.46f, 0.38f, 0f), new Vector3(0.13f, 0.78f, 0.16f), a.gateFrameMat);
                CreateStaticPrimitive("SteelSlab", PrimitiveType.Cube, gateRoot, new Vector3(0f, 0.36f, 0f), new Vector3(0.84f, 0.66f, 0.11f), a.gateSteelMat);
                CreateStaticPrimitive("StatusLight", PrimitiveType.Cube, gateRoot, new Vector3(0f, 0.71f, 0f), new Vector3(0.46f, 0.045f, 0.08f), a.gateAmberMat);
            }

            // 5. Exit Portal Archway
            var portalRoot = new GameObject("ExitPortal").transform;
            portalRoot.SetParent(islandRoot, false);
            portalRoot.position = GridHelper.GridToWorld(level.portalPos, W, H);
            portalRoot.rotation = Quaternion.Euler(0f, -90f, 0f);

            CreateStaticPrimitive("PillarL", PrimitiveType.Cube, portalRoot, new Vector3(-0.37f, 0.62f, 0f), new Vector3(0.22f, 0.98f, 0.26f), a.portalStoneMat);
            CreateStaticPrimitive("PillarR", PrimitiveType.Cube, portalRoot, new Vector3( 0.37f, 0.62f, 0f), new Vector3(0.22f, 0.98f, 0.26f), a.portalStoneMat);
            var shL = CreateStaticPrimitive("ShoulderL", PrimitiveType.Cube, portalRoot, new Vector3(-0.23f, 1.19f, 0f), new Vector3(0.35f, 0.19f, 0.26f), a.portalStoneMat);
            shL.transform.localRotation = Quaternion.Euler(0f, 0f, 38f);
            var shR = CreateStaticPrimitive("ShoulderR", PrimitiveType.Cube, portalRoot, new Vector3( 0.23f, 1.19f, 0f), new Vector3(0.35f, 0.19f, 0.26f), a.portalStoneMat);
            shR.transform.localRotation = Quaternion.Euler(0f, 0f, -38f);
            CreateStaticPrimitive("GoldenKeystone", PrimitiveType.Cube, portalRoot, new Vector3(0f, 1.33f, 0f), new Vector3(0.28f, 0.20f, 0.29f), a.portalGoldMat);
            CreateStaticPrimitive("PortalEnergyField", PrimitiveType.Quad, portalRoot, new Vector3(0f, 0.64f, 0f), new Vector3(0.56f, 1.12f, 1f), a.portalEnergyMat);
            var crys = CreateStaticPrimitive("PortalCrystal", PrimitiveType.Cube, portalRoot, new Vector3(0f, 0.64f, 0f), new Vector3(0.16f, 0.16f, 0.04f), a.portalRuneMat);
            crys.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            // 6. Player Blue Robot in Center Courtyard
            BuildStaticRobot(islandRoot, GridHelper.GridToWorld(level.playerStart, W, H), GridHelper.ToYawDegrees(level.startFacing), a);

            // 7. Surrounding Floating Low-Poly Sky Clouds
            var cloudSpecs = new (Vector3 pos, Vector3 scale, int variant)[]
            {
                (new Vector3(-5.0f,  0.6f,  4.8f), new Vector3(1.10f, 0.78f, 0.95f), 0),
                (new Vector3(-6.1f, -0.5f,  1.6f), new Vector3(1.12f, 0.78f, 0.95f), 1),
                (new Vector3( 5.8f,  0.6f,  4.4f), new Vector3(1.25f, 0.86f, 1.00f), 2),
                (new Vector3( 5.3f, -1.6f, -4.4f), new Vector3(2.35f, 1.45f, 1.95f), 3),
                (new Vector3(-4.8f, -2.0f, -3.0f), new Vector3(1.25f, 0.85f, 1.05f), 0),
            };
            for (int i = 0; i < cloudSpecs.Length; i++)
            {
                var go = new GameObject("SkyCloud_" + i);
                go.transform.SetParent(cloudsRoot, false);
                go.transform.position = cloudSpecs[i].pos;
                go.transform.localScale = cloudSpecs[i].scale;
                go.transform.rotation = Quaternion.Euler(0f, 45f + i * 25f, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = a.cloudMeshes[cloudSpecs[i].variant];
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = a.cloudMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        private static void BuildStaticBoulder(Transform parent, string name, Vector3 pos, int seed, EnvAssets a)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            var rng = new System.Random(seed + 1337);
            CreateStaticPrimitive("MossBase", PrimitiveType.Cube, root, new Vector3(0f, 0.035f, 0f), new Vector3(0.84f, 0.07f, 0.84f), a.mossCapMat);

            Vector3[] offsets =
            {
                new Vector3(-0.21f, 0.22f, -0.20f),
                new Vector3( 0.21f, 0.24f, -0.19f),
                new Vector3(-0.20f, 0.25f,  0.21f),
                new Vector3( 0.20f, 0.21f,  0.20f)
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                var stone = new GameObject("Rock_" + i);
                stone.transform.SetParent(root, false);
                float hScale = 0.95f + (float)rng.NextDouble() * 0.42f;
                stone.transform.localPosition = new Vector3(offsets[i].x, 0.22f * hScale + 0.06f, offsets[i].z);
                stone.transform.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 14.0 - 7.0), 0f);
                stone.transform.localScale = new Vector3(0.96f, hScale, 0.96f);
                stone.AddComponent<MeshFilter>().sharedMesh = a.boulderMesh;
                stone.AddComponent<MeshRenderer>().sharedMaterial = a.mossBoulderMat;

                if ((i + seed) % 2 == 0)
                    CreateStaticPrimitive("MossTuft", PrimitiveType.Cube, stone.transform, new Vector3(0.03f, 0.21f, -0.02f), new Vector3(0.32f, 0.06f, 0.28f), a.mossCapMat);
            }

            var crown = new GameObject("CrownRock");
            crown.transform.SetParent(root, false);
            crown.transform.localPosition = new Vector3(0f, 0.60f, 0f);
            crown.transform.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 20.0 - 10.0), 0f);
            crown.transform.localScale = new Vector3(1.18f, 0.68f, 1.18f);
            crown.AddComponent<MeshFilter>().sharedMesh = a.boulderMesh;
            crown.AddComponent<MeshRenderer>().sharedMaterial = a.mossBoulderMat;
        }

        private static void BuildStaticRobot(Transform parent, Vector3 pos, float yaw, EnvAssets a)
        {
            var root = new GameObject("PlayerRobot").transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);

            CreateStaticPrimitive("LeftLeg", PrimitiveType.Capsule, root, new Vector3(-0.14f, 0.14f, 0f), new Vector3(0.14f, 0.14f, 0.14f), a.robotSecMat);
            CreateStaticPrimitive("RightLeg", PrimitiveType.Capsule, root, new Vector3( 0.14f, 0.14f, 0f), new Vector3(0.14f, 0.14f, 0.14f), a.robotSecMat);

            var body = new GameObject("Chassis");
            body.transform.SetParent(root, false);
            body.transform.localPosition = new Vector3(0f, 0.46f, 0f);
            body.AddComponent<MeshFilter>().sharedMesh = a.robotBodyMesh;
            body.AddComponent<MeshRenderer>().sharedMaterial = a.robotBodyMat;

            CreateStaticPrimitive("VisorScreen", PrimitiveType.Cube, body.transform, new Vector3(0f, 0.01f, 0.248f), new Vector3(0.39f, 0.31f, 0.03f), a.robotVisorMat);
            CreateStaticPrimitive("EyeL", PrimitiveType.Capsule, body.transform, new Vector3(-0.085f, 0.045f, 0.264f), new Vector3(0.055f, 0.052f, 0.02f), a.robotGlowMat);
            CreateStaticPrimitive("EyeR", PrimitiveType.Capsule, body.transform, new Vector3( 0.085f, 0.045f, 0.264f), new Vector3(0.055f, 0.052f, 0.02f), a.robotGlowMat);
            CreateStaticPrimitive("Smile", PrimitiveType.Cube, body.transform, new Vector3(0f, -0.068f, 0.264f), new Vector3(0.11f, 0.024f, 0.015f), a.robotGlowMat);
            CreateStaticPrimitive("AntennaTipL", PrimitiveType.Sphere, body.transform, new Vector3(-0.15f, 0.44f, 0.02f), new Vector3(0.085f, 0.085f, 0.085f), a.robotGlowMat);
            CreateStaticPrimitive("AntennaTipR", PrimitiveType.Sphere, body.transform, new Vector3( 0.15f, 0.44f, 0.02f), new Vector3(0.085f, 0.085f, 0.085f), a.robotGlowMat);
            CreateStaticPrimitive("ArmL", PrimitiveType.Capsule, body.transform, new Vector3(-0.33f, -0.08f, 0.03f), new Vector3(0.08f, 0.11f, 0.08f), a.robotBodyMat);
            CreateStaticPrimitive("ArmR", PrimitiveType.Capsule, body.transform, new Vector3( 0.33f, -0.08f, 0.03f), new Vector3(0.08f, 0.11f, 0.08f), a.robotBodyMat);
        }

        private static GameObject CreateStaticPrimitive(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static void FrameSceneViewOnIsland()
        {
            var sv = SceneView.lastActiveSceneView;
            if (sv != null)
            {
                sv.LookAt(new Vector3(0f, 0.35f, 0f), Quaternion.Euler(36f, 34f, 0f), 9.5f, false, true);
                sv.Repaint();
            }
        }

        // ==================== ASSET PERSISTENCE HELPERS ====================

        private static Mesh SaveMeshAsset(Mesh mesh, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null) AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(mesh, assetPath);
            return AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        }

        private static Texture2D SaveTexturePng(Texture2D tex, string assetPath)
        {
            byte[] png = tex.EncodeToPNG();
            string fullPath = Path.GetFullPath(assetPath);
            File.WriteAllBytes(fullPath, png);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Material CreateOrLoadMat(string assetPath, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }
            return mat;
        }

        private static Material SaveLitMat(string assetPath, Shader shader, Color color, float smoothness, float metallic, Texture2D tex = null)
        {
            var mat = CreateOrLoadMat(assetPath, shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material SaveEmissiveMat(string assetPath, Shader shader, Color baseColor, Color emissionHdr)
        {
            var mat = SaveLitMat(assetPath, shader, baseColor, 0.35f, 0f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionHdr);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateSkyboxMaterial()
        {
            Shader skyShader = Shader.Find("IsoBotSokoban/PastelSkyGradient");
            if (skyShader == null)
                throw new System.Exception("Shader 'IsoBotSokoban/PastelSkyGradient' not found!");

            var mat = CreateOrLoadMat(SkyboxMatPath, skyShader);
            mat.SetColor("_TopColor", IsoPalette.SkyTop);
            mat.SetColor("_MidColor", IsoPalette.SkyMid);
            mat.SetColor("_BottomColor", IsoPalette.SkyBottom);
            mat.SetColor("_SunColor", IsoPalette.SunKeyLight);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static VolumeProfile CreateOrUpdateVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet<Tonemapping>(out var tone))
                tone = profile.Add<Tonemapping>(true);
            tone.active = true;
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            if (!profile.TryGet<Bloom>(out var bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.05f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.36f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.64f;

            if (!profile.TryGet<ColorAdjustments>(out var colorAdj))
                colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.08f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 6f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 9f;

            if (!profile.TryGet<Vignette>(out var vig))
                vig = profile.Add<Vignette>(true);
            vig.active = true;
            vig.color.overrideState = true;
            vig.color.value = IsoPalette.UiDarkSlate;
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.16f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.48f;

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            string folderName = Path.GetFileName(assetPath);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
#endif
