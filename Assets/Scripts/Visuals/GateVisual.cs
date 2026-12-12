using System.Collections;
using UnityEngine;

namespace IsoBotSokoban
{
    /// <summary>
    /// Stylized metal sliding barrier gate sitting cleanly on the seam between two adjacent tiles.
    /// Slides smoothly down into the floor stone when all linked target switches activate.
    /// </summary>
    public class GateVisual : MonoBehaviour
    {
        public GateDef Definition { get; private set; }
        public bool IsOpen { get; private set; }

        private Transform _doorPanel;
        private MeshRenderer _indicatorRenderer;
        private Material _indicatorMat;
        private Coroutine _slideRoutine;

        private const float ClosedY = 0.36f;
        private const float OpenY = -0.34f;

        public void Build(GateDef def, int gridW, int gridH, Material steelMat, Material frameMat, Shader urpLitShader)
        {
            Definition = def;
            IsOpen = false;

            Vector3 posA = GridHelper.GridToWorld(def.tileA, gridW, gridH, GridHelper.TileTopY);
            Vector3 posB = GridHelper.GridToWorld(def.tileB, gridW, gridH, GridHelper.TileTopY);
            transform.position = (posA + posB) * 0.5f;

            // Orient gate perpendicular to the edge connecting tileA and tileB
            Vector3 edgeDir = (posB - posA).normalized;
            transform.rotation = Quaternion.LookRotation(edgeDir, Vector3.up);

            // Two sturdy iron side posts flush at the corners of the tile seam
            CreatePart("PostL", new Vector3(-0.46f, 0.38f, 0f), new Vector3(0.13f, 0.78f, 0.16f), frameMat, transform);
            CreatePart("PostR", new Vector3( 0.46f, 0.38f, 0f), new Vector3(0.13f, 0.78f, 0.16f), frameMat, transform);

            // Sliding steel barrier slab
            _doorPanel = new GameObject("DoorPanel").transform;
            _doorPanel.SetParent(transform, false);
            _doorPanel.localPosition = new Vector3(0f, ClosedY, 0f);

            CreatePart("SteelSlab", Vector3.zero, new Vector3(0.84f, 0.66f, 0.11f), steelMat, _doorPanel);
            CreatePart("TopRail", new Vector3(0f, 0.30f, 0f), new Vector3(0.86f, 0.08f, 0.15f), frameMat, _doorPanel);
            CreatePart("MidBar", new Vector3(0f, 0f, 0f), new Vector3(0.84f, 0.06f, 0.14f), frameMat, _doorPanel);
            CreatePart("BotRail", new Vector3(0f, -0.28f, 0f), new Vector3(0.86f, 0.08f, 0.15f), frameMat, _doorPanel);

            // Glowing status light strip on top of the gate
            _indicatorMat = new Material(urpLitShader);
            _indicatorMat.SetColor("_BaseColor", IsoPalette.UiWarnAmber);
            _indicatorMat.EnableKeyword("_EMISSION");
            _indicatorMat.SetColor("_EmissionColor", IsoPalette.UiWarnAmber * 1.2f);

            var ind = CreatePart("StatusStrip", new Vector3(0f, 0.35f, 0f), new Vector3(0.46f, 0.045f, 0.08f), _indicatorMat, _doorPanel);
            _indicatorRenderer = ind.GetComponent<MeshRenderer>();
        }

        public void SetOpen(bool open, bool instant = false)
        {
            if (IsOpen == open && !instant) return;
            IsOpen = open;

            if (_indicatorMat != null)
            {
                Color c = open ? IsoPalette.CircuitActive : IsoPalette.UiWarnAmber;
                _indicatorMat.SetColor("_BaseColor", c);
                _indicatorMat.SetColor("_EmissionColor", c * (open ? 2.1f : 1.1f));
            }

            if (_slideRoutine != null) StopCoroutine(_slideRoutine);
            if (instant)
            {
                if (_doorPanel != null)
                {
                    _doorPanel.localPosition = new Vector3(0f, open ? OpenY : ClosedY, 0f);
                    _doorPanel.gameObject.SetActive(!open);
                }
            }
            else
            {
                _slideRoutine = StartCoroutine(SlideRoutine(open));
            }
        }

        private IEnumerator SlideRoutine(bool opening)
        {
            if (_doorPanel == null) yield break;
            if (!opening) _doorPanel.gameObject.SetActive(true);

            float startY = _doorPanel.localPosition.y;
            float endY = opening ? OpenY : ClosedY;

            yield return Ease.Tween(0.32f, t =>
            {
                _doorPanel.localPosition = new Vector3(0f, Mathf.Lerp(startY, endY, t), 0f);
            }, Ease.OutCubic, false);

            if (opening) _doorPanel.gameObject.SetActive(false);
            _slideRoutine = null;
        }

        private static GameObject CreatePart(string name, Vector3 localPos, Vector3 scale, Material mat, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private void OnDestroy()
        {
            if (_indicatorMat != null) Destroy(_indicatorMat);
        }
    }
}
