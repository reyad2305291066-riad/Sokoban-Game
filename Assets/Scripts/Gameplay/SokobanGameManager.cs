using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace IsoBotSokoban
{
    /// <summary>
    /// Core game manager and state machine for IsoBot Sokoban.
    /// Owns level loading, procedural island/prop instantiation, directional crate rules,
    /// color-coded switches, edge gates, fragile collapsing tiles, multi-step Undo (Z),
    /// Restart (R), Input System keyboard + touch/mouse swipe + click-to-move, pooled VFX, and progress saving.
    /// </summary>
    public class SokobanGameManager : MonoBehaviour
    {
        public static SokobanGameManager Instance { get; private set; }

        [Header("Scene References")]
        [SerializeField] private IsoCameraRig cameraRig;
        [SerializeField] private IsoHudController hud;

        [Header("Gameplay Tuning")]
        [SerializeField] private float moveDuration = 0.145f;
        [SerializeField] private float bumpDuration = 0.16f;
        [SerializeField] private float swipeThresholdPixels = 36f;

        public GameState CurrentState { get; private set; } = GameState.Title;
        public int CurrentLevelIndex { get; private set; }
        public int MovesUsed { get; private set; }
        public int MoveLimit => _currentLevel != null ? _currentLevel.moveLimit : 12;
        public int TotalLevels => _levels != null ? _levels.Count : 0;
        public LevelDef CurrentLevel => _currentLevel;
        public IsoCameraRig CameraRig => cameraRig;
        public bool IsPortalUnlocked { get; private set; }
        public bool CanUndo => _undoStack.Count > 0 && CurrentState == GameState.Playing;

        private List<LevelDef> _levels;
        private LevelDef _currentLevel;
        private Transform _worldRoot;
        private Transform _levelRoot;
        private Transform _cloudsRoot;

        // Shared palette materials
        private Shader _urpLit;
        private Shader _urpUnlit;
        private Shader _portalShader;
        private Material _stoneLightMat;
        private Material _stoneMidMat;
        private Material _fragileMat;
        private Material _mossBoulderMat;
        private Material _mossCapMat;
        private Material _woodGreenMat;
        private Material _woodRedMat;
        private Material _woodBlueMat;
        private Material _robotBodyMat;
        private Material _robotSecMat;
        private Material _robotVisorMat;
        private Material _robotGlowMat;
        private Material _gateSteelMat;
        private Material _gateFrameMat;
        private Material _portalStoneMat;
        private Material _portalGoldMat;
        private Material _cloudMat;
        private Material _selectTileMat;

        // Runtime grid state
        private Vector2Int _playerPos;
        private GridDir _playerFacing;
        private RobotVisual _robot;
        private Transform _playerSelectTile;
        private Transform _hoverTileGlow;
        private PortalVisual _portal;

        private readonly Dictionary<Vector2Int, TileVisual> _tiles = new Dictionary<Vector2Int, TileVisual>();
        private readonly HashSet<Vector2Int> _walls = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _fragiles = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _brokenFragiles = new HashSet<Vector2Int>();
        private readonly Dictionary<Vector2Int, TargetDef> _targets = new Dictionary<Vector2Int, TargetDef>();
        private readonly List<CrateVisual> _crates = new List<CrateVisual>();
        private readonly List<GateVisual> _gates = new List<GateVisual>();
        private readonly Dictionary<string, GateVisual> _gateLookup = new Dictionary<string, GateVisual>();
        private readonly List<CircuitLineVisual> _circuits = new List<CircuitLineVisual>();
        private readonly Stack<MoveSnapshot> _undoStack = new Stack<MoveSnapshot>();

        // Pooled particle systems (no per-event Instantiate!)
        private ParticleSystem _stepPuffFx;
        private ParticleSystem _switchBurstFx;
        private ParticleSystem _confettiFx;

        private bool _isAnimating;
        private Coroutine _moveCoroutine;
        private Coroutine _transitionCoroutine;
        private GridDir? _bufferedDir;
        private bool _pointerDown;
        private Vector2 _pointerStart;

        private const string PrefStarsPrefix = "IsoBot_Stars_L";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (cameraRig == null && Camera.main != null)
                cameraRig = Camera.main.GetComponent<IsoCameraRig>();
            if (hud == null)
                hud = FindAnyObjectByType<IsoHudController>();

            if (FindAnyObjectByType<SynthAudioManager>() == null)
            {
                var audioGo = new GameObject("AudioManager");
                audioGo.AddComponent<SynthAudioManager>();
            }

            _levels = LevelCatalog.GetLevels();
            InitSharedMaterials();
            BuildWorldRoots();
            BuildPooledVfx();
            SpawnDecorativeClouds();
        }

        private void Start()
        {
            LoadLevelInternal(0, false);
            EnterState(GameState.Title, true);
        }

        private void InitSharedMaterials()
        {
            _urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _urpUnlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            _portalShader = Shader.Find("IsoBotSokoban/PortalEnergy") ?? _urpUnlit;

            _stoneLightMat = MakeLitMat("StoneLight", IsoPalette.StoneLight, 0.22f, 0.0f, ProceduralTextures.GetStoneFloorTexture());
            _stoneMidMat = MakeLitMat("StoneMid", IsoPalette.StoneMid, 0.20f, 0.0f, ProceduralTextures.GetStoneFloorTexture());
            _fragileMat = MakeLitMat("FragileStone", Color.white, 0.18f, 0.0f, ProceduralTextures.GetFragileStoneTexture());

            _mossBoulderMat = MakeLitMat("MossBoulder", IsoPalette.MossStone, 0.16f, 0.0f);
            _mossCapMat = MakeLitMat("MossCap", IsoPalette.MossGreen, 0.18f, 0.0f);

            _woodGreenMat = MakeLitMat("WoodCrateGreen", Color.white, 0.24f, 0.06f, ProceduralTextures.GetWoodSideTexture(SwitchColor.Green));
            _woodRedMat = MakeLitMat("WoodCrateRed", Color.white, 0.26f, 0.08f, ProceduralTextures.GetWoodSideTexture(SwitchColor.Red));
            _woodBlueMat = MakeLitMat("WoodCrateBlue", Color.white, 0.26f, 0.08f, ProceduralTextures.GetWoodSideTexture(SwitchColor.Blue));

            _robotBodyMat = MakeLitMat("RobotBody", IsoPalette.RobotPrimary, 0.56f, 0.22f);
            _robotSecMat = MakeLitMat("RobotSecondary", IsoPalette.RobotSecondary, 0.45f, 0.30f);
            _robotVisorMat = MakeLitMat("RobotVisor", IsoPalette.RobotVisor, 0.85f, 0.15f);
            _robotGlowMat = MakeEmissiveMat("RobotGlow", IsoPalette.RobotGlow, 2.2f);

            _gateSteelMat = MakeLitMat("GateSteel", IsoPalette.GateSteel, 0.48f, 0.55f);
            _gateFrameMat = MakeLitMat("GateFrame", IsoPalette.GateFrame, 0.35f, 0.45f);
            _portalStoneMat = MakeLitMat("PortalStone", IsoPalette.PortalStone, 0.28f, 0.12f);
            _portalGoldMat = MakeLitMat("PortalGold", IsoPalette.BrassGold, 0.65f, 0.65f);

            _cloudMat = MakeLitMat("CloudSoft", IsoPalette.CloudLight, 0.06f, 0.0f);
            _cloudMat.EnableKeyword("_EMISSION");
            _cloudMat.SetColor("_EmissionColor", IsoPalette.CloudLight * 0.22f);

            _selectTileMat = new Material(_urpUnlit);
            Color sel = IsoPalette.TileSelectGlow * 1.45f;
            sel.a = 0.85f;
            if (_selectTileMat.HasProperty("_BaseColor")) _selectTileMat.SetColor("_BaseColor", sel);
            if (_selectTileMat.HasProperty("_Color")) _selectTileMat.SetColor("_Color", sel);
        }

        private Material MakeLitMat(string name, Color color, float smoothness, float metallic, Texture2D tex = null)
        {
            var m = new Material(_urpLit) { name = name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (tex != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            return m;
        }

        private Material MakeEmissiveMat(string name, Color color, float intensity)
        {
            var m = MakeLitMat(name, color, 0.4f, 0.0f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * intensity);
            return m;
        }

        private void BuildWorldRoots()
        {
            // Remove Edit-Mode preview world cleanly before spawning the live interactive level
            var existingPreview = GameObject.Find("IsoBotWorld");
            if (existingPreview != null) Destroy(existingPreview);

            _worldRoot = new GameObject("IsoBotWorld").transform;
            _levelRoot = new GameObject("LevelIsland").transform;
            _levelRoot.SetParent(_worldRoot, false);
            _cloudsRoot = new GameObject("SkyClouds").transform;
            _cloudsRoot.SetParent(_worldRoot, false);
        }

        private void BuildPooledVfx()
        {
            var fxMat = new Material(Shader.Find("Sprites/Default"));
            fxMat.mainTexture = ProceduralTextures.GetSoftGlowTexture();

            _stepPuffFx = CreatePooledBurst("VfxStepPuff", fxMat, 0.35f, 0.9f, 0.14f, IsoPalette.StoneLight, IsoPalette.CloudLight);
            _switchBurstFx = CreatePooledBurst("VfxSwitchBurst", fxMat, 0.55f, 2.2f, 0.18f, IsoPalette.CircuitActive, IsoPalette.BrassGold);
            _confettiFx = CreatePooledBurst("VfxWinConfetti", fxMat, 1.15f, 3.8f, 0.22f, IsoPalette.CircuitActive, IsoPalette.RobotPrimary, true);
        }

        private ParticleSystem CreatePooledBurst(string name, Material mat, float life, float speed, float size, Color cA, Color cB, bool gravity = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_worldRoot, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(cA, cB);
            main.gravityModifier = gravity ? 0.85f : 0.15f;
            main.maxParticles = 64;

            var em = ps.emission;
            em.enabled = false;

            var sh = ps.shape;
            sh.shapeType = gravity ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
            sh.angle = 32f;
            sh.radius = 0.22f;
            if (gravity) go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
            return ps;
        }

        private void EmitBurst(ParticleSystem ps, Vector3 pos, int count, Color? overrideColor = null)
        {
            if (ps == null) return;
            ps.transform.position = pos;
            if (overrideColor.HasValue)
            {
                var m = ps.main;
                m.startColor = new ParticleSystem.MinMaxGradient(overrideColor.Value, Color.white);
            }
            ps.Emit(count);
        }

        private void SpawnDecorativeClouds()
        {
            // Framed in the 4 open pastel sky corners (never colliding with top HUD or bottom banner!)
            var cloudSpecs = new (Vector3 pos, Vector3 scale, int variant, float phase)[]
            {
                (new Vector3(-5.0f,  0.6f,  4.8f), new Vector3(1.10f, 0.78f, 0.95f), 0, 0.2f), // Upper-left cloud
                (new Vector3(-6.1f, -0.5f,  1.6f), new Vector3(1.12f, 0.78f, 0.95f), 1, 1.4f), // Mid-left cloud
                (new Vector3( 5.8f,  0.6f,  4.4f), new Vector3(1.25f, 0.86f, 1.00f), 2, 2.3f), // Top-right cloud
                (new Vector3( 5.3f, -1.6f, -4.4f), new Vector3(2.35f, 1.45f, 1.95f), 3, 3.1f), // Lower-right foreground cloud cluster
                (new Vector3(-4.8f, -2.0f, -3.0f), new Vector3(1.25f, 0.85f, 1.05f), 0, 4.4f), // Soft lower-left cloud
            };

            for (int i = 0; i < cloudSpecs.Length; i++)
            {
                var spec = cloudSpecs[i];
                var go = new GameObject("Cloud_" + i);
                go.transform.SetParent(_cloudsRoot, false);
                go.transform.localScale = spec.scale;
                go.transform.rotation = Quaternion.Euler(0f, 45f + i * 25f, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.GetFacetedCloudMesh(spec.variant);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _cloudMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                var drift = go.AddComponent<CloudDrift>();
                drift.SetAnchor(spec.pos, spec.phase);
            }
        }

        // ==================== LEVEL LOADING ====================

        public void StartGameFromTitle()
        {
            SynthAudioManager.Instance?.PlayUiClick();
            EnterState(GameState.Playing);
        }

        public void SelectAndPlayLevel(int levelIndex)
        {
            SynthAudioManager.Instance?.PlayUiClick();
            int clamped = Mathf.Clamp(levelIndex, 0, _levels.Count - 1);
            if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);
            _transitionCoroutine = StartCoroutine(TransitionAndLoadLevel(clamped, GameState.Playing));
        }

        public void RestartCurrentLevel()
        {
            SynthAudioManager.Instance?.PlayUiClick();
            if (_transitionCoroutine != null) { StopCoroutine(_transitionCoroutine); _transitionCoroutine = null; }
            hud?.ClearFadeInstant();
            Time.timeScale = 1f;
            LoadLevelInternal(CurrentLevelIndex, false);
            EnterState(GameState.Playing, true);
        }

        public void NextLevel()
        {
            SynthAudioManager.Instance?.PlayUiClick();
            if (CurrentLevelIndex + 1 < _levels.Count)
            {
                if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);
                _transitionCoroutine = StartCoroutine(TransitionAndLoadLevel(CurrentLevelIndex + 1, GameState.Playing));
            }
            else
            {
                EnterState(GameState.Victory);
            }
        }

        public void ReturnToTitle()
        {
            SynthAudioManager.Instance?.PlayUiClick();
            Time.timeScale = 1f;
            if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);
            _transitionCoroutine = StartCoroutine(TransitionAndLoadLevel(0, GameState.Title));
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                SynthAudioManager.Instance?.PlayUiClick();
                EnterState(GameState.Paused);
            }
            else if (CurrentState == GameState.Paused)
            {
                SynthAudioManager.Instance?.PlayUiClick();
                EnterState(GameState.Playing);
            }
        }

        private IEnumerator TransitionAndLoadLevel(int index, GameState targetState)
        {
            if (hud != null) yield return hud.FadeToBlack(0.16f);
            Time.timeScale = 1f;
            LoadLevelInternal(index, false);
            EnterState(targetState, true);
            if (hud != null) yield return hud.FadeFromBlack(0.20f);
            _transitionCoroutine = null;
        }

        private void EnterState(GameState state, bool instant = false)
        {
            CurrentState = state;
            bool paused = state == GameState.Paused;
            Time.timeScale = paused ? 0f : 1f;

            SynthAudioManager.Instance?.SetPausedDuck(paused);
            cameraRig?.SetTitleMode(state == GameState.Title);
            hud?.OnGameStateChanged(state, _currentLevel, MovesUsed, MoveLimit, CalculateStars(MovesUsed), CanUndo);
        }

        private void LoadLevelInternal(int levelIndex, bool keepAudio)
        {
            if (_moveCoroutine != null) { StopCoroutine(_moveCoroutine); _moveCoroutine = null; }
            _isAnimating = false;
            _bufferedDir = null;
            CurrentLevelIndex = levelIndex;
            _currentLevel = _levels[levelIndex];
            MovesUsed = 0;
            IsPortalUnlocked = false;

            _tiles.Clear();
            _walls.Clear();
            _fragiles.Clear();
            _brokenFragiles.Clear();
            _targets.Clear();
            _crates.Clear();
            _gates.Clear();
            _gateLookup.Clear();
            _circuits.Clear();
            _undoStack.Clear();

            for (int i = _levelRoot.childCount - 1; i >= 0; i--)
                Destroy(_levelRoot.GetChild(i).gameObject);

            foreach (var w in _currentLevel.walls) _walls.Add(w);
            foreach (var f in _currentLevel.fragileTiles) _fragiles.Add(f);
            foreach (var t in _currentLevel.targets) _targets[t.pos] = t;

            int W = _currentLevel.width;
            int H = _currentLevel.height;

            // 1. Build stone island floor tiles + mossy wall boulders + target pressure plates
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    var pos = new Vector2Int(x, y);
                    TileKind kind = _walls.Contains(pos) ? TileKind.Wall :
                                    (_fragiles.Contains(pos) ? TileKind.Fragile : TileKind.Floor);

                    var tileGo = new GameObject($"Tile_{x}_{y}");
                    tileGo.transform.SetParent(_levelRoot, false);
                    tileGo.transform.position = GridHelper.GridToWorld(pos, W, H, 0f);

                    var tv = tileGo.AddComponent<TileVisual>();
                    bool alt = ((x + y) & 1) == 0;
                    tv.BuildFloor(pos, kind, alt ? _stoneLightMat : _stoneMidMat, _fragileMat);

                    if (_targets.TryGetValue(pos, out var tDef))
                        tv.AttachTargetPlate(tDef.color, _urpLit, _portalShader);

                    if (kind == TileKind.Wall)
                        SpawnMossyBoulderCluster(tileGo.transform, x * 17 + y * 31);

                    _tiles[pos] = tv;
                }
            }

            // 2. Glowing circuit floor traces (using HDR emissive URP Lit shader!)
            for (int i = 0; i < _currentLevel.circuits.Count; i++)
            {
                var cGo = new GameObject("Circuit_" + i);
                cGo.transform.SetParent(_levelRoot, false);
                var cv = cGo.AddComponent<CircuitLineVisual>();
                cv.Build(_currentLevel.circuits[i], W, H, _urpLit);
                _circuits.Add(cv);
            }

            // 3. Sliding metal edge barriers (Gates)
            for (int i = 0; i < _currentLevel.gates.Count; i++)
            {
                var gDef = _currentLevel.gates[i];
                var gGo = new GameObject("Gate_" + i);
                gGo.transform.SetParent(_levelRoot, false);
                var gv = gGo.AddComponent<GateVisual>();
                gv.Build(gDef, W, H, _gateSteelMat, _gateFrameMat, _urpLit);
                _gates.Add(gv);
                _gateLookup[GridHelper.EdgeKey(gDef.tileA, gDef.tileB)] = gv;
            }

            // 4. Exit Portal Archway
            var portalGo = new GameObject("ExitPortal");
            portalGo.transform.SetParent(_levelRoot, false);
            _portal = portalGo.AddComponent<PortalVisual>();
            _portal.Build(GridHelper.GridToWorld(_currentLevel.portalPos, W, H), _portalStoneMat, _portalGoldMat, _urpLit, _portalShader);

            // 5. Pushable Directional Crates
            for (int i = 0; i < _currentLevel.crates.Count; i++)
            {
                var cDef = _currentLevel.crates[i];
                var cGo = new GameObject($"Crate_{i}_{cDef.color}_{cDef.rule}");
                cGo.transform.SetParent(_levelRoot, false);
                var cv = cGo.AddComponent<CrateVisual>();
                Material sideMat = cDef.color == SwitchColor.Red ? _woodRedMat :
                                   (cDef.color == SwitchColor.Blue ? _woodBlueMat : _woodGreenMat);
                cv.Build(cDef.rule, cDef.color, sideMat, _urpLit);
                cv.GridPos = cDef.startPos;
                cv.SetInstantPos(GridHelper.GridToWorld(cDef.startPos, W, H));
                _crates.Add(cv);
            }

            // 6. Player Robot + Glowing Floor Tile Selection Frame
            _playerPos = _currentLevel.playerStart;
            _playerFacing = _currentLevel.startFacing;

            var botGo = new GameObject("PlayerRobot");
            botGo.transform.SetParent(_levelRoot, false);
            _robot = botGo.AddComponent<RobotVisual>();
            _robot.Build(_robotBodyMat, _robotSecMat, _robotVisorMat, _robotGlowMat);
            _robot.SetInstantPose(GridHelper.GridToWorld(_playerPos, W, H), _playerFacing);

            _playerSelectTile = BuildTileOutline("PlayerTileGlow", IsoPalette.TileSelectGlow * 1.45f, 0.45f, 0.045f);
            _playerSelectTile.position = GridHelper.GridToWorld(_playerPos, W, H, GridHelper.TileTopY + 0.016f);

            _hoverTileGlow = BuildTileOutline("HoverTileGlow", IsoPalette.BrassGold * 1.6f, 0.46f, 0.055f);
            _hoverTileGlow.gameObject.SetActive(false);

            // 7. Frame isometric camera cleanly for this island size & attach player follow!
            if (cameraRig != null)
            {
                cameraRig.SetFollowTarget(_robot.transform);
                cameraRig.ConfigureForGrid(W, H, false);
            }

            // 8. Evaluate initial switch / gate / portal state
            RefreshSwitchesAndGates(true);
            hud?.RefreshHud(_currentLevel, MovesUsed, MoveLimit, CanUndo);
        }

        private void SpawnMossyBoulderCluster(Transform tileParent, int seed)
        {
            var root = new GameObject("MossyStoneBlock").transform;
            root.SetParent(tileParent, false);
            root.localPosition = new Vector3(0f, GridHelper.TileTopY, 0f);

            var rng = new System.Random(seed + 1337);

            // Subtle organic moss cushion hugging the rock base (more natural than a wide flat block!)
            var mossBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mossBase.name = "MossBase";
            Destroy(mossBase.GetComponent<Collider>());
            mossBase.transform.SetParent(root, false);
            mossBase.transform.localPosition = new Vector3(0f, 0.035f, 0f);
            mossBase.transform.localScale = new Vector3(0.84f, 0.07f, 0.84f);
            mossBase.GetComponent<MeshRenderer>().sharedMaterial = _mossCapMat;

            // 4 chunky beveled stacked stone bricks with organic height variation (matches the mossy stone walls in pic!)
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
                stone.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.GetBoulderBlockMesh();
                stone.AddComponent<MeshRenderer>().sharedMaterial = _mossBoulderMat;

                // Small moss tuft cap on top of 2 bricks for vibrant organic charm
                if ((i + seed) % 2 == 0)
                {
                    var tuft = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tuft.name = "MossTuft_" + i;
                    Destroy(tuft.GetComponent<Collider>());
                    tuft.transform.SetParent(stone.transform, false);
                    tuft.transform.localPosition = new Vector3(0.03f, 0.21f, -0.02f);
                    tuft.transform.localScale = new Vector3(0.32f, 0.06f, 0.28f);
                    tuft.GetComponent<MeshRenderer>().sharedMaterial = _mossCapMat;
                }
            }

            // Crown capstone block sitting centered on top
            var crown = new GameObject("CrownRock");
            crown.transform.SetParent(root, false);
            crown.transform.localPosition = new Vector3(0f, 0.60f, 0f);
            crown.transform.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 20.0 - 10.0), 0f);
            crown.transform.localScale = new Vector3(1.18f, 0.68f, 1.18f);
            crown.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.GetBoulderBlockMesh();
            crown.AddComponent<MeshRenderer>().sharedMaterial = _mossBoulderMat;
        }

        private Transform BuildTileOutline(string name, Color hdrColor, float halfExtent, float width)
        {
            var root = new GameObject(name).transform;
            root.SetParent(_levelRoot, false);

            var lr = root.gameObject.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = 4;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.alignment = LineAlignment.TransformZ;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            var mat = new Material(_urpUnlit);
            hdrColor.a = 0.90f;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", hdrColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", hdrColor);
            lr.sharedMaterial = mat;
            root.rotation = Quaternion.Euler(90f, 0f, 0f);

            lr.SetPosition(0, new Vector3(-halfExtent, -halfExtent, 0f));
            lr.SetPosition(1, new Vector3( halfExtent, -halfExtent, 0f));
            lr.SetPosition(2, new Vector3( halfExtent,  halfExtent, 0f));
            lr.SetPosition(3, new Vector3(-halfExtent,  halfExtent, 0f));
            return root;
        }

        // ==================== INPUT & CORE SOKOBAN LOOP ====================

        private void Update()
        {
            HandleKeyboardInput();
            HandlePointerAndSwipeInput();

            if (!_isAnimating && _bufferedDir.HasValue && CurrentState == GameState.Playing)
            {
                var next = _bufferedDir.Value;
                _bufferedDir = null;
                TryMove(next);
            }
        }

        private void HandleKeyboardInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (CurrentState == GameState.Title)
            {
                if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                    StartGameFromTitle();
                return;
            }

            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (CurrentState == GameState.Playing || CurrentState == GameState.Paused)
                    TogglePause();
                return;
            }

            if (kb.rKey.wasPressedThisFrame && (CurrentState == GameState.Playing || CurrentState == GameState.OutOfMoves))
            {
                RestartCurrentLevel();
                return;
            }

            if (kb.zKey.wasPressedThisFrame && (CurrentState == GameState.Playing || CurrentState == GameState.OutOfMoves))
            {
                UndoLastMove();
                return;
            }

            if (CurrentState == GameState.LevelComplete && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
            {
                NextLevel();
                return;
            }

            if (CurrentState != GameState.Playing) return;

            // Camera-Relative WASD / Arrow mapping:
            // W / Up ALWAYS moves visually UP on screen, S / Down moves DOWN,
            // A / Left moves LEFT, D / Right moves RIGHT — even after rotating the camera!
            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) QueueScreenInput(Vector2.up);
            else if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) QueueScreenInput(Vector2.down);
            else if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) QueueScreenInput(Vector2.left);
            else if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) QueueScreenInput(Vector2.right);
        }

        public void QueueScreenInput(Vector2 screenDir)
        {
            if (CurrentState != GameState.Playing) return;
            GridDir gridDir = cameraRig != null ? cameraRig.ScreenInputToGridDir(screenDir) : GridDir.North;
            QueueOrMove(gridDir);
        }

        private void HandlePointerAndSwipeInput()
        {
            if (CurrentState != GameState.Playing)
            {
                if (_hoverTileGlow != null) _hoverTileGlow.gameObject.SetActive(false);
                return;
            }

            // Use Left Mouse Button OR primary Touch only (Right-Click drag is dedicated to Camera Orbit!)
            bool pressedThisFrame = false;
            bool releasedThisFrame = false;
            Vector2 pointerPos = Vector2.zero;
            bool hasPointer = false;

            var mouse = Mouse.current;
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                hasPointer = true;
                pointerPos = touch.primaryTouch.position.ReadValue();
                pressedThisFrame = touch.primaryTouch.press.wasPressedThisFrame;
                releasedThisFrame = touch.primaryTouch.press.wasReleasedThisFrame;
            }
            else if (mouse != null)
            {
                hasPointer = true;
                pointerPos = mouse.position.ReadValue();
                pressedThisFrame = mouse.leftButton.wasPressedThisFrame;
                releasedThisFrame = mouse.leftButton.wasReleasedThisFrame;
            }

            if (!hasPointer) return;

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            UpdateHoverTileHighlight(pointerPos, overUi);

            if (pressedThisFrame)
            {
                if (overUi) return;
                _pointerDown = true;
                _pointerStart = pointerPos;
            }
            else if (releasedThisFrame && _pointerDown)
            {
                _pointerDown = false;
                Vector2 delta = pointerPos - _pointerStart;

                if (delta.magnitude >= swipeThresholdPixels)
                {
                    QueueScreenInput(delta);
                }
                else if (Camera.main != null && !overUi)
                {
                    // Short click/tap on an adjacent tile -> step or push directly toward that tile!
                    Ray ray = Camera.main.ScreenPointToRay(pointerPos);
                    if (Physics.Raycast(ray, out RaycastHit hit, 100f))
                    {
                        var tv = hit.collider.GetComponentInParent<TileVisual>();
                        if (tv != null)
                        {
                            Vector2Int diff = tv.GridPos - _playerPos;
                            if (Mathf.Abs(diff.x) + Mathf.Abs(diff.y) == 1)
                            {
                                if (diff.x == 1) QueueOrMove(GridDir.East);
                                else if (diff.x == -1) QueueOrMove(GridDir.West);
                                else if (diff.y == 1) QueueOrMove(GridDir.North);
                                else if (diff.y == -1) QueueOrMove(GridDir.South);
                            }
                        }
                    }
                }
            }
        }

        private void UpdateHoverTileHighlight(Vector2 screenPos, bool overUi)
        {
            if (_hoverTileGlow == null || Camera.main == null || _currentLevel == null) return;
            if (overUi)
            {
                _hoverTileGlow.gameObject.SetActive(false);
                return;
            }

            Ray ray = Camera.main.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 100f))
            {
                var tv = hit.collider.GetComponentInParent<TileVisual>();
                if (tv != null)
                {
                    Vector2Int diff = tv.GridPos - _playerPos;
                    if (Mathf.Abs(diff.x) + Mathf.Abs(diff.y) == 1 && IsWalkableForEntity(tv.GridPos))
                    {
                        _hoverTileGlow.position = GridHelper.GridToWorld(tv.GridPos, _currentLevel.width, _currentLevel.height, GridHelper.TileTopY + 0.022f);
                        _hoverTileGlow.gameObject.SetActive(true);
                        return;
                    }
                }
            }
            _hoverTileGlow.gameObject.SetActive(false);
        }

        /// <summary>
        /// Public entry point for moving the robot one step (also usable by Play Mode verification tests).
        /// </summary>
        public void QueueOrMove(GridDir dir)
        {
            if (CurrentState != GameState.Playing) return;
            if (_isAnimating)
            {
                _bufferedDir = dir;
                return;
            }
            TryMove(dir);
        }

        private void TryMove(GridDir dir)
        {
            if (_currentLevel == null || MovesUsed >= _currentLevel.moveLimit) return;

            Vector2Int delta = GridHelper.ToDelta(dir);
            Vector2Int nextPos = _playerPos + delta;

            if (!IsWalkableForEntity(nextPos) || IsEdgeBlocked(_playerPos, nextPos))
            {
                _moveCoroutine = StartCoroutine(BlockedBumpSequence(dir, null));
                return;
            }

            CrateVisual hitCrate = FindCrateAt(nextPos);
            if (hitCrate != null)
            {
                // Enforce directional arrow constraint!
                if (!GridHelper.AllowsPush(hitCrate.Rule, dir))
                {
                    _moveCoroutine = StartCoroutine(BlockedBumpSequence(dir, hitCrate));
                    return;
                }

                Vector2Int crateDest = nextPos + delta;
                if (!IsWalkableForEntity(crateDest)
                    || crateDest == _currentLevel.portalPos
                    || FindCrateAt(crateDest) != null
                    || IsEdgeBlocked(nextPos, crateDest))
                {
                    _moveCoroutine = StartCoroutine(BlockedBumpSequence(dir, hitCrate));
                    return;
                }

                PushUndoSnapshot();
                _moveCoroutine = StartCoroutine(ExecuteMoveSequence(dir, nextPos, hitCrate, crateDest));
            }
            else
            {
                PushUndoSnapshot();
                _moveCoroutine = StartCoroutine(ExecuteMoveSequence(dir, nextPos, null, default));
            }
        }

        private IEnumerator BlockedBumpSequence(GridDir dir, CrateVisual rejectedCrate)
        {
            _isAnimating = true;
            _playerFacing = dir;
            SynthAudioManager.Instance?.PlayBump();
            cameraRig?.TriggerShake(0.055f, 0.14f);

            if (rejectedCrate != null)
                rejectedCrate.AnimateRejectShake(dir);

            yield return _robot.AnimateBlockedBump(
                GridHelper.GridToWorld(_playerPos, _currentLevel.width, _currentLevel.height),
                dir, bumpDuration);

            _isAnimating = false;
        }

        private IEnumerator ExecuteMoveSequence(GridDir dir, Vector2Int nextPos, CrateVisual pushedCrate, Vector2Int crateDest)
        {
            _isAnimating = true;
            int W = _currentLevel.width;
            int H = _currentLevel.height;

            Vector2Int prevPos = _playerPos;
            Vector3 fromWorld = GridHelper.GridToWorld(prevPos, W, H);
            Vector3 toWorld = GridHelper.GridToWorld(nextPos, W, H);

            _playerPos = nextPos;
            _playerFacing = dir;
            MovesUsed++;

            if (pushedCrate != null)
            {
                SynthAudioManager.Instance?.PlayPush();
                Vector3 crateFrom = GridHelper.GridToWorld(pushedCrate.GridPos, W, H);
                Vector3 crateTo = GridHelper.GridToWorld(crateDest, W, H);
                pushedCrate.GridPos = crateDest;
                pushedCrate.AnimatePush(crateFrom, crateTo, dir, moveDuration);
            }
            else
            {
                SynthAudioManager.Instance?.PlayStep();
            }

            EmitBurst(_stepPuffFx, fromWorld + Vector3.up * 0.06f, 5);
            yield return _robot.AnimateMove(fromWorld, toWorld, dir, pushedCrate != null, moveDuration);

            if (_playerSelectTile != null)
                _playerSelectTile.position = GridHelper.GridToWorld(_playerPos, W, H, GridHelper.TileTopY + 0.016f);

            // Handle fragile stone tile collapse when player steps OFF a fragile tile!
            if (_fragiles.Contains(prevPos) && !_brokenFragiles.Contains(prevPos))
            {
                _brokenFragiles.Add(prevPos);
                if (_tiles.TryGetValue(prevPos, out var prevTile))
                    prevTile.TriggerFragileCollapse();
                SynthAudioManager.Instance?.PlayFragileCrack();
                cameraRig?.TriggerShake(0.05f, 0.15f);
            }

            // Tremor warning when stepping ONTO an intact fragile tile
            if (_fragiles.Contains(_playerPos) && !_brokenFragiles.Contains(_playerPos))
            {
                if (_tiles.TryGetValue(_playerPos, out var curTile))
                    curTile.PlayFragileStepTremor();
            }

            // Refresh switches, circuit glow, gates & portal!
            RefreshSwitchesAndGates(false, pushedCrate);
            hud?.RefreshHud(_currentLevel, MovesUsed, MoveLimit, CanUndo);

            // Check Win Condition: player reached unlocked Exit Portal!
            if (_playerPos == _currentLevel.portalPos && IsPortalUnlocked)
            {
                SaveLevelStars(CurrentLevelIndex, CalculateStars(MovesUsed));
                SynthAudioManager.Instance?.PlayWinFanfare();
                EmitBurst(_confettiFx, GridHelper.GridToWorld(_currentLevel.portalPos, W, H, 0.8f), 42);
                yield return _robot.AnimateVictoryJump();
                _isAnimating = false;
                EnterState(GameState.LevelComplete);
                yield break;
            }

            // Check Out Of Moves condition
            if (MovesUsed >= _currentLevel.moveLimit)
            {
                SynthAudioManager.Instance?.PlayOutOfMoves();
                _isAnimating = false;
                EnterState(GameState.OutOfMoves);
                yield break;
            }

            _isAnimating = false;
        }

        private void RefreshSwitchesAndGates(bool instant, CrateVisual justMovedCrate = null)
        {
            var activeTargets = new HashSet<Vector2Int>();

            foreach (var crate in _crates)
            {
                bool matched = _targets.TryGetValue(crate.GridPos, out var tDef) && tDef.color == crate.SwitchColor;
                crate.SetOnMatchingTarget(matched);
                if (matched) activeTargets.Add(crate.GridPos);
            }

            foreach (var kv in _targets)
            {
                bool wasActive = false;
                if (_tiles.TryGetValue(kv.Key, out var tv))
                {
                    bool nowActive = activeTargets.Contains(kv.Key);
                    tv.SetTargetActive(nowActive);
                    if (!instant && nowActive && justMovedCrate != null && justMovedCrate.GridPos == kv.Key)
                    {
                        justMovedCrate.PlaySnapPop();
                        SynthAudioManager.Instance?.PlaySwitchOn();
                        EmitBurst(_switchBurstFx,
                            GridHelper.GridToWorld(kv.Key, _currentLevel.width, _currentLevel.height, 0.5f),
                            16, IsoPalette.GetSwitchGlowColor(kv.Value.color));
                    }
                    _ = wasActive;
                }
            }

            // Update glowing circuit floor paths
            foreach (var circuit in _circuits)
                circuit.SetPowered(activeTargets.Contains(circuit.SourceTarget));

            // Update sliding metal gates
            bool anyGateOpenedNow = false;
            foreach (var gate in _gates)
            {
                bool shouldOpen = true;
                foreach (var req in gate.Definition.requiredTargets)
                {
                    if (!activeTargets.Contains(req))
                    {
                        shouldOpen = false;
                        break;
                    }
                }
                if (!instant && shouldOpen && !gate.IsOpen) anyGateOpenedNow = true;
                gate.SetOpen(shouldOpen, instant);
            }
            if (anyGateOpenedNow)
                SynthAudioManager.Instance?.PlayGateOpen();

            // Update Exit Portal unlock state
            bool allActive = _targets.Count > 0 && activeTargets.Count == _targets.Count;
            bool justUnlockedPortal = !instant && allActive && !IsPortalUnlocked;
            IsPortalUnlocked = allActive;
            _portal?.SetUnlocked(allActive);

            if (justUnlockedPortal)
            {
                SynthAudioManager.Instance?.PlayPortalUnlock();
                cameraRig?.TriggerShake(0.06f, 0.22f);
                EmitBurst(_switchBurstFx,
                    GridHelper.GridToWorld(_currentLevel.portalPos, _currentLevel.width, _currentLevel.height, 0.9f),
                    24, IsoPalette.CircuitActive);
            }
        }

        // ==================== UNDO MECHANIC ====================

        private void PushUndoSnapshot()
        {
            var cratePos = new Vector2Int[_crates.Count];
            for (int i = 0; i < _crates.Count; i++) cratePos[i] = _crates[i].GridPos;

            _undoStack.Push(new MoveSnapshot
            {
                playerPos = _playerPos,
                playerFacing = _playerFacing,
                cratePositions = cratePos,
                brokenFragiles = new List<Vector2Int>(_brokenFragiles),
                movesUsed = MovesUsed
            });
        }

        public void UndoLastMove()
        {
            if (_undoStack.Count == 0 || _isAnimating) return;
            if (CurrentState == GameState.OutOfMoves) EnterState(GameState.Playing, true);
            if (CurrentState != GameState.Playing) return;

            var snap = _undoStack.Pop();
            int W = _currentLevel.width;
            int H = _currentLevel.height;

            _playerPos = snap.playerPos;
            _playerFacing = snap.playerFacing;
            MovesUsed = snap.movesUsed;

            _robot.SetInstantPose(GridHelper.GridToWorld(_playerPos, W, H), _playerFacing);
            if (_playerSelectTile != null)
                _playerSelectTile.position = GridHelper.GridToWorld(_playerPos, W, H, GridHelper.TileTopY + 0.016f);

            for (int i = 0; i < _crates.Count && i < snap.cratePositions.Length; i++)
            {
                _crates[i].GridPos = snap.cratePositions[i];
                _crates[i].SetInstantPos(GridHelper.GridToWorld(snap.cratePositions[i], W, H));
            }

            // Restore any fragile tiles broken after that snapshot
            var restoredSet = new HashSet<Vector2Int>(snap.brokenFragiles);
            foreach (var f in _fragiles)
            {
                if (!restoredSet.Contains(f) && _brokenFragiles.Contains(f))
                {
                    if (_tiles.TryGetValue(f, out var tv))
                        tv.RestoreFragileInstant();
                }
            }
            _brokenFragiles.Clear();
            foreach (var b in snap.brokenFragiles) _brokenFragiles.Add(b);

            SynthAudioManager.Instance?.PlayUndo();
            RefreshSwitchesAndGates(true);
            hud?.RefreshHud(_currentLevel, MovesUsed, MoveLimit, CanUndo);
        }

        // ==================== HELPERS & SAVE PROGRESS ====================

        private bool IsWalkableForEntity(Vector2Int pos)
        {
            if (pos.x < 0 || pos.x >= _currentLevel.width || pos.y < 0 || pos.y >= _currentLevel.height)
                return false;
            if (_walls.Contains(pos)) return false;
            if (_brokenFragiles.Contains(pos)) return false;
            return true;
        }

        private bool IsEdgeBlocked(Vector2Int a, Vector2Int b)
        {
            if (_gateLookup.TryGetValue(GridHelper.EdgeKey(a, b), out var gate))
                return !gate.IsOpen;
            return false;
        }

        private CrateVisual FindCrateAt(Vector2Int pos)
        {
            for (int i = 0; i < _crates.Count; i++)
                if (_crates[i].GridPos == pos) return _crates[i];
            return null;
        }

        public int CalculateStars(int movesUsed)
        {
            if (_currentLevel == null) return 1;
            if (movesUsed <= _currentLevel.parMoves + 1) return 3;
            if (movesUsed <= Mathf.RoundToInt((_currentLevel.parMoves + _currentLevel.moveLimit) * 0.5f)) return 2;
            return 1;
        }

        private static void SaveLevelStars(int levelIdx, int stars)
        {
            string key = PrefStarsPrefix + levelIdx;
            int prev = PlayerPrefs.GetInt(key, 0);
            if (stars > prev)
            {
                PlayerPrefs.SetInt(key, stars);
                PlayerPrefs.Save();
            }
        }

        public int GetSavedStars(int levelIdx) => PlayerPrefs.GetInt(PrefStarsPrefix + levelIdx, 0);

        public int GetTotalEarnedStars()
        {
            int sum = 0;
            for (int i = 0; i < _levels.Count; i++) sum += GetSavedStars(i);
            return sum;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
