using System.Collections;
using UnityEngine;

namespace IsoBotSokoban
{
    /// <summary>
    /// Builds and animates the cute stylized Blue Robot character matching the reference image:
    /// chamfered blue head-body, dark glossy visor, glowing eyes (with blink) & smile,
    /// twin glowing antennae, articulated pushing arms, stepping legs, and breathing/hop animations.
    /// </summary>
    public class RobotVisual : MonoBehaviour
    {
        private Transform _rigRoot;
        private Transform _bodyPivot;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _leftLeg;
        private Transform _rightLeg;
        private Transform _leftEye;
        private Transform _rightEye;
        private Transform _antennaL;
        private Transform _antennaR;

        private float _idleTime;
        private float _nextBlinkTime = 2.4f;
        private float _blinkTimer;
        private bool _isMoving;
        private Coroutine _animRoutine;

        public void Build(Material bodyMat, Material secondaryMat, Material visorMat, Material glowMat)
        {
            // Clean any previous children
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);

            _rigRoot = new GameObject("RigRoot").transform;
            _rigRoot.SetParent(transform, false);

            // Legs (chunky rounded feet beneath body)
            _leftLeg = CreatePart("LeftLeg", PrimitiveType.Capsule, _rigRoot, new Vector3(-0.14f, 0.14f, 0f), new Vector3(0.14f, 0.14f, 0.14f), secondaryMat);
            _rightLeg = CreatePart("RightLeg", PrimitiveType.Capsule, _rigRoot, new Vector3(0.14f, 0.14f, 0f), new Vector3(0.14f, 0.14f, 0.14f), secondaryMat);
            CreatePart("LeftBoot", PrimitiveType.Cube, _leftLeg, new Vector3(0f, -0.7f, 0.18f), new Vector3(1.1f, 0.45f, 1.35f), bodyMat);
            CreatePart("RightBoot", PrimitiveType.Cube, _rightLeg, new Vector3(0f, -0.7f, 0.18f), new Vector3(1.1f, 0.45f, 1.35f), bodyMat);

            // Body pivot for breathing, squash & lean
            _bodyPivot = new GameObject("BodyPivot").transform;
            _bodyPivot.SetParent(_rigRoot, false);
            _bodyPivot.localPosition = new Vector3(0f, 0.46f, 0f);

            // Main chamfered blue robot body/head
            var bodyGo = new GameObject("Chassis");
            bodyGo.transform.SetParent(_bodyPivot, false);
            bodyGo.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.GetRobotBodyMesh();
            var bodyMr = bodyGo.AddComponent<MeshRenderer>();
            bodyMr.sharedMaterial = bodyMat;

            // Bottom waist collar accent
            CreatePart("WaistTrim", PrimitiveType.Cube, _bodyPivot, new Vector3(0f, -0.25f, 0f), new Vector3(0.42f, 0.08f, 0.36f), secondaryMat);

            // Top blue crown cap
            CreatePart("TopCap", PrimitiveType.Cube, _bodyPivot, new Vector3(0f, 0.26f, 0f), new Vector3(0.32f, 0.05f, 0.28f), secondaryMat);

            // Dark recessed visor bezel & glossy screen on front (+Z)
            CreatePart("VisorBezel", PrimitiveType.Cube, _bodyPivot, new Vector3(0f, 0.01f, 0.232f), new Vector3(0.44f, 0.36f, 0.045f), secondaryMat);
            CreatePart("VisorScreen", PrimitiveType.Cube, _bodyPivot, new Vector3(0f, 0.01f, 0.248f), new Vector3(0.39f, 0.31f, 0.03f), visorMat);

            // Glowing cute rounded eyes
            _leftEye = CreatePart("EyeL", PrimitiveType.Capsule, _bodyPivot, new Vector3(-0.085f, 0.045f, 0.264f), new Vector3(0.055f, 0.052f, 0.02f), glowMat);
            _rightEye = CreatePart("EyeR", PrimitiveType.Capsule, _bodyPivot, new Vector3(0.085f, 0.045f, 0.264f), new Vector3(0.055f, 0.052f, 0.02f), glowMat);

