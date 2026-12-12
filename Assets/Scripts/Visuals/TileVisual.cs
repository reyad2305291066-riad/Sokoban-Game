using System.Collections;
using UnityEngine;

namespace IsoBotSokoban
{
    /// <summary>
    /// Controls an individual floating-island floor tile, including:
    /// - Beveled carved stone block
    /// - Fragile (bhanga) tile tremor & collapsing crumble animation (restorable on Undo!)
    /// - Glowing Target Pressure Plate with pulsing hologram energy column when active!
    /// </summary>
    public class TileVisual : MonoBehaviour
    {
        public Vector2Int GridPos { get; private set; }
        public TileKind Kind { get; private set; }
        public bool IsBroken { get; private set; }
        public bool HasTarget { get; private set; }
        public SwitchColor TargetColor { get; private set; }

        private Transform _stoneRoot;
        private MeshRenderer _stoneRenderer;
        private Transform _plateQuad;
        private MeshRenderer _plateRenderer;
        private Material _plateMat;
        private Transform _beamRoot;
        private Material _beamMat;
        private bool _targetActive;
        private float _pulsePhase;
        private Coroutine _collapseRoutine;

        public void BuildFloor(Vector2Int pos, TileKind kind, Material stoneMat, Material fragileMat)
        {
            GridPos = pos;
            Kind = kind;
            IsBroken = false;
            _pulsePhase = (pos.x * 0.41f + pos.y * 0.73f);

            _stoneRoot = new GameObject("StoneSlab").transform;
            _stoneRoot.SetParent(transform, false);
            _stoneRoot.localPosition = Vector3.zero;

            var block = new GameObject("BlockMesh");
            block.transform.SetParent(_stoneRoot, false);
            block.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.GetStoneTileMesh();
            _stoneRenderer = block.AddComponent<MeshRenderer>();
            _stoneRenderer.sharedMaterial = kind == TileKind.Fragile ? fragileMat : stoneMat;

            // Add BoxCollider on floor tiles so player can also click/tap adjacent tiles to move!
            var col = block.AddComponent<BoxCollider>();
            col.size = new Vector3(0.98f, 0.60f, 0.98f);
        }

