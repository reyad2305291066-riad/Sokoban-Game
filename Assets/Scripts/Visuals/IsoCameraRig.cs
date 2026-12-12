using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace IsoBotSokoban
{
    /// <summary>
    /// Interactive Isometric Camera Rig:
    /// - Default 35° yaw / 36° pitch hero isometric view (makes W=Up, S=Down, A=Left, D=Right 100% natural!)
    /// - Smooth 90° snap rotation via Q / E keys or HUD buttons
    /// - Free 360° orbit & pitch adjustment via Right-Mouse Drag (or Middle-Mouse Drag)
    /// - Smooth Zoom via Mouse Scroll Wheel or HUD +/- buttons
    /// - Optional Player-Follow tracking so you never lose sight of the robot
    /// - Reset View (C key or Reset button)
    /// </summary>
    public class IsoCameraRig : MonoBehaviour
    {
        [Header("Default Isometric Framing")]
        [SerializeField] private float defaultPitch = 36f;
        [SerializeField] private float defaultYaw = 34f;
        [SerializeField] private float distance = 22f;

        [Header("Orbit & Zoom Limits")]
        [SerializeField] private float minPitch = 24f;
        [SerializeField] private float maxPitch = 68f;
        [SerializeField] private float minOrtho = 2.6f;
        [SerializeField] private float maxOrtho = 7.2f;
        [SerializeField] private float dragSensitivity = 0.28f;
        [SerializeField] private float zoomStep = 0.55f;

        [Header("Player Follow")]
        [SerializeField] private bool followPlayer = true;
        [SerializeField] private float followBlend = 0.48f; // Keeps island framed while tracking robot smoothly

        [Header("Title Screen Motion")]
        [SerializeField] private float titleOrbitAmplitude = 6.5f;
        [SerializeField] private float titleOrbitSpeed = 0.25f;

        public bool FollowPlayer => followPlayer;
        public float CurrentYaw => _currentYaw;

        private Camera _cam;
        private Transform _followTarget;
        private Vector3 _islandCenter = new Vector3(0f, 0.35f, 0f);
        private Vector3 _currentLookPoint = new Vector3(0f, 0.35f, 0f);

        private float _baseOrthoSize = 4.55f;
        private float _targetOrthoSize = 4.55f;
        private float _targetYaw = 34f;
        private float _currentYaw = 34f;
        private float _targetPitch = 36f;
        private float _currentPitch = 36f;

        private bool _isTitleMode = true;
        private bool _isDraggingOrbit;
        private Vector2 _lastPointerPos;

        private Vector3 _shakeOffset;
        private Coroutine _shakeRoutine;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
            _targetYaw = defaultYaw;
            _currentYaw = defaultYaw;
            _targetPitch = defaultPitch;
            _currentPitch = defaultPitch;
        }

        public void ConfigureForGrid(int gridWidth, int gridHeight, bool resetAngles = true)
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            float maxDim = Mathf.Max(gridWidth, gridHeight);
            float baseOrtho = maxDim <= 7 ? 4.45f : 5.05f;
            float aspect = _cam != null ? _cam.aspect : 16f / 9f;
            float aspectComp = aspect < 1.55f ? (1.65f / Mathf.Max(0.6f, aspect)) : 1f;
            _baseOrthoSize = baseOrtho * aspectComp;
            _targetOrthoSize = _baseOrthoSize;
            _islandCenter = new Vector3(0f, 0.35f, 0f);

            if (resetAngles)
            {
                _targetYaw = defaultYaw;
                _targetPitch = defaultPitch;
            }
            SnapNow();
        }

        public void SetFollowTarget(Transform target)
        {
            _followTarget = target;
        }

        public void SetTitleMode(bool titleMode)
        {
            _isTitleMode = titleMode;
            if (!titleMode)
                _isDraggingOrbit = false;
        }

        public void RotateStep(float deltaDegrees)
        {
            _targetYaw += deltaDegrees;
        }

        public void ZoomStep(float deltaOrtho)
        {
            _targetOrthoSize = Mathf.Clamp(_targetOrthoSize + deltaOrtho, minOrtho, maxOrtho);
        }

        public void ToggleFollowPlayer()
        {
            followPlayer = !followPlayer;
        }

        public void SetFollowPlayer(bool enabled)
        {
            followPlayer = enabled;
        }

        public void ResetView()
        {
            _targetYaw = defaultYaw;
            _targetPitch = defaultPitch;
            _targetOrthoSize = _baseOrthoSize;
        }

        /// <summary>
        /// Maps a desired 2D screen input direction (e.g. W=(0,1), S=(0,-1), A=(-1,0), D=(1,0))
        /// to the exact cardinal GridDir that visually moves in that direction from the CURRENT camera angle!
        /// </summary>
        public GridDir ScreenInputToGridDir(Vector2 inputDir)
        {
            if (inputDir.sqrMagnitude < 0.001f) return GridDir.North;
            inputDir.Normalize();

            // Project camera's horizontal Right and Forward onto XZ plane
            Vector3 camForward = transform.forward;
            camForward.y = 0f;
            if (camForward.sqrMagnitude < 0.0001f) camForward = Vector3.forward;
            camForward.Normalize();

            Vector3 camRight = transform.right;
            camRight.y = 0f;
            if (camRight.sqrMagnitude < 0.0001f) camRight = Vector3.right;
            camRight.Normalize();

            Vector3 desiredWorld = (camRight * inputDir.x + camForward * inputDir.y).normalized;

            // Choose the grid axis (North/+Z, South/-Z, East/+X, West/-X) best aligned with desiredWorld
            GridDir best = GridDir.North;
            float bestDot = -2f;

            GridDir[] candidates = { GridDir.North, GridDir.South, GridDir.East, GridDir.West };
            for (int i = 0; i < candidates.Length; i++)
            {
                float d = Vector3.Dot(desiredWorld, GridHelper.ToWorldDir(candidates[i]));
                if (d > bestDot)
                {
                    bestDot = d;
                    best = candidates[i];
                }
            }
            return best;
        }

        public void SnapNow()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            _currentYaw = _targetYaw;
            _currentPitch = _targetPitch;
            _currentLookPoint = ComputeDesiredLookPoint();
            if (_cam != null)
            {
                _cam.orthographic = true;
                _cam.orthographicSize = _targetOrthoSize;
            }
            ApplyCameraTransform(_currentPitch, _currentYaw, _currentLookPoint);
        }

        public void TriggerShake(float amplitude = 0.08f, float duration = 0.16f)
        {
            if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
            _shakeRoutine = StartCoroutine(ShakeRoutine(amplitude, duration));
        }

        private System.Collections.IEnumerator ShakeRoutine(float amplitude, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float damp = 1f - Mathf.Clamp01(elapsed / duration);
                _shakeOffset = new Vector3(
                    Random.Range(-1f, 1f) * amplitude * damp,
                    Random.Range(-1f, 1f) * amplitude * damp,
                    0f);
                yield return null;
            }
            _shakeOffset = Vector3.zero;
            _shakeRoutine = null;
        }

        private void Update()
        {
            if (_isTitleMode) return;
            HandleCameraInput();
        }

        private void HandleCameraInput()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.qKey.wasPressedThisFrame) RotateStep(-45f);
                if (kb.eKey.wasPressedThisFrame) RotateStep(45f);
                if (kb.cKey.wasPressedThisFrame) ResetView();
                if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) ZoomStep(-zoomStep);
                if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) ZoomStep(zoomStep);
            }

            var mouse = Mouse.current;
            if (mouse == null) return;

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            // Mouse wheel zoom
            if (!overUi)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    ZoomStep(scrollY > 0f ? -zoomStep * 0.65f : zoomStep * 0.65f);
                }
            }

            // Right-Click OR Middle-Click drag to freely orbit & tilt camera!
            bool dragHeld = mouse.rightButton.isPressed || mouse.middleButton.isPressed;
            bool dragStart = mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame;

            if (dragStart && !overUi)
            {
                _isDraggingOrbit = true;
                _lastPointerPos = mouse.position.ReadValue();
            }
            else if (!dragHeld)
            {
                _isDraggingOrbit = false;
            }

            if (_isDraggingOrbit)
            {
                Vector2 curPos = mouse.position.ReadValue();
                Vector2 delta = curPos - _lastPointerPos;
                _lastPointerPos = curPos;

                _targetYaw += delta.x * dragSensitivity;
                _targetPitch = Mathf.Clamp(_targetPitch - delta.y * dragSensitivity * 0.7f, minPitch, maxPitch);
            }
        }

        private Vector3 ComputeDesiredLookPoint()
        {
            if (!_isTitleMode && followPlayer && _followTarget != null)
            {
                Vector3 botPos = _followTarget.position;
                botPos.y = _islandCenter.y;
                // Blend smoothly between island center and player position so you track the robot without losing context
                return Vector3.Lerp(_islandCenter, botPos, followBlend);
            }
            return _islandCenter;
        }

        private void LateUpdate()
        {
            if (_cam == null) return;

            float desiredYaw = _isTitleMode
                ? defaultYaw + Mathf.Sin(Time.unscaledTime * titleOrbitSpeed) * titleOrbitAmplitude
                : _targetYaw;
            float desiredPitch = _isTitleMode ? defaultPitch : _targetPitch;
            Vector3 desiredLook = ComputeDesiredLookPoint();

            float smooth = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
            _currentYaw = Mathf.Lerp(_currentYaw, desiredYaw, smooth);
            _currentPitch = Mathf.Lerp(_currentPitch, desiredPitch, smooth);
            _currentLookPoint = Vector3.Lerp(_currentLookPoint, desiredLook, smooth);
            _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, _targetOrthoSize, smooth);

            ApplyCameraTransform(_currentPitch, _currentYaw, _currentLookPoint);
        }

        private void ApplyCameraTransform(float pitch, float yaw, Vector3 lookAt)
        {
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 backOffset = rot * new Vector3(0f, 0f, -distance);
            transform.rotation = rot;
            transform.position = lookAt + backOffset + transform.rotation * _shakeOffset;
        }
    }
}
