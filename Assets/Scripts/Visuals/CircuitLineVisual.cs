using System.Collections.Generic;
using UnityEngine;

namespace IsoBotSokoban
{
    /// <summary>
    /// Luminous glowing floor circuit ribbons connecting each target switch to linked gates and the exit portal,
    /// complete with glowing corner junction nodes and a directional chevron arrow entering the portal.
    /// </summary>
    public class CircuitLineVisual : MonoBehaviour
    {
        public Vector2Int SourceTarget { get; private set; }
        public SwitchColor SwitchColor { get; private set; }

        private Material _mat;
        private readonly List<Transform> _segments = new List<Transform>();
        private bool _powered;

        public void Build(CircuitPathDef def, int gridW, int gridH, Shader urpLitShader)
        {
            SourceTarget = def.sourceTarget;
            SwitchColor = def.color;

            _mat = new Material(urpLitShader);
            Color baseC = IsoPalette.GetSwitchBaseColor(SwitchColor);
            _mat.SetColor("_BaseColor", baseC);
            _mat.SetFloat("_Smoothness", 0.2f);
            _mat.EnableKeyword("_EMISSION");

            float y = GridHelper.TileTopY + 0.018f;

            for (int i = 0; i < def.waypoints.Length - 1; i++)
            {
                Vector3 a = GridHelper.GridToWorld(def.waypoints[i], gridW, gridH, y);
                Vector3 b = GridHelper.GridToWorld(def.waypoints[i + 1], gridW, gridH, y);
                Vector3 mid = (a + b) * 0.5f;
                Vector3 diff = b - a;
                float len = diff.magnitude;
                if (len < 0.001f) continue;

                var seg = CreateRibbonQuad($"Seg_{i}", mid, Quaternion.LookRotation(diff.normalized, Vector3.up) * Quaternion.Euler(90f, 0f, 0f), new Vector3(0.078f, len + 0.06f, 1f));
                _segments.Add(seg);
            }

            // Glowing arrowhead chevron pointing into the final destination tile (matches reference portal arrow!)
            if (def.waypoints.Length >= 2)
            {
                Vector3 prev = GridHelper.GridToWorld(def.waypoints[def.waypoints.Length - 2], gridW, gridH, y);
                Vector3 last = GridHelper.GridToWorld(def.waypoints[def.waypoints.Length - 1], gridW, gridH, y);
                Vector3 dir = (last - prev).normalized;
                Vector3 tip = Vector3.Lerp(prev, last, 0.58f);

                Quaternion baseRot = Quaternion.LookRotation(dir, Vector3.up);
                Vector3 wingLPos = tip - dir * 0.10f - (baseRot * Vector3.right) * 0.09f;
                Vector3 wingRPos = tip - dir * 0.10f + (baseRot * Vector3.right) * 0.09f;

                CreateRibbonQuad("ArrowWingL", wingLPos, baseRot * Quaternion.Euler(90f, 0f, -42f), new Vector3(0.068f, 0.25f, 1f));
                CreateRibbonQuad("ArrowWingR", wingRPos, baseRot * Quaternion.Euler(90f, 0f,  42f), new Vector3(0.068f, 0.25f, 1f));
            }

            SetPowered(false);
        }

        private Transform CreateRibbonQuad(string name, Vector3 worldPos, Quaternion worldRot, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(transform, false);
            go.transform.position = worldPos;
            go.transform.rotation = worldRot;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        public void SetPowered(bool powered)
        {
            _powered = powered;
            UpdateVisual(1f);
        }

        private void Update()
        {
            if (_mat == null) return;
            float pulse = _powered
                ? 1.0f + 0.22f * Mathf.Sin(Time.time * 5.4f)
                : 0.85f + 0.15f * Mathf.Sin(Time.time * 2.1f);
            UpdateVisual(pulse);
        }

        private void UpdateVisual(float pulse)
        {
            if (_mat == null) return;
            Color c = _powered ? IsoPalette.GetSwitchGlowColor(SwitchColor) : IsoPalette.GetSwitchBaseColor(SwitchColor);
            _mat.SetColor("_BaseColor", c);
            // High HDR emission triggers warm URP Bloom softly!
            float em = _powered ? 2.55f * pulse : 1.15f * pulse;
            _mat.SetColor("_EmissionColor", c * em);

            float width = _powered ? 0.096f : 0.064f;
            for (int i = 0; i < _segments.Count; i++)
            {
                if (_segments[i] == null) continue;
                var s = _segments[i].localScale;
                s.x = width;
                _segments[i].localScale = s;
            }
        }

        private void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
        }
    }
}