            // Cute glowing smile composed of 3 tiny curved segments
            CreatePart("SmileCenter", PrimitiveType.Cube, _bodyPivot, new Vector3(0f, -0.068f, 0.264f), new Vector3(0.095f, 0.024f, 0.015f), glowMat);
            var smL = CreatePart("SmileL", PrimitiveType.Cube, _bodyPivot, new Vector3(-0.055f, -0.052f, 0.264f), new Vector3(0.042f, 0.022f, 0.015f), glowMat);
            smL.localRotation = Quaternion.Euler(0f, 0f, -32f);
            var smR = CreatePart("SmileR", PrimitiveType.Cube, _bodyPivot, new Vector3(0.055f, -0.052f, 0.264f), new Vector3(0.042f, 0.022f, 0.015f), glowMat);
            smR.localRotation = Quaternion.Euler(0f, 0f, 32f);

            // Twin antennae on top (exaggerated silhouette feature!)
            _antennaL = CreateAntenna("AntennaL", _bodyPivot, new Vector3(-0.13f, 0.27f, 0.02f), 11f, secondaryMat, glowMat);
            _antennaR = CreateAntenna("AntennaR", _bodyPivot, new Vector3(0.13f, 0.27f, 0.02f), -11f, secondaryMat, glowMat);

            // Articulated Arms on sides
            _leftArm = CreateArm("LeftArm", _bodyPivot, new Vector3(-0.31f, -0.02f, 0f), -1f, bodyMat, secondaryMat);
            _rightArm = CreateArm("RightArm", _bodyPivot, new Vector3(0.31f, -0.02f, 0f), 1f, bodyMat, secondaryMat);
        }

        private static Transform CreateAntenna(string name, Transform parent, Vector3 localPos, float rollDeg, Material stalkMat, Material tipMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = localPos;
            root.localRotation = Quaternion.Euler(0f, 0f, rollDeg);

            CreatePart("Stalk", PrimitiveType.Cylinder, root, new Vector3(0f, 0.085f, 0f), new Vector3(0.028f, 0.085f, 0.028f), stalkMat);
            CreatePart("Bulb", PrimitiveType.Sphere, root, new Vector3(0f, 0.185f, 0f), new Vector3(0.085f, 0.085f, 0.085f), tipMat);
            return root;
        }

        private static Transform CreateArm(string name, Transform parent, Vector3 localPos, float sideSign, Material bodyMat, Material secondaryMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = localPos;

            CreatePart("Shoulder", PrimitiveType.Sphere, root, Vector3.zero, new Vector3(0.11f, 0.11f, 0.11f), secondaryMat);
            var limb = CreatePart("UpperArm", PrimitiveType.Capsule, root, new Vector3(sideSign * 0.03f, -0.10f, 0.03f), new Vector3(0.075f, 0.10f, 0.075f), bodyMat);
            limb.localRotation = Quaternion.Euler(-16f, 0f, sideSign * 14f);
            CreatePart("Hand", PrimitiveType.Sphere, root, new Vector3(sideSign * 0.045f, -0.19f, 0.07f), new Vector3(0.088f, 0.088f, 0.088f), secondaryMat);
            return root;
        }

