using System.Collections;
using UnityEngine;

namespace IsoBotSokoban
{
    /// <summary>
    /// Stylized pushable wooden crate with crisp directional arrow top plate, brass/colored corner trim,
    /// smooth push slide/tilt animation, invalid-direction shake feedback, and energized target glow.
    /// </summary>
    public class CrateVisual : MonoBehaviour
    {
        public PushRule Rule { get; private set; }
        public SwitchColor SwitchColor { get; private set; }
        public Vector2Int GridPos { get; set; }

        private Transform _meshRoot;
        private MeshRenderer _bodyRenderer;
        private MeshRenderer _topPlateRenderer;
        private Material _topMatInstance;
        private Coroutine _animRoutine;
        private bool _onMatchingTarget;

        public void Build(PushRule rule, SwitchColor color, Material sideMat, Shader urpLitShader)
        {
            Rule = rule;
            SwitchColor = color;

            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);

            _meshRoot = new GameObject("CrateMesh").transform;
            _meshRoot.SetParent(transform, false);
            _meshRoot.localPosition = new Vector3(0f, 0.40f, 0f);

            // Main beveled wooden crate body
            var body = new GameObject("Body");
            body.transform.SetParent(_meshRoot, false);
            body.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.GetCrateBodyMesh();
            _bodyRenderer = body.AddComponent<MeshRenderer>();
            _bodyRenderer.sharedMaterial = sideMat;

            // Crisp top arrow plate inset slightly above the crate top face (+Y)
            // Quad faces -Z by default; rotating X=+90 aligns local +X -> world +X (East), local +Y -> world +Z (North)!
            var topQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            topQuad.name = "ArrowTopFace";
            DestroyCollider(topQuad);
            topQuad.transform.SetParent(_meshRoot, false);
            topQuad.transform.localPosition = new Vector3(0f, 0.404f, 0f);
            topQuad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            topQuad.transform.localScale = new Vector3(0.75f, 0.75f, 1f);

            _topMatInstance = new Material(urpLitShader);
            _topMatInstance.SetTexture("_BaseMap", ProceduralTextures.GetCrateTopTexture(rule, color));
            _topMatInstance.SetColor("_BaseColor", Color.white);
            _topMatInstance.SetFloat("_Smoothness", 0.25f);
            _topMatInstance.SetFloat("_Metallic", 0.08f);
            _topMatInstance.EnableKeyword("_EMISSION");
            _topMatInstance.SetColor("_EmissionColor", Color.black);

            _topPlateRenderer = topQuad.GetComponent<MeshRenderer>();
            _topPlateRenderer.sharedMaterial = _topMatInstance;
            _topPlateRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void DestroyCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col == null) return;
            if (Application.isPlaying) Destroy(col);
            else DestroyImmediate(col);
        }

        public void SetInstantPos(Vector3 worldPos)
        {
            if (_animRoutine != null) { StopCoroutine(_animRoutine); _animRoutine = null; }
            transform.position = worldPos;
            if (_meshRoot != null)
            {
                _meshRoot.localPosition = new Vector3(0f, 0.40f, 0f);
                _meshRoot.localRotation = Quaternion.identity;
                _meshRoot.localScale = Vector3.one;
            }
        }

        public void SetOnMatchingTarget(bool active)
        {
            _onMatchingTarget = active;
            if (_topMatInstance == null) return;

            if (active)
            {
                Color glow = IsoPalette.GetSwitchGlowColor(SwitchColor);
                _topMatInstance.SetColor("_EmissionColor", glow * 0.55f);
            }
            else
            {
                _topMatInstance.SetColor("_EmissionColor", Color.black);
            }
        }

        public Coroutine AnimatePush(Vector3 fromPos, Vector3 toPos, GridDir dir, float duration)
        {
            if (_animRoutine != null) StopCoroutine(_animRoutine);
            _animRoutine = StartCoroutine(PushRoutine(fromPos, toPos, dir, duration));
            return _animRoutine;
        }

        public Coroutine AnimateRejectShake(GridDir dir)
        {
            if (_animRoutine != null) StopCoroutine(_animRoutine);
            _animRoutine = StartCoroutine(RejectShakeRoutine(dir));
            return _animRoutine;
        }

        public void PlaySnapPop()
        {
            StartCoroutine(SnapPopRoutine());
        }

        private IEnumerator PushRoutine(Vector3 fromPos, Vector3 toPos, GridDir dir, float duration)
        {
            Vector3 axis = Vector3.Cross(Vector3.up, GridHelper.ToWorldDir(dir));
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float eased = Ease.OutCubic(u);
                transform.position = Vector3.Lerp(fromPos, toPos, eased);

                if (_meshRoot != null)
                {
                    float lift = Mathf.Sin(u * Mathf.PI) * 0.055f;
                    _meshRoot.localPosition = new Vector3(0f, 0.40f + lift, 0f);
                    float tilt = Mathf.Sin(u * Mathf.PI) * 6.5f;
                    _meshRoot.localRotation = Quaternion.AngleAxis(tilt, axis);
                }
                yield return null;
            }

            SetInstantPos(toPos);
            _animRoutine = null;
        }

        private IEnumerator RejectShakeRoutine(GridDir dir)
        {
            Vector3 dirVec = GridHelper.ToWorldDir(dir);
            if (_topMatInstance != null)
                _topMatInstance.SetColor("_EmissionColor", IsoPalette.UiDangerRed * 0.85f);

            float duration = 0.22f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float shake = Mathf.Sin(u * Mathf.PI * 5f) * (1f - u) * 0.065f;
                if (_meshRoot != null)
                    _meshRoot.localPosition = new Vector3(dirVec.x * shake, 0.40f, dirVec.z * shake);
                yield return null;
            }

            if (_meshRoot != null)
                _meshRoot.localPosition = new Vector3(0f, 0.40f, 0f);
            SetOnMatchingTarget(_onMatchingTarget);
            _animRoutine = null;
        }

        private IEnumerator SnapPopRoutine()
        {
            if (_meshRoot == null) yield break;
            yield return Ease.Tween(0.18f, t =>
            {
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.14f;
                _meshRoot.localScale = new Vector3(s, 1f - (s - 1f) * 0.4f, s);
            }, Ease.OutBack, false);
            _meshRoot.localScale = Vector3.one;
        }

        private void OnDestroy()
        {
            if (_topMatInstance != null)
                Destroy(_topMatInstance);
        }
    }
}