        public void AttachTargetPlate(SwitchColor color, Shader urpLitShader, Shader unlitGlowShader)
        {
            HasTarget = true;
            TargetColor = color;

            // Recessed glowing plate sitting flush on tile top (+0.305)
            var plate = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plate.name = "TargetPressurePlate";
            DestroyCollider(plate);
            plate.transform.SetParent(_stoneRoot, false);
            plate.transform.localPosition = new Vector3(0f, 0.308f, 0f);
            plate.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            plate.transform.localScale = new Vector3(0.84f, 0.84f, 1f);

            _plateMat = new Material(urpLitShader);
            _plateMat.SetTexture("_BaseMap", ProceduralTextures.GetTargetPlateTexture(color));
            _plateMat.SetColor("_BaseColor", Color.white);
            _plateMat.SetFloat("_Smoothness", 0.55f);
            _plateMat.EnableKeyword("_EMISSION");
            Color idleGlow = IsoPalette.GetSwitchGlowColor(color);
            _plateMat.SetColor("_EmissionColor", idleGlow * 1.15f);

            _plateRenderer = plate.GetComponent<MeshRenderer>();
            _plateRenderer.sharedMaterial = _plateMat;
            _plateRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _plateQuad = plate.transform;

            // Subtle translucent vertical glow prism rising slightly off the pressure plate (just like the pic!)
            _beamRoot = new GameObject("TargetHologram").transform;
            _beamRoot.SetParent(_stoneRoot, false);
            _beamRoot.localPosition = new Vector3(0f, 0.52f, 0f);

            _beamMat = new Material(unlitGlowShader);
            Color baseC = IsoPalette.GetSwitchBaseColor(color);
            Color glowC = IsoPalette.GetSwitchGlowColor(color);
            _beamMat.SetColor("_BaseColor", baseC);
            _beamMat.SetColor("_CoreColor", glowC);
            _beamMat.SetFloat("_Intensity", 1.35f);
            _beamMat.SetFloat("_Opacity", 0.28f);
            _beamMat.SetFloat("_Speed", 1.2f);

            for (int i = 0; i < 4; i++)
            {
                var wall = GameObject.CreatePrimitive(PrimitiveType.Quad);
                wall.name = "HoloSide_" + i;
                DestroyCollider(wall);
                wall.transform.SetParent(_beamRoot, false);
                float angle = i * 90f;
                Quaternion rot = Quaternion.Euler(0f, angle, 0f);
                wall.transform.localPosition = rot * new Vector3(0f, 0f, 0.40f);
                wall.transform.localRotation = rot;
                wall.transform.localScale = new Vector3(0.80f, 0.42f, 1f);
                var mr = wall.GetComponent<MeshRenderer>();
                mr.sharedMaterial = _beamMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        public void SetTargetActive(bool active)
        {
            _targetActive = active;
            if (_plateMat != null)
            {
                Color glow = IsoPalette.GetSwitchGlowColor(TargetColor);
                _plateMat.SetColor("_EmissionColor", glow * (active ? 2.4f : 1.15f));
            }
            if (_beamMat != null)
            {
                _beamMat.SetFloat("_Intensity", active ? 2.3f : 1.35f);
                _beamMat.SetFloat("_Opacity", active ? 0.52f : 0.28f);
            }
        }

        public void PlayFragileStepTremor()
        {
            if (Kind != TileKind.Fragile || IsBroken) return;
            if (_collapseRoutine != null) StopCoroutine(_collapseRoutine);
            _collapseRoutine = StartCoroutine(TremorRoutine());
        }

        public void TriggerFragileCollapse()
        {
            if (Kind != TileKind.Fragile || IsBroken) return;
            IsBroken = true;
            if (_collapseRoutine != null) StopCoroutine(_collapseRoutine);
            _collapseRoutine = StartCoroutine(CollapseRoutine());
        }

        public void RestoreFragileInstant()
        {
            if (Kind != TileKind.Fragile) return;
            if (_collapseRoutine != null) { StopCoroutine(_collapseRoutine); _collapseRoutine = null; }
            IsBroken = false;
            if (_stoneRoot != null)
            {
                _stoneRoot.gameObject.SetActive(true);
                _stoneRoot.localPosition = Vector3.zero;
                _stoneRoot.localRotation = Quaternion.identity;
                _stoneRoot.localScale = Vector3.one;
            }
        }

        private IEnumerator TremorRoutine()
        {
            float elapsed = 0f;
            while (elapsed < 0.24f && !IsBroken)
            {
                elapsed += Time.deltaTime;
                float s = Mathf.Sin(elapsed * 75f) * 0.025f;
                if (_stoneRoot != null)
                    _stoneRoot.localPosition = new Vector3(s, -0.025f, -s * 0.7f);
                yield return null;
            }
            if (_stoneRoot != null && !IsBroken)
                _stoneRoot.localPosition = new Vector3(0f, -0.02f, 0f);
        }

        private IEnumerator CollapseRoutine()
        {
            float duration = 0.52f;
            float elapsed = 0f;
            Vector3 rotAxis = new Vector3(Random.Range(-1f, 1f), 0.3f, Random.Range(-1f, 1f)).normalized;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float fall = u * u * 3.8f;
                if (_stoneRoot != null)
                {
                    _stoneRoot.localPosition = new Vector3(0f, -fall, 0f);
                    _stoneRoot.localRotation = Quaternion.AngleAxis(u * 68f, rotAxis);
                    float sc = Mathf.Lerp(1f, 0.35f, u);
                    _stoneRoot.localScale = Vector3.one * sc;
                }
                yield return null;
            }

            if (_stoneRoot != null)
                _stoneRoot.gameObject.SetActive(false);
            _collapseRoutine = null;
        }

        private void Update()
        {
            if (!HasTarget || _plateMat == null) return;
            float pulse = 0.88f + 0.18f * Mathf.Sin(Time.time * (_targetActive ? 5.2f : 2.6f) + _pulsePhase);
            Color glow = IsoPalette.GetSwitchGlowColor(TargetColor);
            _plateMat.SetColor("_EmissionColor", glow * (_targetActive ? 2.3f : 1.15f) * pulse);
        }

        private static void DestroyCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col == null) return;
            if (Application.isPlaying) Destroy(col);
            else DestroyImmediate(col);
        }

        private void OnDestroy()
        {
            if (_plateMat != null) Destroy(_plateMat);
            if (_beamMat != null) Destroy(_beamMat);
        }
    }
}
