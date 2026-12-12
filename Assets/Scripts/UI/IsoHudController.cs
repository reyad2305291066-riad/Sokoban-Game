using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IsoBotSokoban
{
    /// <summary>
    /// Stylized uGUI HUD & complete Game Shell matching the reference picture's clean minimal aesthetic:
    /// - Top-Left: LEVEL XX + MOVES: 00 / 12
    /// - Top-Right: [Z] UNDO, [R] RESTART, and [||] PAUSE pill buttons
    /// - Bottom-Center: Dark slate rounded hint banner
    /// - Full Game Shell: Title Screen, Level Select, Pause & Audio Settings, Level Complete, Out of Moves, Victory, and Fade Curtain.
    /// </summary>
    public class IsoHudController : MonoBehaviour
    {
        private RectTransform _root;
        private Sprite _pillSprite;
        private Sprite _circleSprite;
        private Sprite _starSprite;
        private TMP_FontAsset _uiFont;

        // Screen groups
        private GameObject _hudGroup;
        private GameObject _titleGroup;
        private GameObject _levelSelectGroup;
        private GameObject _pauseGroup;
        private GameObject _levelCompleteGroup;
        private GameObject _outOfMovesGroup;
        private GameObject _victoryGroup;

        // Live HUD elements
        private TextMeshProUGUI _levelCodeText;
        private TextMeshProUGUI _movesText;
        private TextMeshProUGUI _hintText;
        private UnityEngine.UI.Button _undoButton;
        private CanvasGroup _undoCg;

        // Title pulse
        private RectTransform _titlePlayBtnRect;
        private TextMeshProUGUI _titlePromptText;

        // Level Select dynamic cards
        private readonly List<TextMeshProUGUI> _levelStarLabels = new List<TextMeshProUGUI>();

        // Pause audio sliders & camera toggle
        private UnityEngine.UI.Slider _musicSlider;
        private UnityEngine.UI.Slider _sfxSlider;
        private TextMeshProUGUI _camFollowBtnLabel;

        // Level Complete elements
        private RectTransform _completeCardRect;
        private TextMeshProUGUI _completeTitleText;
        private readonly UnityEngine.UI.Image[] _completeStarIcons = new UnityEngine.UI.Image[3];
        private TextMeshProUGUI _completeStatsText;
        private TextMeshProUGUI _completeNextBtnLabel;

        // Victory elements
        private TextMeshProUGUI _victoryStarsText;

        // Fade curtain & milestone flash
        private UnityEngine.UI.Image _fadeCurtain;
        private UnityEngine.UI.Image _milestoneFlash;

        private bool _built;

        private void Awake()
        {
            EnsureBuilt();
        }

        public void EnsureBuilt()
        {
            if (_built) return;
            _built = true;

            _root = GetComponent<RectTransform>();
            _pillSprite = ProceduralTextures.GetRoundedPillSprite();
            _circleSprite = ProceduralTextures.GetCircleSprite();
            _starSprite = ProceduralTextures.GetStarSprite();
            _uiFont = ResolveUiFont();

            // Clear any pre-existing children cleanly
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);

            BuildGameplayHud();
            BuildTitleScreen();
            BuildLevelSelectOverlay();
            BuildPauseOverlay();
            BuildLevelCompleteOverlay();
            BuildOutOfMovesOverlay();
            BuildVictoryOverlay();
            BuildOverlaysAndFade();
        }

        // ==================== 1. IN-GAME HUD (EXACT REFERENCE LAYOUT) ====================

        private void BuildGameplayHud()
        {
            _hudGroup = CreateFullScreenContainer("GameplayHUD", _root);

            // Top-Left: LEVEL 01 + MOVES: 00 / 12 (matching exact clean crisp typography of the pic!)
            var topLeft = CreateRect("TopLeftInfo", _hudGroup.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f));
            topLeft.anchoredPosition = new Vector2(52f, -42f);
            topLeft.sizeDelta = new Vector2(420f, 110f);

            _levelCodeText = CreateTmp("LevelCodeText", topLeft, "LEVEL 01", 46, FontStyles.Bold, IsoPalette.UiInkDark, TextAlignmentOptions.TopLeft);
            _levelCodeText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _levelCodeText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _levelCodeText.rectTransform.pivot = new Vector2(0f, 1f);
            _levelCodeText.rectTransform.anchoredPosition = Vector2.zero;
            _levelCodeText.rectTransform.sizeDelta = new Vector2(0f, 54f);
            _levelCodeText.characterSpacing = 2f;

            _movesText = CreateTmp("MovesText", topLeft, "MOVES: 00 / 12", 26, FontStyles.Bold, IsoPalette.UiInkDark, TextAlignmentOptions.TopLeft);
            _movesText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _movesText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _movesText.rectTransform.pivot = new Vector2(0f, 1f);
            _movesText.rectTransform.anchoredPosition = new Vector2(2f, -54f);
            _movesText.rectTransform.sizeDelta = new Vector2(0f, 38f);
            _movesText.characterSpacing = 1f;

            // Top-Right: [Z] UNDO | [R] RESTART | [||] PAUSE
            var topRight = CreateRect("TopRightControls", _hudGroup.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f));
            topRight.anchoredPosition = new Vector2(-48f, -42f);
            topRight.sizeDelta = new Vector2(460f, 62f);

            var hlg = topRight.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleRight;
            hlg.spacing = 14f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Undo Pill [Z] UNDO
            _undoButton = CreateKeycapPillButton("UndoButton", topRight, "Z", "UNDO", 148f, 56f, IsoPalette.UiDarkSlate, () =>
            {
                SokobanGameManager.Instance?.UndoLastMove();
            });
            _undoCg = _undoButton.gameObject.AddComponent<CanvasGroup>();

            // Restart Pill [R] RESTART (matches picture!)
            CreateKeycapPillButton("RestartButton", topRight, "R", "RESTART", 196f, 56f, IsoPalette.UiDarkSlate, () =>
            {
                SokobanGameManager.Instance?.RestartCurrentLevel();
            });

            // Pause Square Pill [||] (matches picture!)
            var pauseBtn = CreatePillButton("PauseButton", topRight, "", 58f, 56f, IsoPalette.UiDarkSlate, () =>
            {
                SokobanGameManager.Instance?.TogglePause();
            });
            // Draw crisp two vertical pause bars inside the pause button (no missing unicode glyphs!)
            var barL = CreateUiImage("PauseBarL", pauseBtn.transform, _pillSprite, IsoPalette.UiTextLight);
            barL.rectTransform.sizeDelta = new Vector2(7f, 22f);
            barL.rectTransform.anchoredPosition = new Vector2(-6f, 0f);
            barL.raycastTarget = false;
            var barR = CreateUiImage("PauseBarR", pauseBtn.transform, _pillSprite, IsoPalette.UiTextLight);
            barR.rectTransform.sizeDelta = new Vector2(7f, 22f);
            barR.rectTransform.anchoredPosition = new Vector2(6f, 0f);
            barR.raycastTarget = false;

            // Bottom-Center: Dark Slate Hint Toast ("Push the box onto the target tile!")
            var bottomBar = CreateRect("BottomHintBanner", _hudGroup.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            bottomBar.anchoredPosition = new Vector2(0f, 24f);
            bottomBar.sizeDelta = new Vector2(820f, 54f);

            var bannerImg = bottomBar.gameObject.AddComponent<UnityEngine.UI.Image>();
            bannerImg.sprite = _pillSprite;
            bannerImg.type = UnityEngine.UI.Image.Type.Sliced;
            bannerImg.color = new Color(IsoPalette.UiDarkSlate.r, IsoPalette.UiDarkSlate.g, IsoPalette.UiDarkSlate.b, 0.94f);
            bannerImg.raycastTarget = false;

            _hintText = CreateTmp("HintText", bottomBar, "Push the box onto the target tile!", 22, FontStyles.Bold, IsoPalette.UiTextLight, TextAlignmentOptions.Center);
            StretchFull(_hintText.rectTransform, 28f, 4f);

            // Bottom-Left: Sleek Compact On-Screen Move D-Pad (Camera-Relative W / A / S / D)
            var dpad = CreateRect("MoveDPad", _hudGroup.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f));
            dpad.anchoredPosition = new Vector2(36f, 24f);
            dpad.sizeDelta = new Vector2(174f, 174f);

            Color padBg = new Color(IsoPalette.UiDarkSlate.r, IsoPalette.UiDarkSlate.g, IsoPalette.UiDarkSlate.b, 0.88f);
            var btnUp = CreatePillButton("PadUp", dpad, "W", 54f, 54f, padBg, () => SokobanGameManager.Instance?.QueueScreenInput(Vector2.up), IsoPalette.UiTextLight, 22);
            btnUp.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 56f);

            var btnDown = CreatePillButton("PadDown", dpad, "S", 54f, 54f, padBg, () => SokobanGameManager.Instance?.QueueScreenInput(Vector2.down), IsoPalette.UiTextLight, 22);
            btnDown.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -56f);

            var btnLeft = CreatePillButton("PadLeft", dpad, "A", 54f, 54f, padBg, () => SokobanGameManager.Instance?.QueueScreenInput(Vector2.left), IsoPalette.UiTextLight, 22);
            btnLeft.GetComponent<RectTransform>().anchoredPosition = new Vector2(-56f, 0f);

            var btnRight = CreatePillButton("PadRight", dpad, "D", 54f, 54f, padBg, () => SokobanGameManager.Instance?.QueueScreenInput(Vector2.right), IsoPalette.UiTextLight, 22);
            btnRight.GetComponent<RectTransform>().anchoredPosition = new Vector2(56f, 0f);

            // Center dot indicator inside D-pad
            var padCenter = CreateUiImage("PadCenter", dpad, _circleSprite, new Color(IsoPalette.CircuitIdle.r, IsoPalette.CircuitIdle.g, IsoPalette.CircuitIdle.b, 0.72f));
            padCenter.rectTransform.sizeDelta = new Vector2(18f, 18f);
            padCenter.raycastTarget = false;

            // Bottom-Right: Compact Camera Control Bar (Rotate Q/E, Zoom +/-, Reset C)
            var camBar = CreateRect("CameraControlsBar", _hudGroup.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f));
            camBar.anchoredPosition = new Vector2(-36f, 24f);
            camBar.sizeDelta = new Vector2(310f, 54f);

            var camHlg = camBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            camHlg.childAlignment = TextAnchor.MiddleRight;
            camHlg.spacing = 8f;
            camHlg.childControlWidth = false;
            camHlg.childControlHeight = false;

            CreatePillButton("CamRotLeft", camBar, "< Q", 60f, 48f, padBg, () =>
            {
                SynthAudioManager.Instance?.PlayUiClick();
                SokobanGameManager.Instance?.CameraRig?.RotateStep(-45f);
            }, IsoPalette.UiTextLight, 18);

            CreatePillButton("CamRotRight", camBar, "E >", 60f, 48f, padBg, () =>
            {
                SynthAudioManager.Instance?.PlayUiClick();
                SokobanGameManager.Instance?.CameraRig?.RotateStep(45f);
            }, IsoPalette.UiTextLight, 18);

            CreatePillButton("CamZoomIn", camBar, "+", 48f, 48f, padBg, () =>
            {
                SynthAudioManager.Instance?.PlayUiClick();
                SokobanGameManager.Instance?.CameraRig?.ZoomStep(-0.55f);
            }, IsoPalette.UiTextLight, 24);

            CreatePillButton("CamZoomOut", camBar, "-", 48f, 48f, padBg, () =>
            {
                SynthAudioManager.Instance?.PlayUiClick();
                SokobanGameManager.Instance?.CameraRig?.ZoomStep(0.55f);
            }, IsoPalette.UiTextLight, 24);

            CreatePillButton("CamReset", camBar, "CAM", 64f, 48f, padBg, () =>
            {
                SynthAudioManager.Instance?.PlayUiClick();
                SokobanGameManager.Instance?.CameraRig?.ResetView();
            }, IsoPalette.CircuitActive, 16);
        }

        // ==================== 2. TITLE SCREEN (OVER LIVE SUNLIT ISLAND) ====================

        private void BuildTitleScreen()
        {
            _titleGroup = CreateFullScreenContainer("TitleScreen", _root);

            // Subtle top header title badge over the sunlit floating island (leaves center island unobstructed!)
            var header = CreateRect("TitleHeader", _titleGroup.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            header.anchoredPosition = new Vector2(0f, -54f);
            header.sizeDelta = new Vector2(780f, 150f);

            var titleText = CreateTmp("GameTitle", header, "ISOBOT SOKOBAN", 68, FontStyles.Bold, IsoPalette.UiInkDark, TextAlignmentOptions.Center);
            titleText.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            titleText.rectTransform.sizeDelta = new Vector2(780f, 82f);
            titleText.characterSpacing = 5f;

            var subtitle = CreateTmp("GameSubtitle", header, "ISOMETRIC CIRCUIT PUZZLE", 22, FontStyles.Bold, IsoPalette.UiDarkSlate, TextAlignmentOptions.Center);
            subtitle.rectTransform.anchoredPosition = new Vector2(0f, -40f);
            subtitle.rectTransform.sizeDelta = new Vector2(540f, 36f);
            subtitle.characterSpacing = 7f;

            // Bottom action cluster
            var bottomCluster = CreateRect("TitleActions", _titleGroup.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            bottomCluster.anchoredPosition = new Vector2(0f, 52f);
            bottomCluster.sizeDelta = new Vector2(560f, 128f);

            var playBtn = CreatePillButton("PlayButton", bottomCluster, "PLAY", 240f, 66f, IsoPalette.CircuitIdle, () =>
            {
                SokobanGameManager.Instance?.StartGameFromTitle();
            }, IsoPalette.UiInkDark, 30);
            _titlePlayBtnRect = playBtn.GetComponent<RectTransform>();
            _titlePlayBtnRect.anchoredPosition = new Vector2(-128f, 22f);

            var selectBtn = CreatePillButton("LevelsButton", bottomCluster, "LEVELS", 220f, 66f, IsoPalette.UiDarkSlate, () =>
            {
                SynthAudioManager.Instance?.PlayUiClick();
                ShowLevelSelect(true);
            }, IsoPalette.UiTextLight, 26);
            selectBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(126f, 22f);

            _titlePromptText = CreateTmp("PromptLine", bottomCluster, "PRESS ENTER OR CLICK PLAY  |  WASD / ARROWS / SWIPE", 18, FontStyles.Bold, IsoPalette.UiInkDark, TextAlignmentOptions.Center);
            _titlePromptText.rectTransform.anchoredPosition = new Vector2(0f, -42f);
            _titlePromptText.rectTransform.sizeDelta = new Vector2(680f, 32f);
            _titlePromptText.characterSpacing = 2.5f;
        }

        // ==================== 3. LEVEL SELECT OVERLAY ====================

        private void BuildLevelSelectOverlay()
        {
            _levelSelectGroup = CreateScrimOverlay("LevelSelectOverlay", _root);

            var card = CreateCardPanel("LevelSelectCard", _levelSelectGroup.transform, new Vector2(760f, 540f));

            var heading = CreateTmp("Heading", card, "SELECT LEVEL", 40, FontStyles.Bold, IsoPalette.UiTextLight, TextAlignmentOptions.Center);
            heading.rectTransform.anchoredPosition = new Vector2(0f, 212f);
            heading.rectTransform.sizeDelta = new Vector2(600f, 56f);
            heading.characterSpacing = 3f;

            var listArea = CreateRect("LevelsList", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            listArea.anchoredPosition = new Vector2(0f, 12f);
            listArea.sizeDelta = new Vector2(660f, 320f);

            var vlg = listArea.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;

            var levels = LevelCatalog.GetLevels();
            _levelStarLabels.Clear();

            for (int i = 0; i < levels.Count; i++)
            {
                int capturedIdx = i;
                var lv = levels[i];
                var rowBtn = CreatePillButton($"LevelBtn_{i}", listArea, "", 640f, 54f, IsoPalette.UiDarkSlateHover, () =>
                {
                    ShowLevelSelect(false);
                    SokobanGameManager.Instance?.SelectAndPlayLevel(capturedIdx);
                });

                var lbl = CreateTmp("Title", rowBtn.transform, $"{lv.displayCode}  —  {lv.title}", 23, FontStyles.Bold, IsoPalette.UiTextLight, TextAlignmentOptions.MidlineLeft);
                lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
                lbl.rectTransform.anchorMax = new Vector2(0.72f, 1f);
                lbl.rectTransform.offsetMin = new Vector2(24f, 0f);
                lbl.rectTransform.offsetMax = Vector2.zero;

                var stars = CreateTmp("Stars", rowBtn.transform, "0 / 3 STARS", 20, FontStyles.Bold, IsoPalette.BrassGold, TextAlignmentOptions.MidlineRight);
                stars.rectTransform.anchorMin = new Vector2(0.72f, 0f);
                stars.rectTransform.anchorMax = new Vector2(1f, 1f);
                stars.rectTransform.offsetMin = Vector2.zero;
                stars.rectTransform.offsetMax = new Vector2(-24f, 0f);
                _levelStarLabels.Add(stars);
            }

            var closeBtn = CreatePillButton("CloseLevels", card, "BACK", 200f, 52f, IsoPalette.UiDarkSlateDeep, () =>
            {
                SynthAudioManager.Instance?.PlayUiClick();
                ShowLevelSelect(false);
            }, IsoPalette.UiTextLight, 22);
            closeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -214f);

            _levelSelectGroup.SetActive(false);
        }

        // ==================== 4. PAUSE & AUDIO SETTINGS OVERLAY ====================

        private void BuildPauseOverlay()
        {
            _pauseGroup = CreateScrimOverlay("PauseOverlay", _root);

            var card = CreateCardPanel("PauseCard", _pauseGroup.transform, new Vector2(580f, 620f));

            var heading = CreateTmp("PauseHeading", card, "PAUSED & SETTINGS", 36, FontStyles.Bold, IsoPalette.UiTextLight, TextAlignmentOptions.Center);
            heading.rectTransform.anchoredPosition = new Vector2(0f, 250f);
            heading.rectTransform.sizeDelta = new Vector2(500f, 52f);
            heading.characterSpacing = 3f;

            var resumeBtn = CreatePillButton("ResumeBtn", card, "RESUME", 360f, 54f, IsoPalette.CircuitIdle, () =>
            {
                SokobanGameManager.Instance?.TogglePause();
            }, IsoPalette.UiInkDark, 24);
            resumeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 174f);

            var restartBtn = CreatePillButton("PauseRestartBtn", card, "RESTART LEVEL", 360f, 48f, IsoPalette.UiDarkSlateHover, () =>
            {
                SokobanGameManager.Instance?.RestartCurrentLevel();
            }, IsoPalette.UiTextLight, 20);
            restartBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 114f);

            var levelsBtn = CreatePillButton("PauseLevelsBtn", card, "SELECT LEVEL", 360f, 48f, IsoPalette.UiDarkSlateHover, () =>
            {
                SynthAudioManager.Instance?.PlayUiClick();
                ShowLevelSelect(true);
            }, IsoPalette.UiTextLight, 20);
            levelsBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 56f);

            var titleBtn = CreatePillButton("PauseTitleBtn", card, "TITLE SCREEN", 360f, 48f, IsoPalette.UiDarkSlateDeep, () =>
            {
                SokobanGameManager.Instance?.ReturnToTitle();
            }, IsoPalette.UiTextLight, 20);
            titleBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -2f);

            // Clean Camera Follow Toggle
            var camFollowBtn = CreatePillButton("CamFollowToggle", card, "CAMERA FOLLOW: ON", 360f, 46f, IsoPalette.UiDarkSlateHover, () =>
            {
                SynthAudioManager.Instance?.PlayUiClick();
                var rig = SokobanGameManager.Instance?.CameraRig;
                if (rig != null)
                {
                    rig.ToggleFollowPlayer();
                    RefreshCamFollowLabel();
                }
            }, IsoPalette.CircuitActive, 19);
            camFollowBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -68f);
            _camFollowBtnLabel = camFollowBtn.GetComponentInChildren<TextMeshProUGUI>();

            // Settings sliders bound to SynthAudioManager
            _musicSlider = CreateAudioSliderRow("MusicVolRow", card, "MUSIC", new Vector2(0f, -134f), v =>
            {
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.MusicVolume = v;
            });

            _sfxSlider = CreateAudioSliderRow("SfxVolRow", card, "SFX", new Vector2(0f, -182f), v =>
            {
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.SfxVolume = v;
            });

            var controls = CreateTmp("ControlsLegend", card,
                "Move: WASD / Arrows / Click Adjacent Tile / On-Screen D-Pad\nCamera: Q & E Rotate  |  Right-Drag Orbit  |  Scroll Zoom  |  C Reset\nZ = Undo   |   R = Restart   |   Esc = Pause",
                15, FontStyles.Normal, IsoPalette.UiTextMuted, TextAlignmentOptions.Center);
            controls.rectTransform.anchoredPosition = new Vector2(0f, -252f);
            controls.rectTransform.sizeDelta = new Vector2(530f, 68f);

            _pauseGroup.SetActive(false);
        }

        private void RefreshCamFollowLabel()
        {
            if (_camFollowBtnLabel == null) return;
            bool on = SokobanGameManager.Instance != null
                   && SokobanGameManager.Instance.CameraRig != null
                   && SokobanGameManager.Instance.CameraRig.FollowPlayer;
            _camFollowBtnLabel.text = on ? "CAMERA FOLLOW: ON" : "CAMERA FOLLOW: OFF";
            _camFollowBtnLabel.color = on ? IsoPalette.CircuitActive : IsoPalette.UiTextMuted;
        }

        // ==================== 5. LEVEL COMPLETE OVERLAY ====================

        private void BuildLevelCompleteOverlay()
        {
            _levelCompleteGroup = CreateScrimOverlay("LevelCompleteOverlay", _root);

            _completeCardRect = CreateCardPanel("CompleteCard", _levelCompleteGroup.transform, new Vector2(580f, 410f));

            _completeTitleText = CreateTmp("CompleteTitle", _completeCardRect, "LEVEL 01 COMPLETE!", 38, FontStyles.Bold, IsoPalette.CircuitActive, TextAlignmentOptions.Center);
            _completeTitleText.rectTransform.anchoredPosition = new Vector2(0f, 134f);
            _completeTitleText.rectTransform.sizeDelta = new Vector2(540f, 56f);
            _completeTitleText.characterSpacing = 2f;

            // Three crisp procedural 5-pointed star sprites (never renders missing font glyph boxes!)
            var starsRow = CreateRect("CompleteStarsRow", _completeCardRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            starsRow.anchoredPosition = new Vector2(0f, 56f);
            starsRow.sizeDelta = new Vector2(260f, 68f);
            for (int i = 0; i < 3; i++)
            {
                var st = CreateUiImage("StarIcon_" + i, starsRow, _starSprite, IsoPalette.BrassGold);
                st.rectTransform.anchoredPosition = new Vector2((i - 1) * 78f, 0f);
                st.rectTransform.sizeDelta = new Vector2(62f, 62f);
                st.raycastTarget = false;
                _completeStarIcons[i] = st;
            }

            _completeStatsText = CreateTmp("CompleteStats", _completeCardRect, "MOVES: 07 / 12  (PAR 07)", 24, FontStyles.Bold, IsoPalette.UiTextLight, TextAlignmentOptions.Center);
            _completeStatsText.rectTransform.anchoredPosition = new Vector2(0f, -16f);
            _completeStatsText.rectTransform.sizeDelta = new Vector2(480f, 40f);

            var nextBtn = CreatePillButton("NextLevelBtn", _completeCardRect, "NEXT LEVEL", 280f, 62f, IsoPalette.CircuitIdle, () =>
            {
                SokobanGameManager.Instance?.NextLevel();
            }, IsoPalette.UiInkDark, 26);
            nextBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -96f);
            _completeNextBtnLabel = nextBtn.GetComponentInChildren<TextMeshProUGUI>();

            var replayBtn = CreatePillButton("ReplayBtn", _completeCardRect, "REPLAY", 180f, 46f, IsoPalette.UiDarkSlateDeep, () =>
            {
                SokobanGameManager.Instance?.RestartCurrentLevel();
            }, IsoPalette.UiTextLight, 20);
            replayBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -162f);

            _levelCompleteGroup.SetActive(false);
        }

        // ==================== 6. OUT OF MOVES OVERLAY ====================

        private void BuildOutOfMovesOverlay()
        {
            _outOfMovesGroup = CreateScrimOverlay("OutOfMovesOverlay", _root);
            var card = CreateCardPanel("OutOfMovesCard", _outOfMovesGroup.transform, new Vector2(540f, 340f));

            var heading = CreateTmp("OomTitle", card, "OUT OF MOVES!", 38, FontStyles.Bold, IsoPalette.UiWarnAmber, TextAlignmentOptions.Center);
            heading.rectTransform.anchoredPosition = new Vector2(0f, 102f);
            heading.rectTransform.sizeDelta = new Vector2(480f, 54f);

            var body = CreateTmp("OomBody", card, "No worries — undo a step or restart the circuit!", 22, FontStyles.Normal, IsoPalette.UiTextLight, TextAlignmentOptions.Center);
            body.rectTransform.anchoredPosition = new Vector2(0f, 36f);
            body.rectTransform.sizeDelta = new Vector2(460f, 48f);

            var undoBtn = CreatePillButton("OomUndoBtn", card, "UNDO STEP (Z)", 260f, 54f, IsoPalette.UiDarkSlateHover, () =>
            {
                SokobanGameManager.Instance?.UndoLastMove();
            }, IsoPalette.UiTextLight, 22);
            undoBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -38f);

            var restartBtn = CreatePillButton("OomRestartBtn", card, "RESTART (R)", 260f, 56f, IsoPalette.CircuitIdle, () =>
            {
                SokobanGameManager.Instance?.RestartCurrentLevel();
            }, IsoPalette.UiInkDark, 24);
            restartBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -108f);

            _outOfMovesGroup.SetActive(false);
        }

        // ==================== 7. VICTORY OVERLAY ====================

        private void BuildVictoryOverlay()
        {
            _victoryGroup = CreateScrimOverlay("VictoryOverlay", _root);
            var card = CreateCardPanel("VictoryCard", _victoryGroup.transform, new Vector2(620f, 410f));

            var heading = CreateTmp("VictoryHeading", card, "ALL CIRCUITS RESTORED!", 36, FontStyles.Bold, IsoPalette.CircuitActive, TextAlignmentOptions.Center);
            heading.rectTransform.anchoredPosition = new Vector2(0f, 132f);
            heading.rectTransform.sizeDelta = new Vector2(560f, 54f);

            var sub = CreateTmp("VictorySub", card, "You mastered all 5 Sky-Island Sokoban puzzles!", 22, FontStyles.Normal, IsoPalette.UiTextLight, TextAlignmentOptions.Center);
            sub.rectTransform.anchoredPosition = new Vector2(0f, 68f);
            sub.rectTransform.sizeDelta = new Vector2(520f, 42f);

            _victoryStarsText = CreateTmp("VictoryStars", card, "TOTAL STARS: 15 / 15", 30, FontStyles.Bold, IsoPalette.BrassGold, TextAlignmentOptions.Center);
            _victoryStarsText.rectTransform.anchoredPosition = new Vector2(0f, 2f);
            _victoryStarsText.rectTransform.sizeDelta = new Vector2(480f, 48f);

            var replayAll = CreatePillButton("VictoryPlayAgain", card, "PLAY AGAIN", 260f, 58f, IsoPalette.CircuitIdle, () =>
            {
                SokobanGameManager.Instance?.SelectAndPlayLevel(0);
            }, IsoPalette.UiInkDark, 24);
            replayAll.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -82f);

            var toTitle = CreatePillButton("VictoryTitle", card, "TITLE SCREEN", 220f, 48f, IsoPalette.UiDarkSlateDeep, () =>
            {
                SokobanGameManager.Instance?.ReturnToTitle();
            }, IsoPalette.UiTextLight, 20);
            toTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -148f);

            _victoryGroup.SetActive(false);
        }

        private void BuildOverlaysAndFade()
        {
            _milestoneFlash = CreateFullScreenTint("MilestoneFlash", new Color(IsoPalette.CircuitActive.r, IsoPalette.CircuitActive.g, IsoPalette.CircuitActive.b, 0f));
            _fadeCurtain = CreateFullScreenTint("FadeCurtain", new Color(IsoPalette.UiDarkSlateDeep.r, IsoPalette.UiDarkSlateDeep.g, IsoPalette.UiDarkSlateDeep.b, 0f));
        }

        // ==================== LIVE UPDATES & STATE TRANSITIONS ====================

        public void OnGameStateChanged(GameState state, LevelDef level, int movesUsed, int moveLimit, int starsEarned, bool canUndo)
        {
            EnsureBuilt();
            _hudGroup.SetActive(state == GameState.Playing || state == GameState.Paused || state == GameState.OutOfMoves || state == GameState.LevelComplete);
            _titleGroup.SetActive(state == GameState.Title);
            _pauseGroup.SetActive(state == GameState.Paused);
            _levelCompleteGroup.SetActive(state == GameState.LevelComplete);
            _outOfMovesGroup.SetActive(state == GameState.OutOfMoves);
            _victoryGroup.SetActive(state == GameState.Victory);
            if (state != GameState.Title && state != GameState.Paused)
                _levelSelectGroup.SetActive(false);

            RefreshHud(level, movesUsed, moveLimit, canUndo);

            if (state == GameState.Paused)
            {
                if (SynthAudioManager.Instance != null)
                {
                    _musicSlider.SetValueWithoutNotify(SynthAudioManager.Instance.MusicVolume);
                    _sfxSlider.SetValueWithoutNotify(SynthAudioManager.Instance.SfxVolume);
                }
                RefreshCamFollowLabel();
            }
            else if (state == GameState.LevelComplete && level != null)
            {
                _completeTitleText.text = $"{level.displayCode} COMPLETE!";
                for (int i = 0; i < _completeStarIcons.Length; i++)
                {
                    if (_completeStarIcons[i] != null)
                        _completeStarIcons[i].color = i < starsEarned ? IsoPalette.BrassGold : new Color(IsoPalette.UiDarkSlateDeep.r, IsoPalette.UiDarkSlateDeep.g, IsoPalette.UiDarkSlateDeep.b, 0.85f);
                }
                _completeStatsText.text = $"MOVES: {movesUsed:00} / {moveLimit:00}   |   PAR {level.parMoves:00}";
                bool isLast = SokobanGameManager.Instance != null && level.index + 1 >= SokobanGameManager.Instance.TotalLevels;
                if (_completeNextBtnLabel != null)
                    _completeNextBtnLabel.text = isLast ? "FINISH" : "NEXT LEVEL";
                StartCoroutine(MilestonePopRoutine());
            }
            else if (state == GameState.Victory && SokobanGameManager.Instance != null)
            {
                int earned = SokobanGameManager.Instance.GetTotalEarnedStars();
                int max = SokobanGameManager.Instance.TotalLevels * 3;
                _victoryStarsText.text = $"TOTAL STARS: {earned} / {max}";
            }
        }

        public void RefreshHud(LevelDef level, int movesUsed, int moveLimit, bool canUndo)
        {
            EnsureBuilt();
            if (level == null) return;

            _levelCodeText.text = level.displayCode;
            _movesText.text = $"MOVES: {movesUsed:00} / {moveLimit:00}";

            int remaining = moveLimit - movesUsed;
            if (remaining <= 0) _movesText.color = IsoPalette.UiDangerRed;
            else if (remaining <= 3) _movesText.color = IsoPalette.UiWarnAmber;
            else _movesText.color = IsoPalette.UiInkDark;

            _hintText.text = level.hintText;

            if (_undoButton != null) _undoButton.interactable = canUndo;
            if (_undoCg != null) _undoCg.alpha = canUndo ? 1f : 0.62f;
        }

        private void ShowLevelSelect(bool visible)
        {
            if (visible && SokobanGameManager.Instance != null)
            {
                for (int i = 0; i < _levelStarLabels.Count; i++)
                {
                    int s = SokobanGameManager.Instance.GetSavedStars(i);
                    _levelStarLabels[i].text = s > 0 ? $"{s} / 3 STARS" : "PLAY";
                    _levelStarLabels[i].color = s > 0 ? IsoPalette.BrassGold : IsoPalette.UiTextMuted;
                }
            }
            _levelSelectGroup.SetActive(visible);
        }

        private IEnumerator MilestonePopRoutine()
        {
            // Brief emerald accent flash + OutBack card scale pop!
            StartCoroutine(Ease.Tween(0.18f, t =>
            {
                if (_milestoneFlash != null)
                {
                    var c = IsoPalette.CircuitActive;
                    c.a = Mathf.Lerp(0.45f, 0f, t);
                    _milestoneFlash.color = c;
                }
            }, Ease.OutCubic, true));

            if (_completeCardRect != null)
            {
                _completeCardRect.localScale = Vector3.one * 0.72f;
                yield return Ease.Tween(0.32f, t =>
                {
                    _completeCardRect.localScale = Vector3.one * Mathf.LerpUnclamped(0.72f, 1f, t);
                }, Ease.OutBack, true);
                _completeCardRect.localScale = Vector3.one;
            }
        }

        public void ClearFadeInstant()
        {
            if (_fadeCurtain != null)
            {
                var c = IsoPalette.UiDarkSlateDeep;
                c.a = 0f;
                _fadeCurtain.color = c;
            }
        }

        public IEnumerator FadeToBlack(float dur)
        {
            EnsureBuilt();
            yield return Ease.Tween(dur, t =>
            {
                var c = IsoPalette.UiDarkSlateDeep;
                c.a = t;
                _fadeCurtain.color = c;
            }, Ease.OutCubic, true);
        }

        public IEnumerator FadeFromBlack(float dur)
        {
            EnsureBuilt();
            yield return Ease.Tween(dur, t =>
            {
                var c = IsoPalette.UiDarkSlateDeep;
                c.a = 1f - t;
                _fadeCurtain.color = c;
            }, Ease.OutCubic, true);
        }

        private void Update()
        {
            if (_titleGroup != null && _titleGroup.activeSelf)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f);
                if (_titlePromptText != null)
                {
                    var c = IsoPalette.UiInkDark;
                    c.a = Mathf.Lerp(0.55f, 0.96f, pulse);
                    _titlePromptText.color = c;
                }
                if (_titlePlayBtnRect != null)
                {
                    float s = 1f + pulse * 0.035f;
                    _titlePlayBtnRect.localScale = new Vector3(s, s, 1f);
                }
            }
        }

        // ==================== UI CONSTRUCTION HELPERS ====================

        private GameObject CreateFullScreenContainer(string name, Transform parent)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            StretchFull(rt, 0f, 0f);
            return go;
        }

        private GameObject CreateScrimOverlay(string name, Transform parent)
        {
            var go = CreateFullScreenContainer(name, parent);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = IsoPalette.UiScrim;
            img.raycastTarget = true;
            return go;
        }

        private RectTransform CreateCardPanel(string name, Transform parent, Vector2 size)
        {
            var rt = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.sizeDelta = size;
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.sprite = _pillSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = new Color(IsoPalette.UiDarkSlate.r, IsoPalette.UiDarkSlate.g, IsoPalette.UiDarkSlate.b, 0.97f);
            img.raycastTarget = true;
            return rt;
        }

        private UnityEngine.UI.Button CreateKeycapPillButton(string name, Transform parent, string keyChar, string label, float width, float height, Color bg, System.Action onClick)
        {
            var btn = CreatePillButton(name, parent, "", width, height, bg, onClick);

            // Keycap badge [R] / [Z] on the left side matching the picture!
            var capBg = CreateUiImage("Keycap", btn.transform, _pillSprite, new Color(1f, 1f, 1f, 0.18f));
            capBg.type = UnityEngine.UI.Image.Type.Sliced;
            capBg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            capBg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            capBg.rectTransform.pivot = new Vector2(0f, 0.5f);
            capBg.rectTransform.anchoredPosition = new Vector2(14f, 0f);
            capBg.rectTransform.sizeDelta = new Vector2(34f, 34f);
            capBg.raycastTarget = false;

            var keyTmp = CreateTmp("KeyLabel", capBg.transform, keyChar, 20, FontStyles.Bold, IsoPalette.UiTextLight, TextAlignmentOptions.Center);
            StretchFull(keyTmp.rectTransform, 0f, 0f);

            var textTmp = CreateTmp("BtnText", btn.transform, label, 21, FontStyles.Bold, IsoPalette.UiTextLight, TextAlignmentOptions.MidlineLeft);
            textTmp.rectTransform.anchorMin = new Vector2(0f, 0f);
            textTmp.rectTransform.anchorMax = new Vector2(1f, 1f);
            textTmp.rectTransform.offsetMin = new Vector2(58f, 0f);
            textTmp.rectTransform.offsetMax = new Vector2(-12f, 0f);
            textTmp.characterSpacing = 1.2f;

            return btn;
        }

        private UnityEngine.UI.Button CreatePillButton(string name, Transform parent, string label, float width, float height, Color bg, System.Action onClick, Color? textColor = null, float fontSize = 22f)
        {
            var rt = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rt.sizeDelta = new Vector2(width, height);

            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.sprite = _pillSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = bg;
            img.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.5f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            if (!string.IsNullOrEmpty(label))
            {
                var tmp = CreateTmp("Label", rt, label, fontSize, FontStyles.Bold, textColor ?? IsoPalette.UiTextLight, TextAlignmentOptions.Center);
                StretchFull(tmp.rectTransform, 10f, 4f);
                tmp.characterSpacing = 1.5f;
            }

            return btn;
        }

        private UnityEngine.UI.Slider CreateAudioSliderRow(string name, Transform parent, string title, Vector2 pos, System.Action<float> onChanged)
        {
            var row = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            row.anchoredPosition = pos;
            row.sizeDelta = new Vector2(400f, 36f);

            var lbl = CreateTmp("Label", row, title, 20, FontStyles.Bold, IsoPalette.UiTextMuted, TextAlignmentOptions.MidlineLeft);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(0.30f, 1f);
            lbl.rectTransform.offsetMin = Vector2.zero;
            lbl.rectTransform.offsetMax = Vector2.zero;

            var sliderGo = new GameObject("Slider");
            var sliderRt = sliderGo.AddComponent<RectTransform>();
            sliderRt.SetParent(row, false);
            sliderRt.anchorMin = new Vector2(0.32f, 0.5f);
            sliderRt.anchorMax = new Vector2(1f, 0.5f);
            sliderRt.sizeDelta = new Vector2(0f, 26f);

            var bg = CreateUiImage("Background", sliderRt, _pillSprite, IsoPalette.UiDarkSlateDeep);
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            StretchFull(bg.rectTransform, 0f, 6f);
            bg.raycastTarget = false;

            var fillArea = CreateRect("FillArea", sliderRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
            fillArea.offsetMin = new Vector2(4f, 6f);
            fillArea.offsetMax = new Vector2(-4f, -6f);

            var fill = CreateUiImage("Fill", fillArea, _pillSprite, IsoPalette.CircuitIdle);
            fill.type = UnityEngine.UI.Image.Type.Sliced;
            StretchFull(fill.rectTransform, 0f, 0f);
            fill.raycastTarget = false;

            var handleArea = CreateRect("HandleArea", sliderRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
            handleArea.offsetMin = new Vector2(10f, 0f);
            handleArea.offsetMax = new Vector2(-10f, 0f);

            var handle = CreateUiImage("Handle", handleArea, _circleSprite, IsoPalette.UiTextLight);
            handle.rectTransform.sizeDelta = new Vector2(24f, 24f);
            handle.raycastTarget = true;

            var slider = sliderGo.AddComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.7f;
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));

            return slider;
        }

        private UnityEngine.UI.Image CreateFullScreenTint(string name, Color color)
        {
            var go = CreateFullScreenContainer(name, _root);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static UnityEngine.UI.Image CreateUiImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            return img;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            return rt;
        }

        private static TMP_FontAsset ResolveUiFont()
        {
            if (TMP_Settings.defaultFontAsset != null)
                return TMP_Settings.defaultFontAsset;

            Font osFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Segoe UI Semibold", "Segoe UI", "Arial", "Liberation Sans", "Helvetica" }, 64);
            if (osFont != null)
                return TMP_FontAsset.CreateFontAsset(osFont);
            return null;
        }

        private TextMeshProUGUI CreateTmp(string name, Transform parent, string text, float fontSize, FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_uiFont != null) tmp.font = _uiFont;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static void StretchFull(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