        private static Transform CreatePart(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            DestroyImmediateIfNeeded(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        private static void DestroyImmediateIfNeeded(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        public void SetInstantPose(Vector3 worldPos, GridDir facing)
        {
            if (_animRoutine != null) { StopCoroutine(_animRoutine); _animRoutine = null; }
            _isMoving = false;
            transform.position = worldPos;
            transform.rotation = Quaternion.Euler(0f, GridHelper.ToYawDegrees(facing), 0f);
            if (_rigRoot != null)
            {
                _rigRoot.localPosition = Vector3.zero;
                _rigRoot.localRotation = Quaternion.identity;
                _rigRoot.localScale = Vector3.one;
            }
        }

        public Coroutine AnimateMove(Vector3 fromPos, Vector3 toPos, GridDir dir, bool pushingCrate, float duration)
        {
            if (_animRoutine != null) StopCoroutine(_animRoutine);
            _animRoutine = StartCoroutine(MoveRoutine(fromPos, toPos, dir, pushingCrate, duration));
            return _animRoutine;
        }

        public Coroutine AnimateBlockedBump(Vector3 originPos, GridDir dir, float duration)
        {
            if (_animRoutine != null) StopCoroutine(_animRoutine);
            _animRoutine = StartCoroutine(BumpRoutine(originPos, dir, duration));
            return _animRoutine;
        }

        public Coroutine AnimateVictoryJump()
        {
            if (_animRoutine != null) StopCoroutine(_animRoutine);
            _animRoutine = StartCoroutine(VictoryRoutine());
            return _animRoutine;
        }

        private IEnumerator MoveRoutine(Vector3 fromPos, Vector3 toPos, GridDir dir, bool pushing, float duration)
        {
            _isMoving = true;
            Quaternion startRot = transform.rotation;
            Quaternion targetRot = Quaternion.Euler(0f, GridHelper.ToYawDegrees(dir), 0f);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float eased = Ease.OutCubic(u);

                transform.position = Vector3.Lerp(fromPos, toPos, eased);
                transform.rotation = Quaternion.Slerp(startRot, targetRot, Mathf.Clamp01(u * 3.5f));

                if (_rigRoot != null)
                {
                    float hopHeight = pushing ? 0.08f : 0.18f;
                    float arc = Mathf.Sin(u * Mathf.PI) * hopHeight;
                    _rigRoot.localPosition = new Vector3(0f, arc, 0f);

                    float lean = Mathf.Sin(u * Mathf.PI) * (pushing ? 18f : 9f);
                    _rigRoot.localRotation = Quaternion.Euler(lean, 0f, 0f);

                    // Subtle stretch on ascent, squash on landing
                    float squash = u > 0.78f
                        ? Mathf.Lerp(1f, 0.88f, Mathf.Sin((u - 0.78f) / 0.22f * Mathf.PI))
                        : 1f + Mathf.Sin(u * Mathf.PI) * 0.07f;
                    float invXZ = 1f / Mathf.Sqrt(squash);
                    _rigRoot.localScale = new Vector3(invXZ, squash, invXZ);
                }

                // Animate arms reaching forward when pushing, alternating legs when stepping
                if (_leftArm != null && _rightArm != null)
                {
                    float armPitch = pushing ? Mathf.Sin(u * Mathf.PI) * -68f : Mathf.Sin(u * Mathf.PI * 2f) * 24f;
                    _leftArm.localRotation = Quaternion.Euler(armPitch, 0f, 0f);
                    _rightArm.localRotation = Quaternion.Euler(pushing ? armPitch : -armPitch, 0f, 0f);
                }

                if (_leftLeg != null && _rightLeg != null)
                {
                    float step = Mathf.Sin(u * Mathf.PI * 2f) * 32f;
                    _leftLeg.localRotation = Quaternion.Euler(step, 0f, 0f);
                    _rightLeg.localRotation = Quaternion.Euler(-step, 0f, 0f);
                }

                yield return null;
            }

            SetInstantPose(toPos, dir);
            ResetLimbs();
            _animRoutine = null;
        }

        private IEnumerator BumpRoutine(Vector3 originPos, GridDir dir, float duration)
        {
            _isMoving = true;
            Quaternion targetRot = Quaternion.Euler(0f, GridHelper.ToYawDegrees(dir), 0f);
            Vector3 pushOffset = GridHelper.ToWorldDir(dir) * 0.16f;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float wave = Mathf.Sin(u * Mathf.PI);

                transform.position = originPos + pushOffset * wave;
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 0.45f);

                if (_rigRoot != null)
                {
                    _rigRoot.localRotation = Quaternion.Euler(wave * 16f, 0f, Mathf.Sin(u * Mathf.PI * 4f) * 5f);
                    _rigRoot.localScale = new Vector3(1f + wave * 0.08f, 1f - wave * 0.10f, 1f + wave * 0.08f);
                }

                if (_leftArm != null && _rightArm != null)
                {
                    _leftArm.localRotation = Quaternion.Euler(-wave * 60f, 0f, 0f);
                    _rightArm.localRotation = Quaternion.Euler(-wave * 60f, 0f, 0f);
                }

                yield return null;
            }

            SetInstantPose(originPos, dir);
            ResetLimbs();
            _animRoutine = null;
        }

        private IEnumerator VictoryRoutine()
        {
            _isMoving = true;
            float duration = 0.72f;
            float elapsed = 0f;
            Quaternion startRot = transform.rotation;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                if (_rigRoot != null)
                {
                    _rigRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * 0.42f, 0f);
                    transform.rotation = startRot * Quaternion.Euler(0f, u * 360f, 0f);
                }
                if (_leftArm != null && _rightArm != null)
                {
                    _leftArm.localRotation = Quaternion.Euler(-135f, 0f, -20f);
                    _rightArm.localRotation = Quaternion.Euler(-135f, 0f, 20f);
                }
                yield return null;
            }

            if (_rigRoot != null) _rigRoot.localPosition = Vector3.zero;
            ResetLimbs();
            _isMoving = false;
            _animRoutine = null;
        }

        private void ResetLimbs()
        {
            if (_leftArm != null) _leftArm.localRotation = Quaternion.identity;
            if (_rightArm != null) _rightArm.localRotation = Quaternion.identity;
            if (_leftLeg != null) _leftLeg.localRotation = Quaternion.identity;
            if (_rightLeg != null) _rightLeg.localRotation = Quaternion.identity;
        }

        private void Update()
        {
            if (_bodyPivot == null) return;
            _idleTime += Time.deltaTime;

            // Gentle idle breathing bob & antenna sway (nothing is statuary!)
            if (!_isMoving)
            {
                float breath = Mathf.Sin(_idleTime * 3.1f);
                _bodyPivot.localPosition = new Vector3(0f, 0.46f + breath * 0.018f, 0f);
                _bodyPivot.localScale = new Vector3(1f - breath * 0.015f, 1f + breath * 0.02f, 1f - breath * 0.015f);
            }

            if (_antennaL != null && _antennaR != null)
            {
                float sway = Mathf.Sin(_idleTime * 2.3f) * 5.5f;
                _antennaL.localRotation = Quaternion.Euler(sway * 0.5f, 0f, 11f + sway);
                _antennaR.localRotation = Quaternion.Euler(-sway * 0.5f, 0f, -11f - sway);
            }

            // Periodic cute eye blink
            if (_leftEye != null && _rightEye != null)
            {
                _blinkTimer += Time.deltaTime;
                if (_blinkTimer >= _nextBlinkTime)
                {
                    float blinkPhase = (_blinkTimer - _nextBlinkTime) / 0.14f;
                    if (blinkPhase < 1f)
                    {
                        float eyeH = Mathf.Lerp(0.052f, 0.006f, Mathf.Sin(blinkPhase * Mathf.PI));
                        _leftEye.localScale = new Vector3(0.055f, eyeH, 0.02f);
                        _rightEye.localScale = new Vector3(0.055f, eyeH, 0.02f);
                    }
                    else
                    {
                        _leftEye.localScale = new Vector3(0.055f, 0.052f, 0.02f);
                        _rightEye.localScale = new Vector3(0.055f, 0.052f, 0.02f);
                        _blinkTimer = 0f;
                        _nextBlinkTime = Random.Range(2.2f, 4.5f);
                    }
                }
            }
        }
    }
}
