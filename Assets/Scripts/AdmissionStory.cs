using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace VseNaSvoihMestah
{
    [DisallowMultipleComponent]
    public sealed class AdmissionStory : MonoBehaviour
    {
        private const float Width = 1600f;
        private const float Height = 900f;
        private static readonly Rect Stage = new Rect(0f, 0f, Width, Height);

        private static readonly Color Ink = new Color(0.13f, 0.095f, 0.071f);
        private static readonly Color Panel = new Color(0.16f, 0.115f, 0.085f, 0.94f);
        private static readonly Color Cream = new Color(0.98f, 0.91f, 0.75f);
        private static readonly Color Muted = new Color(0.83f, 0.74f, 0.60f);
        private static readonly Color Honey = new Color(0.92f, 0.69f, 0.39f);
        private static readonly Color ClearGreen = new Color(0.43f, 0.72f, 0.46f);
        private static readonly Color Pencil = new Color(0.31f, 0.29f, 0.26f);

        private static readonly Rect NoticeRect = new Rect(406f, 801f, 788f, 63f);

        private enum Phase
        {
            Intro,
            PaintWorks,
            MomRoom,
            MomAnalysis,
            Argument,
            MomSees,
            Submit,
            End
        }

        private enum Character
        {
            Nadya,
            Mom
        }

        private enum GateType
        {
            None,
            Portrait,
            PushSheet
        }

        private enum DialogueNext
        {
            None,
            Custom,
            IntroFinished,
            PaintFinished,
            ProgramsFinished,
            ArgumentRemarkZero,
            ArgumentOpeningFinished,
            ArgumentNadyaFirst,
            ArgumentPickedStillOne,
            ArgumentPickedStillRemark,
            ArgumentPickedStillTwo,
            ArgumentPickedStillNadya,
            ArgumentPickedStreetOne,
            ArgumentPickedStreetNadya,
            ArgumentPickedStreetTwo,
            ArgumentPickedStreetRemark,
            ArgumentPickedHouseOne,
            ArgumentPickedHouseRemark,
            ArgumentNadyaWeek,
            ArgumentMomSixDays,
            ArgumentMoveSheetBackSecond,
            ArgumentSecondPush,
            ArgumentNadyaWindows,
            ArgumentMomLight,
            ArgumentNadyaWindowsReply,
            ArgumentLookAtDaughter,
            ArgumentMomApples,
            ArgumentNadyaApples,
            ArgumentMomNadya,
            ArgumentThirdPush,
            ArgumentNadyaPlease,
            ArgumentMotherOpens,
            ArgumentMomDorm,
            ArgumentWithdrawRemark,
            MomSeesIntroRemark,
            MomSeesLastSketchLine,
            MomSeesCorrectionRemark,
            MomSeesMotherCalls,
            MomSeesMotherExplains,
            MomSeesNadyaAsks,
            MomSeesMotherAccepts
        }

        private enum SheetMoveCompletion
        {
            None,
            RevealWorkChoices,
            ShowPickedWorkReaction,
            ReturnForSecondPush,
            RoundTwoPushed,
            ReturnForThirdPush,
            RoundThreePushed,
            StartArgumentRemark
        }

        private enum MomSeesStep
        {
            FrontPainting,
            FlippingToBack,
            SketchBack,
            FadingBack,
            Corrections,
            FinalDialogue
        }

        private struct DialogueLine
        {
            public string Speaker;
            public string Text;
            public DialogueNext Next;

            public DialogueLine(string speaker, string text, DialogueNext next)
            {
                Speaker = speaker;
                Text = text;
                Next = next;
            }
        }

        [Header("Фон и изображения")]
        [SerializeField] private Texture2D desk;
        [SerializeField] private Texture2D momArt;
        [SerializeField] private Texture2D nadyaArt;
        [SerializeField] private Texture2D stillSketch;
        [SerializeField] private Texture2D stillColor;
        [SerializeField] private Texture2D streetSketch;
        [SerializeField] private Texture2D streetColor;
        [SerializeField] private Texture2D houseSketch;
        [SerializeField] private Texture2D houseColor;
        [SerializeField] private Font interfaceFont;

        [Header("Области портретов в исходных текстурах")]
        [SerializeField] private Rect nadyaPortraitUv = new Rect(0.34f, 0.63f, 0.30f, 0.34f);
        [SerializeField] private Rect momPortraitUv = new Rect(0.34f, 0.63f, 0.30f, 0.34f);

        [Header("Hotspot-области на столе")]
        [SerializeField] private Rect brushJar = new Rect(300f, 215f, 190f, 300f);
        [SerializeField] private Rect palette = new Rect(1095f, 470f, 290f, 105f);
        [SerializeField] private Rect folder = new Rect(1235f, 395f, 365f, 280f);
        [SerializeField] private Rect canvas = new Rect(430f, 120f, 740f, 555f);

        [Header("Рамка диалога")]
        [SerializeField] private Texture2D dialogueFrame;
        [SerializeField] private Rect frameSourcePx = new Rect(47f, 46f, 1868f, 741f);
        [SerializeField] private float frameCornerPx = 150f;
        [SerializeField] private float frameCornerScale = 0.30f;
        [SerializeField] private Rect dialoguePanelRect = new Rect(50f, 655f, 1500f, 225f);

        [Header("Контуры интерактивных объектов")]
        [SerializeField] private Texture2D brushJarArt;
        [SerializeField] private Texture2D paletteArt;
        [SerializeField] private Texture2D folderClosedArt;
        [SerializeField] private Rect folderDrawRect = new Rect(1240f, 420f, 340f, 255f);
        [SerializeField] private Color outlineColor = new Color(0.92f, 0.69f, 0.39f, 1f);
        [SerializeField] private int outlinePx = 4;

        [Header("Переходы и отладка")]
        [SerializeField] private string returnSceneName = string.Empty;
        [SerializeField] private bool devShortcuts = true;

        public static int ChosenArgument;
        public static int PickedWork = 2;
        public static bool Completed;

        private Phase phase = Phase.Intro;
        private Character activeCharacter = Character.Nadya;
        private Character portraitGateTarget = Character.Nadya;
        private GateType gateType;

        private bool phaseTransitioning;
        private float fade = 1f;
        private const float FadeDuration = 0.44f;

        private DialogueLine currentDialogue;
        private bool dialogueVisible;
        private bool gateActive;
        private string gateHint = string.Empty;

        private string notice = string.Empty;
        private float noticeTimer;

        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle smallStyle;
        private GUIStyle buttonStyle;
        private GUIStyle centeredSmallStyle;
        private GUIStyle remarkStyle;
        private GUIStyle speakerStyle;
        private GUIStyle dialogueHintStyle;
        private GUIStyle sheetTitleStyle;
        private GUIStyle sheetHeaderStyle;
        private GUIStyle sheetRowStyle;
        private GUIStyle sheetCellStyle;
        private GUIStyle sheetScribbleStyle;
        private Font cachedFont;

        // Painting phase.
        private bool brushTaken;
        private bool paintLoaded;
        private int workIndex;
        private int placedCount;
        private const int PaintWidth = 480, PaintHeight = 360;
        private const float PaintGoal = .82f;
        private Texture2D painted;
        private readonly Color32[] strokes = new Color32[PaintWidth * PaintHeight];
        private Vector2? previousDab;
        private int covered;
        private bool paintDirty;
        private bool WorkReady => covered >= strokes.Length * PaintGoal;
        private bool workReadyNoticeShown;
        private bool draggingWork;
        private bool placingWork;
        private float placementProgress;
        private Rect placementStartRect;
        private Rect placementCurrentRect;
        private bool paintGateWaiting;

        // Phase 2: program comparison.
        private static readonly string[] ProgramNames =
        {
            "Графический дизайн",
            "Экономика",
            "Прикладная информатика"
        };

        private static readonly string[,] ProgramFacts =
        {
            {
                "Места в общежитии нужно уточнить",
                "Ноутбук, планшет и программы нужно заложить отдельно",
                "Проекты с партнёрами мастерской"
            },
            {
                "В карточке указан порядок получения комнаты",
                "Уже есть список расходов на первый месяц",
                "Опубликован список мест для практики"
            },
            {
                "Есть общежитие",
                "Стоимость проживания указана",
                "Места для практики станут известны позже"
            }
        };

        private static readonly bool[,] ProgramFactsClear =
        {
            { false, false, true },
            { true, true, true },
            { true, true, false }
        };

        private static readonly Rect[] ProgramCardRects =
        {
            new Rect(40f, 190f, 350f, 105f),
            new Rect(40f, 315f, 350f, 105f),
            new Rect(40f, 440f, 350f, 105f)
        };

        private readonly bool[] programAttached = new bool[3];
        private int attachedProgramCount;
        private int selectedProgram = -1;
        private bool showArgumentChoices;
        private bool programsDialogueShown;

        private static readonly Rect DetailPanelRect = new Rect(410f, 190f, 380f, 515f);
        private static readonly Rect ProgramSheetRect = new Rect(815f, 158f, 750f, 405f);
        private static readonly Rect AttachButtonRect = new Rect(455f, 640f, 290f, 54f);
        private static readonly Rect[] ArgumentButtonRects =
        {
            new Rect(410f, 700f, 240f, 84f),
            new Rect(680f, 700f, 240f, 84f),
            new Rect(950f, 700f, 240f, 84f)
        };

        // Phase 3: movable sheet and action gates.
        private static readonly Rect SheetOverRect = new Rect(335f, 105f, 930f, 585f);
        private static readonly Rect SheetAsideRect = new Rect(40f, 190f, 380f, 470f);
        private Rect sheetRect;
        private Rect sheetMoveFrom;
        private Rect sheetMoveTo;
        private bool sheetMoving;
        private float sheetMoveProgress;
        private float sheetShakeTimer;
        private SheetMoveCompletion sheetMoveCompletion;
        private bool nadyaWithdrawn;
        private bool workSelectionVisible;
        private bool animatingPickedWork;
        private float pickedWorkAnimation;
        private Rect pickedWorkStartRect;
        private float otherWorkCardsAlpha = 1f;
        private static readonly Rect[] WorkChoiceCardRects =
        {
            new Rect(100f, 265f, 360f, 270f),
            new Rect(620f, 265f, 360f, 270f),
            new Rect(1140f, 265f, 360f, 270f)
        };
        private static readonly float[] WorkChoiceAngles = { -3f, 1.5f, 3f };

        // Phase 4: mother studies the selected painting and the sketches.
        private MomSeesStep momSeesStep;
        private Rect houseCurrentRect;
        private float houseZoomProgress;
        private bool zoomingHouse;
        private bool frontReadyForFlip;
        private bool flippingPainting;
        private float flipProgress;
        private float sketchBackAlpha = 1f;
        private readonly bool[] sketchMarked = new bool[4];
        private int sketchCount;
        private static readonly Rect SketchBackRect = new Rect(250f, 38f, 1100f, 824f);
        private static readonly Rect[] SketchCardRects =
        {
            new Rect(385f, 210f, 330f, 200f),
            new Rect(785f, 210f, 330f, 200f),
            new Rect(385f, 465f, 330f, 200f),
            new Rect(785f, 465f, 330f, 200f)
        };
        private static readonly Rect MomSeesSheetRect = new Rect(300f, 145f, 1000f, 590f);
        private const float SheetLocalWidth = 760f;
        private const float SheetLocalHeight = 540f;
        private const float SheetAngle = -2f;
        private readonly bool[] designCellsResolved = new bool[2];
        private bool correctionRemarkStarted;
        private bool momSeesNadyaGate;

        // Submission and ending.
        private bool folderTaken;
        private static readonly Rect SubmitCardRect = new Rect(515f, 255f, 570f, 365f);
        private static readonly Rect SubmitButtonRect = new Rect(665f, 505f, 270f, 66f);
        private static readonly Rect EndCardRect = new Rect(350f, 270f, 900f, 360f);
        private static readonly Rect EndButtonRect = new Rect(640f, 505f, 320f, 70f);

        private Vector2 pointerPosition = new Vector2(-1000f, -1000f);
        private float bobTime;
        private bool hoverBrushJar;
        private bool hoverPalette;
        private bool hoverFolder;
        private bool hoverNadya;
        private bool hoverMom;
        private bool hoverSheet;
        private readonly bool[] designCellHover = new bool[2];
        private readonly bool[] workChoiceHover = new bool[3];
        private float folderLiftProgress;
        private bool folderLiftAnimating;
        private bool returningPickedWork;
        private float returnPickedWorkProgress;
        private Rect returnPickedWorkStartRect;
        private Rect returnPickedWorkCurrentRect;
        private readonly Dictionary<Texture2D, Texture2D> outlineCache = new Dictionary<Texture2D, Texture2D>();
        private readonly HashSet<Texture2D> unreadableTextureWarnings = new HashSet<Texture2D>();

        private static float ScreenScale()
        {
            return Mathf.Max(0.001f, Mathf.Min(Screen.width / Width, Screen.height / Height));
        }

        private static Vector2 ScreenOrigin(float s)
        {
            return new Vector2((Screen.width - Width * s) / 2f, (Screen.height - Height * s) / 2f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ChosenArgument = 0;
            PickedWork = 2;
            Completed = false;
        }

        private void Awake()
        {
            StoryMusic.SetScene(true);
            if (Camera.main == null && GetComponentInChildren<Camera>(true) == null)
            {
                GameObject cameraObject = new GameObject("AdmissionStory Camera");
                cameraObject.transform.SetParent(transform, false);
                cameraObject.transform.localPosition = new Vector3(0f, 0f, -10f);

                Camera storyCamera = cameraObject.AddComponent<Camera>();
                storyCamera.clearFlags = CameraClearFlags.SolidColor;
                storyCamera.backgroundColor = new Color(0.10f, 0.07f, 0.05f);
                storyCamera.orthographic = true;
                storyCamera.cullingMask = 0;
                cameraObject.AddComponent<AudioListener>();
            }

            phase = Phase.Intro;
            activeCharacter = Character.Nadya;
            StartDialogue("Надя", "Помню, как доделывала последнюю работу.", DialogueNext.IntroFinished);
        }

        private IEnumerator Start()
        {
            yield return FadeTo(0f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateNotice(dt);
            UpdateMotion(dt);
            bobTime += dt;

            bool click = ClickPressed();
            bool held = MouseHeld();
            bool released = MouseReleased();
            bool confirm = ConfirmPressed();
            Vector2 pointer = Pointer();
            pointerPosition = pointer;
            RefreshHoverStates(pointer);
            UpdateOutlineCache();

            if (devShortcuts && DevSkipPressed() && !phaseTransitioning && fade <= 0.01f)
            {
                DevSkipCurrentPhase();
                return;
            }

            if (phaseTransitioning || fade > 0.01f)
                return;

            if (dialogueVisible)
            {
                if (confirm || (click && GetDialogueButtonRect().Contains(pointer)))
                    AdvanceDialogue();
                return;
            }

            if (gateActive)
            {
                UpdateGate(pointer, click);
                return;
            }

            switch (phase)
            {
                case Phase.PaintWorks:
                    UpdatePaint(pointer, click, held, released);
                    break;
                case Phase.MomRoom:
                    UpdateMomRoom(pointer, click);
                    break;
                case Phase.MomAnalysis:
                    UpdateMom(pointer, click);
                    break;
                case Phase.Argument:
                    UpdateArgument(pointer, click);
                    break;
                case Phase.MomSees:
                    UpdateMomSees(pointer, click);
                    break;
                case Phase.Submit:
                    UpdateSubmit(pointer, click);
                    break;
                case Phase.End:
                    UpdateEnd(pointer, click);
                    break;
            }
        }

        private void UpdateNotice(float dt)
        {
            if (noticeTimer > 0f)
            {
                noticeTimer = Mathf.Max(0f, noticeTimer - dt);
                if (noticeTimer <= 0f)
                    notice = string.Empty;
            }
        }

        private void UpdateMotion(float dt)
        {
            if (phaseTransitioning)
                return;

            if (phase == Phase.PaintWorks && !placingWork)
            {
                if (WorkReady && !workReadyNoticeShown)
                {
                    workReadyNoticeShown = true;
                    SetNotice("Работа готова. Положи её в папку.");
                }
            }

            if (placingWork)
            {
                placementProgress = Mathf.Clamp01(placementProgress + dt / 0.5f);
                placementCurrentRect = LerpRect(placementStartRect, GetFolderInsertRect(workIndex), EaseInOut(placementProgress));
                if (placementProgress >= 1f)
                    FinishPlacement();
            }

            if (sheetMoving)
            {
                sheetMoveProgress = Mathf.Clamp01(sheetMoveProgress + dt / 0.35f);
                sheetRect = LerpRect(sheetMoveFrom, sheetMoveTo, EaseInOut(sheetMoveProgress));
                if (sheetShakeTimer > 0f)
                    sheetShakeTimer = Mathf.Max(0f, sheetShakeTimer - dt);

                if (sheetMoveProgress >= 1f)
                {
                    sheetMoving = false;
                    CompleteSheetMove();
                }
            }

            if (animatingPickedWork)
            {
                pickedWorkAnimation = Mathf.Clamp01(pickedWorkAnimation + dt / 0.4f);
                otherWorkCardsAlpha = 1f - EaseInOut(pickedWorkAnimation);
                if (pickedWorkAnimation >= 1f)
                {
                    animatingPickedWork = false;
                    workSelectionVisible = false;
                    otherWorkCardsAlpha = 0f;
                    StartSheetMove(false, SheetMoveCompletion.ShowPickedWorkReaction);
                }
            }

            if (folderLiftAnimating)
            {
                folderLiftProgress = Mathf.Clamp01(folderLiftProgress + dt / 0.5f);
                if (folderLiftProgress >= 1f)
                    folderLiftAnimating = false;
            }

            if (returningPickedWork && phase == Phase.MomSees)
            {
                returnPickedWorkProgress = Mathf.Clamp01(returnPickedWorkProgress + dt / 0.5f);
                returnPickedWorkCurrentRect = LerpRect(returnPickedWorkStartRect, GetFolderInsertRect(PickedWork), EaseInOut(returnPickedWorkProgress));
                if (returnPickedWorkProgress >= 1f)
                {
                    returningPickedWork = false;
                    TransitionTo(Phase.Submit);
                }
            }

            if (phase == Phase.MomSees)
            {
                if (zoomingHouse)
                {
                    houseZoomProgress = Mathf.Clamp01(houseZoomProgress + dt / 0.6f);
                    houseCurrentRect = LerpRect(canvas, new Rect(250f, 37.5f, 1100f, 825f), EaseInOut(houseZoomProgress));
                    if (houseZoomProgress >= 1f)
                        zoomingHouse = false;
                }

                if (flippingPainting)
                {
                    flipProgress = Mathf.Clamp01(flipProgress + dt / 0.5f);
                    if (flipProgress >= 1f)
                    {
                        flippingPainting = false;
                        sketchBackAlpha = 1f;
                        momSeesStep = MomSeesStep.SketchBack;
                        SetNotice(string.Empty);
                    }
                }

                if (momSeesStep == MomSeesStep.FadingBack)
                {
                    sketchBackAlpha = Mathf.MoveTowards(sketchBackAlpha, 0f, dt / 0.35f);
                    if (sketchBackAlpha <= 0f)
                    {
                        momSeesStep = MomSeesStep.Corrections;
                        SetNotice(string.Empty);
                    }
                }
            }
        }

        private void UpdatePaint(Vector2 pointer, bool click, bool held, bool released)
        {
            if (placingWork)
                return;

            // The jar and palette overlap the canvas edges. Once loaded, the brush owns the sheet.
            bool onSheet = paintLoaded && canvas.Contains(pointer);
            if (click && !onSheet && HitBrushJar(pointer))
            {
                if (!brushTaken)
                {
                    brushTaken = true;
                    SetNotice("Кисть у тебя. Теперь набери краску.");
                }
                else
                {
                    SetNotice("Кисть уже у тебя.");
                }
                return;
            }

            if (click && !onSheet && HitPalette(pointer))
            {
                if (!brushTaken)
                    SetNotice("Сначала возьми кисть");
                else
                {
                    paintLoaded = true;
                    SetNotice("Краска набрана. Можно закрашивать холст.");
                }
                return;
            }

            if (!WorkReady)
            {
                if (!canvas.Contains(pointer) || (!click && !held))
                {
                    previousDab = null;
                    return;
                }
                if (!brushTaken || !paintLoaded)
                {
                    if (click) SetNotice(brushTaken ? "Сначала набери краску" : "Сначала возьми кисть");
                    return;
                }
                if (click) previousDab = null;
                PaintStroke(pointer);
            }
            else
            {
                if (click && canvas.Contains(pointer))
                {
                    draggingWork = true;
                    return;
                }

                if (click && HitFolder(pointer))
                {
                    BeginPlaceWork();
                    return;
                }

                if (released && draggingWork)
                {
                    draggingWork = false;
                    if (HitFolder(pointer))
                    {
                        BeginPlaceWork();
                        return;
                    }
                }
            }

            if (draggingWork && released)
                draggingWork = false;
        }

        private void PaintStroke(Vector2 pointer)
        {
            Vector2 point = new Vector2((pointer.x - canvas.x) * PaintWidth / canvas.width,
                (canvas.yMax - pointer.y) * PaintHeight / canvas.height);
            Vector2 start = previousDab ?? point;
            int samples = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, point) / 9f));
            for (int i = 1; i <= samples; i++)
            {
                Vector2 c = Vector2.Lerp(start, point, (float)i / samples);
                for (int y = Mathf.Max(0, (int)c.y - 29); y <= Mathf.Min(PaintHeight - 1, (int)c.y + 29); y++)
                    for (int x = Mathf.Max(0, (int)c.x - 35); x <= Mathf.Min(PaintWidth - 1, (int)c.x + 35); x++)
                    {
                        int n = y * PaintWidth + x;
                        float dx = (x - c.x) / 35f, dy = (y - c.y) / 29f;
                        float d = dx * dx + dy * dy;
                        byte a = (byte)(255 * Mathf.Clamp01((1 - d) * 2.8f));
                        if (a <= strokes[n].a) continue;
                        if (strokes[n].a < 128 && a >= 128) covered++;
                        strokes[n].a = a;
                        paintDirty = true;
                    }
            }
            previousDab = point;
        }

        private void BeginPlaceWork()
        {
            if (!WorkReady || placingWork)
                return;

            draggingWork = false;
            placingWork = true;
            placementProgress = 0f;
            placementStartRect = canvas;
            placementCurrentRect = canvas;
        }

        private void FinishPlacement()
        {
            placingWork = false;
            placedCount = Mathf.Clamp(placedCount + 1, 0, 3);

            if (placedCount >= 3)
            {
                StartDialogue("Надя", "Это последняя. Теперь пусть мама посмотрит.", DialogueNext.PaintFinished);
                return;
            }

            workIndex = placedCount;
            ResetCurrentWork();
            SetNotice("Работа помещена в портфолио.");
        }

        private void ResetCurrentWork()
        {
            previousDab = null;
            covered = 0;
            workReadyNoticeShown = draggingWork = false;
            Texture2D source = GetColorTexture(workIndex);
            if (painted == null)
                painted = new Texture2D(PaintWidth, PaintHeight, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < PaintHeight; y++)
                for (int x = 0; x < PaintWidth; x++)
                {
                    Color32 color = source.GetPixelBilinear((x + .5f) / PaintWidth, (y + .5f) / PaintHeight);
                    color.a = 0;
                    strokes[y * PaintWidth + x] = color;
                }
            paintDirty = true;
        }

        private void UpdateMom(Vector2 pointer, bool click)
        {
            if (showArgumentChoices)
            {
                for (int i = 0; i < ArgumentButtonRects.Length; i++)
                {
                    if (click && ArgumentButtonRects[i].Contains(pointer))
                    {
                        ChosenArgument = i;
                        if (phase == Phase.MomRoom)
                            OnMomRoomArgumentChosen();
                        else
                            TransitionTo(Phase.Argument);
                        return;
                    }
                }
                return;
            }

            if (selectedProgram >= 0)
            {
                if (click && AttachButtonRect.Contains(pointer))
                {
                    if (!programAttached[selectedProgram])
                    {
                        programAttached[selectedProgram] = true;
                        attachedProgramCount = Mathf.Clamp(attachedProgramCount + 1, 0, 3);
                        SetNotice("Сведения добавлены на лист.");
                    }
                    selectedProgram = -1;

                    if (attachedProgramCount == 3 && !programsDialogueShown)
                    {
                        programsDialogueShown = true;
                        if (phase == Phase.MomRoom)
                            OnMomRoomProgramsCompleted();
                        else
                            StartDialogue("Мама", "Экономика закрывает все три вопроса.", DialogueNext.ProgramsFinished);
                    }
                    return;
                }
                return;
            }

            for (int i = 0; i < ProgramCardRects.Length; i++)
            {
                if (click && ProgramCardRects[i].Contains(pointer))
                {
                    selectedProgram = i;
                    return;
                }
            }
        }

        private void UpdateArgument(Vector2 pointer, bool click)
        {
            if (workSelectionVisible && !animatingPickedWork)
            {
                for (int i = 0; i < WorkChoiceCardRects.Length; i++)
                {
                    Rect hitRect = GetWorkChoiceHitRect(i);
                    if (click && hitRect.Contains(pointer))
                    {
                        PickedWork = i;
                        pickedWorkStartRect = GetWorkChoiceImageRect(i, hitRect.Contains(pointer));
                        pickedWorkAnimation = 0f;
                        otherWorkCardsAlpha = 1f;
                        animatingPickedWork = true;
                        workSelectionVisible = false;
                        SetNotice(string.Empty);
                        return;
                    }
                }
            }

            if (gateType == GateType.PushSheet && click && IsPointerOnSheet(pointer, GetVisibleSheetRect(), SheetAngle) && !sheetMoving)
            {
                sheetShakeTimer = 0.22f;
                StartSheetMove(true, sheetMoveCompletion);
            }
        }

        private void UpdateGate(Vector2 pointer, bool click)
        {
            if (!click)
                return;

            if (gateType == GateType.Portrait)
            {
                if (HitPortrait(portraitGateTarget, pointer))
                    HandlePortraitGate();
            }
            else if (gateType == GateType.PushSheet && phase == Phase.Argument)
            {
                UpdateArgument(pointer, click);
            }
        }

        private void HandlePortraitGate()
        {
            gateActive = false;
            gateType = GateType.None;
            gateHint = string.Empty;

            if (phase == Phase.PaintWorks && portraitGateTarget == Character.Mom && paintGateWaiting)
            {
                paintGateWaiting = false;
                TransitionTo(Phase.MomRoom);
                return;
            }

            if (phase == Phase.Argument && portraitGateTarget == Character.Mom)
            {
                nadyaWithdrawn = true;
                TransitionTo(Phase.MomSees);
                return;
            }

            if (phase == Phase.MomSees && portraitGateTarget == Character.Nadya && momSeesNadyaGate)
            {
                momSeesNadyaGate = false;
                activeCharacter = Character.Mom;
                momSeesStep = MomSeesStep.FinalDialogue;
                StartDialogue("Мама", "Надь. Иди сюда.", DialogueNext.MomSeesMotherCalls);
            }
        }

        private void UpdateMomSees(Vector2 pointer, bool click)
        {
            if (momSeesStep == MomSeesStep.FrontPainting && frontReadyForFlip && !zoomingHouse && click && FlipButtonRect.Contains(pointer))
            {
                flippingPainting = true;
                flipProgress = 0f;
                frontReadyForFlip = false;
                momSeesStep = MomSeesStep.FlippingToBack;
                return;
            }

            if (momSeesStep == MomSeesStep.SketchBack && click)
            {
                for (int i = 0; i < SketchCardRects.Length; i++)
                {
                    if (SketchCardRects[i].Contains(pointer) && !sketchMarked[i])
                    {
                        sketchMarked[i] = true;
                        sketchCount++;
                        DialogueNext next = sketchCount >= 4 ? DialogueNext.MomSeesLastSketchLine : DialogueNext.None;
                        StartDialogue("Мама", GetSketchLine(i), next);
                        return;
                    }
                }
            }

            if (momSeesStep == MomSeesStep.Corrections && click)
            {
                for (int row = 0; row < 2; row++)
                {
                    if (!designCellsResolved[row] && IsPointerInSheetCell(pointer, MomSeesSheetRect, SheetAngle, row, 0))
                    {
                        designCellsResolved[row] = true;
                        SetNotice("Мама вписала уточнение.");
                        if (designCellsResolved[0] && designCellsResolved[1] && !correctionRemarkStarted)
                        {
                            correctionRemarkStarted = true;
                            StartDialogue(string.Empty, "Мама разворачивает лист к Наде. В строках про дизайн — её почерк.", DialogueNext.MomSeesCorrectionRemark);
                        }
                        return;
                    }
                }
            }
        }

        private void UpdateSubmit(Vector2 pointer, bool click)
        {
            if (!folderTaken)
            {
                if (click && HitFolder(pointer))
                {
                    folderTaken = true;
                    folderLiftProgress = 0f;
                    folderLiftAnimating = true;
                    SetNotice("Портфолио у тебя. Остался последний шаг.");
                }
                return;
            }

            if (!folderLiftAnimating && folderLiftProgress >= 1f && click && SubmitButtonRect.Contains(pointer))
                TransitionTo(Phase.End);
        }

        private void UpdateEnd(Vector2 pointer, bool click)
        {
            if (click && EndButtonRect.Contains(pointer))
                StartCoroutine(FadeAndLeave());
        }

        private static readonly Rect FlipButtonRect = new Rect(1160f, 575f, 300f, 66f);

        private void StartDialogue(string speaker, string text, DialogueNext next)
        {
            currentDialogue = new DialogueLine(speaker, text, next);
            dialogueVisible = true;
            if (!string.IsNullOrEmpty(speaker))
            {
                if (speaker == "Надя")
                    activeCharacter = Character.Nadya;
                else if (speaker == "Мама")
                    activeCharacter = Character.Mom;
            }
        }

        private void AdvanceDialogue()
        {
            dialogueVisible = false;
            DialogueNext next = currentDialogue.Next;
            currentDialogue = new DialogueLine(string.Empty, string.Empty, DialogueNext.None);

            switch (next)
            {
                case DialogueNext.IntroFinished:
                    TransitionTo(Phase.PaintWorks);
                    break;

                case DialogueNext.PaintFinished:
                    TransitionTo(Phase.MomRoom);
                    break;

                case DialogueNext.Custom:
                    AdvanceMomRoomDialogue();
                    break;

                case DialogueNext.ProgramsFinished:
                    showArgumentChoices = true;
                    SetNotice("Выбери, с какого аргумента мама начнёт разговор.");
                    break;

                case DialogueNext.ArgumentRemarkZero:
                    StartDialogue("Мама", GetArgumentOpeningLine(), DialogueNext.ArgumentOpeningFinished);
                    break;

                case DialogueNext.ArgumentOpeningFinished:
                    StartDialogue("Надя", "Мам, посмотри хотя бы одну.", DialogueNext.ArgumentNadyaFirst);
                    break;

                case DialogueNext.ArgumentNadyaFirst:
                    BeginPushSheetGate("Нажми на лист, чтобы Надя его отодвинула.", SheetMoveCompletion.RevealWorkChoices);
                    break;

                case DialogueNext.ArgumentPickedStillOne:
                    StartDialogue(string.Empty, "Мама на секунду задерживает взгляд, потом возвращается к листу.", DialogueNext.ArgumentPickedStillRemark);
                    break;

                case DialogueNext.ArgumentPickedStillRemark:
                    StartDialogue("Мама", "Только это же яблоки, Надь. Яблоки в банк не отнесёшь.", DialogueNext.ArgumentPickedStillTwo);
                    break;

                case DialogueNext.ArgumentPickedStillTwo:
                    StartDialogue("Надя", "Это не про яблоки.", DialogueNext.ArgumentPickedStillNadya);
                    break;

                case DialogueNext.ArgumentPickedStillNadya:
                    StartDialogue("Мама", "Надь, дай досчитаю. У меня три колонки.", DialogueNext.ArgumentNadyaWeek);
                    break;

                case DialogueNext.ArgumentPickedStreetOne:
                    StartDialogue("Надя", "Почти. Я по памяти.", DialogueNext.ArgumentPickedStreetNadya);
                    break;

                case DialogueNext.ArgumentPickedStreetNadya:
                    StartDialogue("Мама", "Узнаю. Там булочная была.", DialogueNext.ArgumentPickedStreetTwo);
                    break;

                case DialogueNext.ArgumentPickedStreetTwo:
                    StartDialogue(string.Empty, "Мама улыбается. Лист в руках снова становится важнее.", DialogueNext.ArgumentPickedStreetRemark);
                    break;

                case DialogueNext.ArgumentPickedStreetRemark:
                    StartDialogue("Мама", "Надь, дай досчитаю. У меня три колонки.", DialogueNext.ArgumentNadyaWeek);
                    break;

                case DialogueNext.ArgumentPickedHouseOne:
                    StartDialogue(string.Empty, "Мама отводит взгляд к листу, как будто поймала себя.", DialogueNext.ArgumentPickedHouseRemark);
                    break;

                case DialogueNext.ArgumentPickedHouseRemark:
                    StartDialogue("Мама", "Надь, дай досчитаю. У меня три колонки.", DialogueNext.ArgumentNadyaWeek);
                    break;

                case DialogueNext.ArgumentNadyaWeek:
                    StartDialogue("Надя", "Ты их неделю считаешь.", DialogueNext.ArgumentMomSixDays);
                    break;

                case DialogueNext.ArgumentMomSixDays:
                    StartDialogue("Мама", "Шесть дней.", DialogueNext.ArgumentMoveSheetBackSecond);
                    break;

                case DialogueNext.ArgumentMoveSheetBackSecond:
                    StartSheetMove(false, SheetMoveCompletion.ReturnForSecondPush);
                    break;

                case DialogueNext.ArgumentSecondPush:
                    BeginPushSheetGate("Нажми на лист, чтобы Надя его отодвинула.", SheetMoveCompletion.RoundTwoPushed);
                    break;

                case DialogueNext.ArgumentNadyaWindows:
                    StartDialogue("Мама", "Видела свет под дверью. Я думала, ты уроки.", DialogueNext.ArgumentMomLight);
                    break;

                case DialogueNext.ArgumentMomLight:
                    StartDialogue("Надя", PickedWork == 0 ? "Яблоки к утру уже сморщились." : PickedWork == 1 ? "Я боялась забыть нашу улицу." : "Это были окна.", DialogueNext.ArgumentNadyaWindowsReply);
                    break;

                case DialogueNext.ArgumentNadyaWindowsReply:
                    StartDialogue(string.Empty, "Мама смотрит на лист, потом на дочь.", DialogueNext.ArgumentLookAtDaughter);
                    break;

                case DialogueNext.ArgumentLookAtDaughter:
                    StartDialogue("Мама", ChosenArgument == 0 ? "А если общежитие не дадут? До первой пары два часа на автобусе." :
                        ChosenArgument == 1 ? "А если стипендии не будет, на что ты купишь материалы?" :
                        "А если на практику берут только с опытом? Где ты его возьмёшь?", DialogueNext.ArgumentMomApples);
                    break;

                case DialogueNext.ArgumentMomApples:
                    StartDialogue("Надя", ChosenArgument == 0 ? "Значит, буду рисовать пассажиров." :
                        ChosenArgument == 1 ? "Я уже рисую открытки на заказ. Две продала." :
                        "В булочной попросили нарисовать вывеску. По-моему, это уже практика.", DialogueNext.ArgumentNadyaApples);
                    break;

                case DialogueNext.ArgumentNadyaApples:
                    StartDialogue("Мама", "Надь.", DialogueNext.ArgumentMomNadya);
                    break;

                case DialogueNext.ArgumentMomNadya:
                    StartSheetMove(false, SheetMoveCompletion.ReturnForThirdPush);
                    break;

                case DialogueNext.ArgumentThirdPush:
                    BeginPushSheetGate("Нажми на лист, чтобы Надя его отодвинула.", SheetMoveCompletion.RoundThreePushed);
                    break;

                case DialogueNext.ArgumentNadyaPlease:
                    StartDialogue(string.Empty, "Мама открывает рот.", DialogueNext.ArgumentMotherOpens);
                    break;

                case DialogueNext.ArgumentMotherOpens:
                    StartDialogue("Мама", ChosenArgument == 0 ? "Там ещё общежитие..." : ChosenArgument == 1 ? "А планшет..." : "А после выпуска...", DialogueNext.ArgumentMomDorm);
                    break;

                case DialogueNext.ArgumentMomDorm:
                    StartDialogue(string.Empty, "Надя отходит от стола. Мама остаётся с картиной.", DialogueNext.ArgumentWithdrawRemark);
                    break;

                case DialogueNext.ArgumentWithdrawRemark:
                    nadyaWithdrawn = true;
                    activeCharacter = Character.Mom;
                    BeginPortraitGate(Character.Mom, "Нажми на портрет мамы");
                    break;

                case DialogueNext.MomSeesIntroRemark:
                    frontReadyForFlip = true;
                    break;

                case DialogueNext.MomSeesLastSketchLine:
                    momSeesStep = MomSeesStep.FadingBack;
                    sketchBackAlpha = 1f;
                    break;

                case DialogueNext.MomSeesCorrectionRemark:
                    nadyaWithdrawn = false;
                    BeginPortraitGate(Character.Nadya, "Нажми на портрет Нади");
                    momSeesNadyaGate = true;
                    activeCharacter = Character.Nadya;
                    break;

                case DialogueNext.MomSeesMotherCalls:
                    StartDialogue("Мама", ChosenArgument == 0 ? "Завтра узнаем насчёт комнаты. Давай я с тобой съезжу?" :
                        ChosenArgument == 1 ? "Покажешь мне те открытки? А про планшеты в мастерской завтра вместе спросим." :
                        "Принеси эскизы вывески. Я с хозяйкой булочной знакома, сходим вместе.", DialogueNext.MomSeesMotherExplains);
                    break;

                case DialogueNext.MomSeesMotherExplains:
                    StartDialogue("Надя", "То есть можно?", DialogueNext.MomSeesNadyaAsks);
                    break;

                case DialogueNext.MomSeesNadyaAsks:
                    StartDialogue("Мама", "Подавай. Только папку не забудь.", DialogueNext.MomSeesMotherAccepts);
                    break;

                case DialogueNext.MomSeesMotherAccepts:
                    returningPickedWork = true;
                    returnPickedWorkProgress = 0f;
                    returnPickedWorkStartRect = new Rect(250f, 37.5f, 1100f, 825f);
                    returnPickedWorkCurrentRect = returnPickedWorkStartRect;
                    break;
            }
        }

        private void BeginPortraitGate(Character character, string hint)
        {
            portraitGateTarget = character;
            gateType = GateType.Portrait;
            gateActive = true;
            gateHint = hint;
            SetNotice(hint);
        }

        private void BeginPushSheetGate(string hint, SheetMoveCompletion completion)
        {
            gateType = GateType.PushSheet;
            gateActive = true;
            gateHint = hint;
            sheetMoveCompletion = completion;
            SetNotice(hint);
        }

        private void StartSheetMove(bool toAside, SheetMoveCompletion completion)
        {
            if (sheetMoving)
                return;

            gateActive = false;
            gateType = GateType.None;
            gateHint = string.Empty;
            sheetMoveFrom = sheetRect;
            sheetMoveTo = toAside ? SheetAsideRect : SheetOverRect;
            sheetMoveProgress = 0f;
            sheetMoving = true;
            sheetMoveCompletion = completion;
            sheetShakeTimer = toAside ? 0.22f : 0f;
        }

        private void CompleteSheetMove()
        {
            SheetMoveCompletion completion = sheetMoveCompletion;
            sheetMoveCompletion = SheetMoveCompletion.None;

            switch (completion)
            {
                case SheetMoveCompletion.RevealWorkChoices:
                    workSelectionVisible = true;
                    SetNotice("Выбери работу, которую покажешь маме");
                    break;

                case SheetMoveCompletion.ShowPickedWorkReaction:
                    StartPickedWorkReaction();
                    break;

                case SheetMoveCompletion.ReturnForSecondPush:
                    StartDialogue(string.Empty, "Мама двигает лист обратно. Картина снова под бумагами.", DialogueNext.ArgumentSecondPush);
                    break;

                case SheetMoveCompletion.RoundTwoPushed:
                    StartDialogue("Надя", PickedWork == 0 ? "Я до четырёх утра пыталась поймать блик на кувшине." :
                        PickedWork == 1 ? "Я в четыре утра этот фонарь перерисовывала. Ты хоть раз смотрела?" :
                        "Ты хоть раз её видела? Я в четыре утра окна переделывала.", DialogueNext.ArgumentNadyaWindows);
                    break;

                case SheetMoveCompletion.ReturnForThirdPush:
                    StartDialogue(string.Empty, "Лист возвращается на место. Надя в третий раз тянется к нему.", DialogueNext.ArgumentThirdPush);
                    break;

                case SheetMoveCompletion.RoundThreePushed:
                    StartDialogue("Надя", "Я не прошу тебя быть уверенной. Мне и самой страшно. Просто... скажи один раз, что у меня может получиться.", DialogueNext.ArgumentNadyaPlease);
                    break;

                case SheetMoveCompletion.StartArgumentRemark:
                    StartDialogue(string.Empty, "Мама кладёт свой лист на середину стола — прямо поверх картины.", DialogueNext.ArgumentRemarkZero);
                    break;
            }
        }

        private void StartPickedWorkReaction()
        {
            switch (Mathf.Clamp(PickedWork, 0, 2))
            {
                case 0:
                    StartDialogue("Мама", "Красиво. Кувшин как настоящий.", DialogueNext.ArgumentPickedStillOne);
                    break;
                case 1:
                    StartDialogue("Мама", "А это не наша улица? С фонарём.", DialogueNext.ArgumentPickedStreetOne);
                    break;
                default:
                    StartDialogue("Мама", "Хороший дом. Тёплый.", DialogueNext.ArgumentPickedHouseOne);
                    break;
            }
        }

        private Rect GetWorkChoiceHitRect(int index)
        {
            Rect rect = WorkChoiceCardRects[index];
            rect.y -= 10f;
            rect.height += 48f;
            return rect;
        }

        private Rect GetWorkChoiceImageRect(int index, bool hovered)
        {
            Rect rect = WorkChoiceCardRects[index];
            if (hovered)
                rect.y -= 10f;
            return rect;
        }

        private Rect GetDialogueButtonRect()
        {
            return new Rect(dialoguePanelRect.xMax - 310f, dialoguePanelRect.yMax - 92f, 230f, 52f);
        }

        private void SetNotice(string message)
        {
            notice = message;
            noticeTimer = string.IsNullOrEmpty(message) ? 0f : 3.2f;
        }

        private void TransitionTo(Phase next)
        {
            if (phaseTransitioning || phase == next)
                return;
            StartCoroutine(ChangePhaseRoutine(next));
        }

        private IEnumerator ChangePhaseRoutine(Phase next)
        {
            phaseTransitioning = true;
            yield return FadeTo(1f);
            ConfigurePhase(next);
            yield return FadeTo(0f);
            phaseTransitioning = false;
        }

        private void ConfigurePhase(Phase next)
        {
            phase = next;
            dialogueVisible = false;
            currentDialogue = new DialogueLine(string.Empty, string.Empty, DialogueNext.None);
            gateActive = false;
            gateType = GateType.None;
            gateHint = string.Empty;
            placingWork = false;
            draggingWork = false;
            sheetMoving = false;
            sheetMoveCompletion = SheetMoveCompletion.None;
            workSelectionVisible = false;
            animatingPickedWork = false;
            pickedWorkAnimation = 0f;
            otherWorkCardsAlpha = 1f;
            selectedProgram = -1;
            showArgumentChoices = false;

            switch (phase)
            {
                case Phase.PaintWorks:
                    activeCharacter = Character.Nadya;
                    workIndex = placedCount;
                    ResetCurrentWork();
                    break;

                case Phase.MomRoom:
                    EnterMomRoom();
                    break;

                case Phase.MomAnalysis:
                    activeCharacter = Character.Mom;
                    attachedProgramCount = 0;
                    programsDialogueShown = false;
                    showArgumentChoices = false;
                    for (int i = 0; i < programAttached.Length; i++)
                        programAttached[i] = false;
                    break;

                case Phase.Argument:
                    activeCharacter = Character.Mom;
                    sheetRect = SheetAsideRect;
                    sheetMoving = false;
                    nadyaWithdrawn = false;
                    StartSheetMove(false, SheetMoveCompletion.StartArgumentRemark);
                    break;

                case Phase.MomSees:
                    activeCharacter = Character.Mom;
                    nadyaWithdrawn = true;
                    momSeesStep = MomSeesStep.FrontPainting;
                    houseCurrentRect = canvas;
                    houseZoomProgress = 0f;
                    zoomingHouse = true;
                    frontReadyForFlip = false;
                    flippingPainting = false;
                    flipProgress = 0f;
                    sketchBackAlpha = 1f;
                    sketchCount = 0;
                    for (int i = 0; i < sketchMarked.Length; i++)
                        sketchMarked[i] = false;
                    designCellsResolved[0] = false;
                    designCellsResolved[1] = false;
                    correctionRemarkStarted = false;
                    momSeesNadyaGate = false;
                    StartDialogue(string.Empty, "Мама достаёт картину из-под бумаг и впервые рассматривает её целиком.", DialogueNext.MomSeesIntroRemark);
                    break;

                case Phase.Submit:
                    activeCharacter = Character.Nadya;
                    folderTaken = false;
                    folderLiftAnimating = false;
                    folderLiftProgress = 0f;
                    SetNotice("Нажми на папку, чтобы взять портфолио.");
                    break;

                case Phase.End:
                    activeCharacter = Character.Nadya;
                    Completed = true;
                    break;
            }
        }

        private string GetArgumentOpeningLine()
        {
            switch (Mathf.Clamp(ChosenArgument, 0, 2))
            {
                case 0:
                    return "Я уже выяснила, как получить комнату, если пойдёшь на экономику. А на твоём дизайне кто-нибудь вообще сказал, где ты будешь жить? Я не хочу, чтобы ты в первый месяц по углам скиталась.";
                case 1:
                    return "Я посчитала первый месяц на экономике, у меня тут всё записано. А у тебя одна программа для рисования стоит как мои сапоги. Плюс ноутбук, плюс планшет. Ты считала?";
                default:
                    return "У экономистов уже есть список, куда идти на практику. А твои художники потом кем работают? Ты хоть у кого-нибудь спрашивала?";
            }
        }

        private string GetSketchLine(int index)
        {
            if (index == 0 && PickedWork != 2)
                return PickedWork == 0 ? "Четыре утра. Один и тот же кувшин, шесть раз." : "Вот он, наш фонарь. И булочная ещё открыта.";
            if (index == 1 && PickedWork != 2)
                return PickedWork == 0 ? "Февраль. Это же моя скатерть с заплаткой." : "Февраль. Даже следы на снегу у крыльца.";
            switch (index)
            {
                case 0:
                    return "Четыре утра. Вот оно, это окно.";
                case 1:
                    return "Февраль. Здесь она переделывала крышу.";
                case 2:
                    return "Свет под дверью. А я думала, уроки.";
                default:
                    return ChosenArgument == 0 ? "Всю зиму. А я считала, сколько стоит общежитие." :
                        ChosenArgument == 1 ? "Всю зиму. А я всё про цену планшета." : "Она уже работает. А я всё спрашиваю, кем будет.";
            }
        }

        private void DevSkipCurrentPhase()
        {
            if (phase != Phase.Intro && phase != Phase.PaintWorks)
                placedCount = 3;

            switch (phase)
            {
                case Phase.Intro:
                    TransitionTo(Phase.PaintWorks);
                    break;

                case Phase.PaintWorks:
                    placedCount = 3;
                    workIndex = 2;
                    TransitionTo(Phase.MomRoom);
                    break;

                case Phase.MomRoom:
                    MomRoomDevSkip();
                    break;

                case Phase.MomAnalysis:
                    PickedWork = 2;
                    attachedProgramCount = 3;
                    for (int i = 0; i < programAttached.Length; i++)
                        programAttached[i] = true;
                    ChosenArgument = 0;
                    TransitionTo(Phase.Argument);
                    break;

                case Phase.Argument:
                    PickedWork = 2;
                    TransitionTo(Phase.MomSees);
                    break;

                case Phase.MomSees:
                    designCellsResolved[0] = true;
                    designCellsResolved[1] = true;
                    TransitionTo(Phase.Submit);
                    break;

                case Phase.Submit:
                    TransitionTo(Phase.End);
                    break;

                case Phase.End:
                    break;
            }
        }

        private IEnumerator FadeTo(float target)
        {
            float startValue = fade;
            float elapsed = 0f;
            while (elapsed < FadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / FadeDuration);
                fade = Mathf.Lerp(startValue, target, t);
                yield return null;
            }
            fade = target;
        }

        private IEnumerator FadeAndLeave()
        {
            StoryMusic.SetScene(false);
            phaseTransitioning = true;
            yield return FadeTo(1f);

            if (!string.IsNullOrEmpty(returnSceneName))
            {
                SceneManager.LoadScene(returnSceneName);
            }
            else
            {
                ResetStatics();
                Scene activeScene = SceneManager.GetActiveScene();
                if (activeScene.buildIndex >= 0)
                    SceneManager.LoadScene(activeScene.buildIndex);
                else
                    SceneManager.LoadScene(activeScene.name);
            }
        }

        private bool ClickPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }

        private bool MouseHeld()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
            return Input.GetMouseButton(0);
#endif
        }

        private bool MouseReleased()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
#else
            return Input.GetMouseButtonUp(0);
#endif
        }

        private bool ConfirmPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Keyboard.current != null &&
                   (Keyboard.current.spaceKey.wasPressedThisFrame ||
                    Keyboard.current.enterKey.wasPressedThisFrame ||
                    Keyboard.current.numpadEnterKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
        }

        private Vector2 Pointer()
        {
            Vector2 p;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            p = Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(-1000f, -1000f);
#else
            p = Input.mousePosition;
#endif
            float scale = ScreenScale();
            Vector2 origin = ScreenOrigin(scale);
            return new Vector2((p.x - origin.x) / scale, (Screen.height - p.y - origin.y) / scale);
        }

        private bool DevSkipPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.F2);
#endif
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            float scale = ScreenScale();
            Vector2 origin = ScreenOrigin(scale);
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1f));
            GUI.BeginGroup(Stage);

            EnsureStyles();
            switch (phase)
            {
                case Phase.Intro:
                    DrawIntro();
                    break;
                case Phase.PaintWorks:
                    DrawPaint();
                    break;
                case Phase.MomRoom:
                    DrawMomRoom();
                    break;
                case Phase.MomAnalysis:
                    DrawMom();
                    break;
                case Phase.Argument:
                    DrawArgument();
                    break;
                case Phase.MomSees:
                    DrawMomSees();
                    break;
                case Phase.Submit:
                    DrawSubmit();
                    break;
                case Phase.End:
                    DrawEnd();
                    break;
            }

            DrawFade();
            GUI.EndGroup();
            GUI.matrix = old;
        }

        private void EnsureStyles()
        {
            Font fontToUse = interfaceFont != null ? interfaceFont : GUI.skin.label.font;
            if (titleStyle != null && cachedFont == fontToUse)
                return;

            cachedFont = fontToUse;
            titleStyle = CreateStyle(31, FontStyle.Bold, TextAnchor.MiddleLeft, true);
            bodyStyle = CreateStyle(24, FontStyle.Normal, TextAnchor.UpperLeft, true);
            smallStyle = CreateStyle(19, FontStyle.Normal, TextAnchor.UpperLeft, true);
            buttonStyle = CreateStyle(23, FontStyle.Bold, TextAnchor.MiddleCenter, true);
            centeredSmallStyle = CreateStyle(19, FontStyle.Bold, TextAnchor.MiddleCenter, true);
            remarkStyle = CreateStyle(24, FontStyle.Italic, TextAnchor.UpperLeft, true);
            speakerStyle = CreateStyle(19, FontStyle.Bold, TextAnchor.MiddleLeft, true);
            dialogueHintStyle = CreateStyle(19, FontStyle.Normal, TextAnchor.MiddleCenter, true);
            sheetTitleStyle = CreateStyle(25, FontStyle.Italic, TextAnchor.MiddleLeft, true);
            sheetHeaderStyle = CreateStyle(19, FontStyle.Italic, TextAnchor.MiddleCenter, true);
            sheetRowStyle = CreateStyle(19, FontStyle.Italic, TextAnchor.MiddleLeft, true);
            sheetCellStyle = CreateStyle(17, FontStyle.Italic, TextAnchor.UpperLeft, true);
            sheetScribbleStyle = CreateStyle(14, FontStyle.Italic, TextAnchor.MiddleLeft, true);
        }

        private GUIStyle CreateStyle(int size, FontStyle fontStyle, TextAnchor anchor, bool wrap)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.font = cachedFont != null ? cachedFont : (interfaceFont != null ? interfaceFont : GUI.skin.label.font);
            style.fontSize = size;
            style.fontStyle = fontStyle;
            style.alignment = anchor;
            style.wordWrap = wrap;
            style.normal.textColor = Color.white;
            style.clipping = TextClipping.Clip;
            return style;
        }

        private void DrawIntro()
        {
            DrawDesk();
            DrawFolder();
            DrawPortraits();
            DrawNotice();
            DrawDialogue();
        }

        private void DrawPaint()
        {
            DrawDesk();
            DrawFolderBackSheets();
            if (placingWork)
                DrawWorkOnRect(placementCurrentRect, GetColorTexture(workIndex), GetWorkName(workIndex), 1f);
            DrawFolderFront();

            DrawQuest("Портфолио " + placedCount + "/3", new string[]
            {
                brushTaken ? "Кисть взята" : "Возьми кисть",
                paintLoaded ? "Краска набрана" : "Набери краску",
                WorkReady ? "Вложи работу в папку" : "Веди кистью по холсту · " + Mathf.FloorToInt(100 * covered / (strokes.Length * PaintGoal)) + "%"
            });

            if (!placingWork && placedCount < 3)
                DrawPaintCanvas();

            if (draggingWork && WorkReady)
            {
                Vector2 pointer = pointerPosition;
                Rect dragRect = new Rect(pointer.x - 115f, pointer.y - 86f, 230f, 172f);
                DrawWorkOnRect(dragRect, GetColorTexture(workIndex), GetWorkName(workIndex), 0.88f);
            }

            if (!WorkReady && canvas.Contains(pointerPosition))
                Border(canvas, Honey, 3f);

            DrawPortrait(Character.Nadya);
            DrawNotice();
            DrawDialogue();
        }

        private void DrawMom()
        {
            DrawDesk();
            DrawFolder();
            DrawQuest("Изучи программы " + attachedProgramCount + "/3", new string[]
            {
                "Выбери направление",
                "Сравни жильё, расходы и практику"
            });

            DrawMomAnalysisOverlay();
            if (showArgumentChoices)
                DrawArgumentChoiceButtons();

            DrawPortraits();
            DrawNotice();
            DrawDialogue();
        }

        private void DrawMomAnalysisOverlay()
        {
            DrawProgramCards();
            DrawSheet(ProgramSheetRect, SheetAngle);
            if (selectedProgram >= 0)
                DrawProgramDetail();
        }

        private void DrawArgumentChoiceButtons()
        {
            Text(new Rect(360f, 620f, 880f, 54f), "С какого аргумента начнёт мама?", titleStyle, Cream);
            string[] labels = { "Жильё", "Расходы", "Практика" };
            for (int i = 0; i < ArgumentButtonRects.Length; i++)
                DrawCardButton(ArgumentButtonRects[i], labels[i], false, ArgumentButtonRects[i].Contains(pointerPosition));
        }

        private void DrawArgument()
        {
            DrawDesk();
            DrawFolder();

            if (returningPickedWork)
            {
                DrawFolderBackSheets();
                DrawWorkOnRect(returnPickedWorkCurrentRect, GetColorTexture(PickedWork), GetWorkName(PickedWork), 1f);
                DrawFolderFront();
            }
            else if (!workSelectionVisible && !animatingPickedWork)
            {
                DrawSelectedPainting(canvas);
            }

            DrawSheet(GetVisibleSheetRect(), SheetAngle);

            if (workSelectionVisible || animatingPickedWork)
                DrawWorkSelectionCards();

            if (workSelectionVisible || animatingPickedWork)
            {
                DrawQuest("Выбери работу", new string[]
                {
                    "которую покажешь маме",
                    "Нажми на одну из трёх готовых работ"
                });
            }
            else
            {
                DrawQuest(gateActive && gateType == GateType.PushSheet ? "Спор: отодвинь лист" : "Спор", new string[]
                {
                    gateActive ? gateHint : "Надя пытается показать маме свою работу",
                    gateActive && gateType == GateType.PushSheet ? "Нажми на лист, чтобы отодвинуть его" : "Посмотри, что происходит за разговором"
                });
            }
            DrawPortraits();
            DrawNotice();
            DrawDialogue();
        }

        private void DrawWorkSelectionCards()
        {
            string[] names = { "Натюрморт", "Улица", "Дом с окнами" };
            for (int i = 0; i < WorkChoiceCardRects.Length; i++)
            {
                if (animatingPickedWork && i == PickedWork)
                    continue;
                bool hover = !animatingPickedWork && workChoiceHover[i];
                Rect rect = WorkChoiceCardRects[i];
                if (hover)
                    rect.y -= 10f;
                float alpha = animatingPickedWork ? otherWorkCardsAlpha : 1f;
                DrawWorkChoiceCard(rect, names[i], i, WorkChoiceAngles[i], alpha, hover);
            }

            if (animatingPickedWork)
            {
                Rect movingRect = LerpRect(pickedWorkStartRect, canvas, EaseInOut(pickedWorkAnimation));
                DrawWorkChoiceCard(movingRect, names[PickedWork], PickedWork, WorkChoiceAngles[PickedWork] * (1f - pickedWorkAnimation), 1f, false);
            }
        }

        private void DrawWorkChoiceCard(Rect rect, string label, int index, float angle, float alpha, bool hover)
        {
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(new Vector3(rect.center.x, rect.center.y, 0f), Quaternion.Euler(0f, 0f, angle), Vector3.one) * Matrix4x4.TRS(new Vector3(-rect.center.x, -rect.center.y, 0f), Quaternion.identity, Vector3.one);
            Fill(new Rect(rect.x + 8f, rect.y + 10f, rect.width, rect.height), new Color(0.02f, 0.015f, 0.01f, 0.25f * alpha));
            Fill(rect, new Color(0.96f, 0.92f, 0.82f, alpha));
            DrawTextureWithAlpha(rect, GetColorTexture(index), label, new Color(1f, 1f, 1f, alpha));
            Border(rect, hover ? Honey : new Color(0.35f, 0.25f, 0.16f, alpha), hover ? 4f : 2f);
            Text(new Rect(rect.x - 4f, rect.yMax + 8f, rect.width + 8f, 34f), label, sheetHeaderStyle, new Color(0.20f, 0.12f, 0.07f, alpha));
            GUI.matrix = old;
        }

        private void DrawMomSees()
        {
            DrawDesk();
            if (returningPickedWork)
            {
                DrawFolderBackSheets();
                DrawWorkOnRect(returnPickedWorkCurrentRect, GetColorTexture(PickedWork), GetWorkName(PickedWork), 1f);
                DrawFolderFront();
                DrawQuest("Портфолио", new string[] { "Картина возвращается в папку" });
            }
            else
            {
                DrawFolder();
                if (momSeesStep == MomSeesStep.FrontPainting || momSeesStep == MomSeesStep.FlippingToBack)
                {
                    if (!flippingPainting)
                        DrawSelectedPainting(houseCurrentRect);
                    else
                        DrawFlipAnimation();

                    if (frontReadyForFlip && !zoomingHouse && !flippingPainting)
                        DrawCardButton(FlipButtonRect, "Перевернуть", true, FlipButtonRect.Contains(pointerPosition));

                    DrawQuest("Наброски " + sketchCount + "/4", new string[] { "Посмотри, когда Надя начала рисовать" });
                }
                else if (momSeesStep == MomSeesStep.SketchBack || momSeesStep == MomSeesStep.FadingBack)
                {
                    DrawSketchBack();
                    DrawQuest("Наброски " + sketchCount + "/4", new string[] { "Посмотри все четыре наброска" });
                }
                else if (momSeesStep == MomSeesStep.Corrections || momSeesStep == MomSeesStep.FinalDialogue)
                {
                    DrawSheet(MomSeesSheetRect, SheetAngle);
                    DrawQuest("Допиши в лист", new string[]
                    {
                        designCellsResolved[0] ? "Жильё: выясним вместе" : "Уточни вопрос о жилье",
                        designCellsResolved[1] ? "Расходы: выясним вместе" : "Уточни расходы на планшет и программы"
                    });
                }
            }
            DrawPortraits();
            DrawNotice();
            DrawDialogue();
        }

        private void DrawSubmit()
        {
            DrawDesk();
            DrawFolderBackSheets();
            DrawFolderFront();
            DrawQuest("Подай документы", new string[]
            {
                folderTaken ? "Портфолио у тебя" : "Возьми готовое портфолио",
                "Выбери направление и подай документы"
            });

            if (!folderTaken && hoverFolder)
            {
                Rect labelRect = new Rect(folderDrawRect.x - 15f, folderDrawRect.y - 48f, folderDrawRect.width + 30f, 38f);
                Fill(labelRect, Panel);
                Text(labelRect, "Взять портфолио", centeredSmallStyle, Cream);
            }

            if (folderTaken && !folderLiftAnimating && folderLiftProgress >= 1f)
            {
                Fill(SubmitCardRect, Panel);
                Border(SubmitCardRect, Honey, 3f);
                Text(new Rect(SubmitCardRect.x + 35f, SubmitCardRect.y + 18f, SubmitCardRect.width - 70f, 54f), "Графический дизайн", titleStyle, Cream);
                DrawFanPreviewsInCard();
                Text(new Rect(SubmitCardRect.x + 42f, SubmitCardRect.y + 174f, SubmitCardRect.width - 84f, 62f), "Портфолио готово. Можно подать документы на выбранное направление.", bodyStyle, Muted);
                DrawCardButton(SubmitButtonRect, "Подать документы", true, SubmitButtonRect.Contains(pointerPosition));
            }
            DrawPortraits();
            DrawNotice();
        }

        private void DrawEnd()
        {
            DrawDesk();
            DrawFolder();
            Fill(EndCardRect, Panel);
            Border(EndCardRect, Honey, 4f);
            Text(new Rect(EndCardRect.x + 65f, EndCardRect.y + 54f, EndCardRect.width - 130f, 180f),
                "Надя подала документы на графический дизайн. И поступила.", titleStyle, Cream);
            string buttonText = string.IsNullOrEmpty(returnSceneName) ? "Сыграть снова" : "Продолжить";
            DrawCardButton(EndButtonRect, buttonText, true, EndButtonRect.Contains(pointerPosition));
            DrawPortraits();
        }

        private void DrawDesk()
        {
            DrawTexture(Stage, desk, "Фон сцены: desk", new Color(0.34f, 0.24f, 0.15f));
            DrawDeskObjectLayer(brushJarArt, brushJar, hoverBrushJar, phase == Phase.PaintWorks && !brushTaken, 0.9f);
            DrawDeskObjectLayer(paletteArt, palette, hoverPalette, phase == Phase.PaintWorks && !paintLoaded, 1.15f);
        }

        private void DrawDeskObjectLayer(Texture2D texture, Rect fallbackRect, bool hovered, bool idlePulse, float pulseSpeed)
        {
            bool highlight = hovered || idlePulse;
            float alpha = highlight ? GetPulseAlpha(pulseSpeed) : 1f;
            if (texture != null)
            {
                Texture2D outline = highlight ? GetCachedOutline(texture) : null;
                if (outline != null)
                    DrawTextureCoords(Stage, outline, new Rect(0f, 0f, 1f, 1f), new Color(1f, 1f, 1f, alpha));
                else if (highlight)
                    DrawFallbackHighlight(fallbackRect, alpha);
                DrawTextureCoords(Stage, texture, new Rect(0f, 0f, 1f, 1f), Color.white);
            }
            else if (highlight)
            {
                DrawFallbackHighlight(fallbackRect, alpha);
            }
        }

        private void DrawFolder()
        {
            DrawFolderBackSheets();
            DrawFolderFront();
        }

        private void DrawFolderBackSheets()
        {
            int count = Mathf.Clamp(placedCount, 0, 3);
            float[] protrusions = { 26f, 32f, 38f };
            float[] angles = { -4f, 2f, -1f };
            float[] fanAngles = { -9f, 0f, 9f };
            for (int i = 0; i < count; i++)
            {
                Rect start = new Rect(folderDrawRect.x + 42f + i * 18f, folderDrawRect.y - protrusions[i], 226f, 160f);
                Rect rect = start;
                float angle = angles[i];
                if (folderTaken)
                {
                    Rect fanRect = new Rect(430f + i * 205f, 78f + (i % 2) * 30f, 339f, 240f);
                    rect = LerpRect(start, fanRect, EaseInOut(folderLiftProgress));
                    angle = Mathf.Lerp(angles[i], fanAngles[i], EaseInOut(folderLiftProgress));
                }
                DrawFolderSheet(rect, GetColorTexture(i), angle, 1f, folderTaken && folderLiftProgress >= 0.5f);
            }
        }

        private void DrawFolderSheet(Rect rect, Texture2D texture, float angle, float alpha, bool showFull)
        {
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(new Vector3(rect.center.x, rect.center.y, 0f), Quaternion.Euler(0f, 0f, angle), Vector3.one) * Matrix4x4.TRS(new Vector3(-rect.center.x, -rect.center.y, 0f), Quaternion.identity, Vector3.one);
            Fill(new Rect(rect.x + 4f, rect.y + 5f, rect.width, rect.height), new Color(0.025f, 0.018f, 0.012f, 0.25f * alpha));
            Fill(rect, new Color(0.96f, 0.92f, 0.82f, alpha));
            Rect imageRect = Inset(rect, 5f);
            if (texture != null)
            {
                Rect uv = showFull ? new Rect(0f, 0f, 1f, 1f) : new Rect(0f, 0.72f, 1f, 0.28f);
                DrawTextureCoords(imageRect, texture, uv, new Color(1f, 1f, 1f, alpha));
            }
            else
            {
                Fill(Inset(rect, 7f), new Color(0.82f, 0.73f, 0.60f, alpha));
            }
            Border(rect, new Color(0.43f, 0.32f, 0.21f, alpha), 1.5f);
            GUI.matrix = old;
        }

        private void DrawFolderFront()
        {
            Rect drawRect = folderDrawRect;
            if (folderTaken)
                drawRect.y -= 24f * EaseInOut(folderLiftProgress);
            bool highlight = hoverFolder && !folderTaken;
            float pulse = highlight ? GetPulseAlpha(2.2f) : 1f;
            if (folderClosedArt != null)
            {
                Rect fitRect = FitTextureRect(drawRect, folderClosedArt, true);
                Texture2D outline = highlight ? GetCachedOutline(folderClosedArt) : null;
                if (outline != null)
                    DrawTextureCoords(fitRect, outline, new Rect(0f, 0f, 1f, 1f), new Color(1f, 1f, 1f, pulse));
                else if (highlight)
                    DrawFallbackHighlight(drawRect, pulse);
                DrawTexture(fitRect, folderClosedArt, "Закрытая папка", new Color(0.62f, 0.42f, 0.26f));
            }
            else
            {
                DrawFallbackClosedFolder(drawRect);
                if (highlight)
                    DrawFallbackHighlight(drawRect, pulse);
            }
        }

        private void DrawFallbackClosedFolder(Rect rect)
        {
            Fill(new Rect(rect.x + 7f, rect.y + 9f, rect.width, rect.height), new Color(0.025f, 0.018f, 0.012f, 0.25f));
            Fill(rect, new Color(0.61f, 0.40f, 0.24f));
            Border(rect, new Color(0.28f, 0.17f, 0.10f), 3f);
            Fill(new Rect(rect.x + 8f, rect.y + 8f, rect.width - 16f, 24f), new Color(0.75f, 0.54f, 0.34f));
            Border(new Rect(rect.x + 18f, rect.y + 36f, rect.width - 36f, rect.height - 54f), new Color(0.39f, 0.25f, 0.15f), 2f);
            Text(new Rect(rect.x + 28f, rect.y + 72f, rect.width - 56f, 54f), "ПОРТФОЛИО", centeredSmallStyle, new Color(0.28f, 0.18f, 0.11f));
            Fill(new Rect(rect.xMax - 38f, rect.center.y - 3f, 15f, 6f), new Color(0.78f, 0.60f, 0.34f));
        }

        private void DrawFanPreviewsInCard()
        {
            for (int i = 0; i < 3; i++)
            {
                Rect r = new Rect(SubmitCardRect.x + 54f + i * 156f, SubmitCardRect.y + 84f, 145f, 94f);
                DrawFolderSheet(r, GetColorTexture(i), (i - 1) * 4f, 1f, true);
            }
        }

        private void DrawQuest(string heading, string[] lines)
        {
            Rect panelRect = new Rect(24f, 24f, 430f, 130f);
            Fill(panelRect, Panel);
            Border(panelRect, new Color(Honey.r, Honey.g, Honey.b, 0.75f), 2f);
            Text(new Rect(43f, 29f, 390f, 42f), heading, titleStyle, Cream);

            string lineText = string.Empty;
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0)
                    lineText += "\n";
                lineText += "• " + lines[i];
            }
            Text(new Rect(45f, 75f, 390f, 72f), lineText, smallStyle, Muted);
        }

        private void DrawPaintCanvas()
        {
            Rect shadow = new Rect(canvas.x + 10f, canvas.y + 12f, canvas.width, canvas.height);
            Fill(shadow, new Color(0.035f, 0.025f, 0.018f, 0.42f));
            Fill(canvas, new Color(0.97f, 0.92f, 0.82f));
            DrawTexture(canvas, GetSketchTexture(workIndex), GetWorkName(workIndex) + " — эскиз", new Color(0.90f, 0.85f, 0.73f));

            if (WorkReady)
                GUI.DrawTexture(canvas, GetColorTexture(workIndex));
            else if (painted != null && Event.current.type == EventType.Repaint)
            {
                if (paintDirty)
                {
                    painted.SetPixels32(strokes);
                    painted.Apply(false);
                    paintDirty = false;
                }
                GUI.DrawTexture(canvas, painted);
            }

            Border(canvas, new Color(0.30f, 0.20f, 0.13f, 0.85f), 2f);
        }

        private void DrawPlacedThumbnails()
        {
            for (int i = 0; i < placedCount; i++)
            {
                Rect r = new Rect(1390f + i * 36f, 420f + i * 18f, 92f, 66f);
                Fill(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), Cream);
                DrawTexture(r, GetColorTexture(i), GetWorkName(i), new Color(0.88f, 0.82f, 0.70f));
                Border(r, new Color(0.25f, 0.16f, 0.10f), 1.5f);
            }
        }

        private void DrawPlacedThumbnailsAt(Rect area)
        {
            float width = (area.width - 16f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                Rect r = new Rect(area.x + i * (width + 8f), area.y, width, area.height);
                Fill(r, Cream);
                DrawTexture(r, GetColorTexture(i), GetWorkName(i), new Color(0.88f, 0.82f, 0.70f));
                Border(r, Ink, 1.5f);
            }
        }

        private void DrawWorkOnRect(Rect rect, Texture2D texture, string label, float opacity)
        {
            Fill(new Rect(rect.x + 8f, rect.y + 10f, rect.width, rect.height), new Color(0.025f, 0.018f, 0.012f, 0.42f * opacity));
            Fill(rect, new Color(0.97f, 0.92f, 0.82f, opacity));
            DrawTextureWithAlpha(rect, texture, label, new Color(1f, 1f, 1f, opacity));
            Border(rect, new Color(0.30f, 0.20f, 0.13f, 0.9f * opacity), 2f);
        }

        private void DrawSelectedPainting(Rect rect)
        {
            int selected = Mathf.Clamp(PickedWork, 0, 2);
            Fill(new Rect(rect.x + 8f, rect.y + 10f, rect.width, rect.height), new Color(0.025f, 0.018f, 0.012f, 0.38f));
            Fill(rect, new Color(0.97f, 0.92f, 0.82f));
            DrawTexture(rect, GetSketchTexture(selected), GetWorkName(selected) + " — эскиз", new Color(0.90f, 0.85f, 0.73f));
            DrawTexture(rect, GetColorTexture(selected), GetWorkName(selected) + " — готовая работа", new Color(0.86f, 0.76f, 0.59f));
            Border(rect, new Color(0.30f, 0.20f, 0.13f, 0.9f), 2f);
        }

        private void DrawProgramCards()
        {
            for (int i = 0; i < ProgramCardRects.Length; i++)
            {
                Rect r = ProgramCardRects[i];
                bool hover = r.Contains(pointerPosition);
                bool selected = selectedProgram == i;
                Fill(r, selected ? new Color(0.26f, 0.19f, 0.13f, 0.98f) : Panel);
                Border(r, selected || hover ? Honey : new Color(Honey.r, Honey.g, Honey.b, 0.45f), selected ? 4f : (hover ? 3f : 2f));
                Text(new Rect(r.x + 18f, r.y + 15f, r.width - 36f, 64f), ProgramNames[i], bodyStyle, Cream);
                string state = programAttached[i] ? "На листе" : "Открыть карточку";
                Text(new Rect(r.x + 18f, r.y + 79f, r.width - 36f, 28f), state, smallStyle, programAttached[i] ? ClearGreen : Muted);
            }
        }

        private void DrawProgramDetail()
        {
            Rect r = DetailPanelRect;
            Fill(r, Panel);
            Border(r, Honey, 3f);
            Text(new Rect(r.x + 20f, r.y + 16f, r.width - 40f, 60f), ProgramNames[selectedProgram], titleStyle, Cream);

            string[] labels = { "Жильё", "Расходы", "Практика" };
            for (int row = 0; row < 3; row++)
            {
                Rect item = new Rect(r.x + 17f, r.y + 92f + row * 116f, r.width - 34f, 105f);
                Fill(item, new Color(0.10f, 0.075f, 0.055f, 0.65f));
                Border(item, new Color(Honey.r, Honey.g, Honey.b, 0.45f), 1.5f);
                Text(new Rect(item.x + 12f, item.y + 7f, item.width - 24f, 26f), labels[row], smallStyle, Honey);
                Text(new Rect(item.x + 12f, item.y + 34f, item.width - 24f, 65f), ProgramFacts[selectedProgram, row], smallStyle, Cream);
            }

            bool attached = programAttached[selectedProgram];
            DrawCardButton(AttachButtonRect, attached ? "Уже прикреплено" : "Прикрепить к листу", !attached, AttachButtonRect.Contains(pointerPosition));
        }

        private void DrawSheet(Rect area, float angleDegrees)
        {
            Matrix4x4 old = GUI.matrix;
            float scale = area.width / SheetLocalWidth;
            GUI.matrix = old * Matrix4x4.TRS(
                new Vector3(area.center.x, area.center.y, 0f),
                Quaternion.Euler(0f, 0f, angleDegrees),
                new Vector3(scale, scale, 1f)) *
                Matrix4x4.TRS(new Vector3(-380f, -270f, 0f), Quaternion.identity, Vector3.one);

            // Two soft shadows make the paper sit above the desk.
            Fill(new Rect(13f, 15f, SheetLocalWidth, SheetLocalHeight), new Color(0.025f, 0.018f, 0.012f, 0.18f));
            Fill(new Rect(7f, 9f, SheetLocalWidth, SheetLocalHeight), new Color(0.025f, 0.018f, 0.012f, 0.12f));

            Rect paper = new Rect(0f, 0f, SheetLocalWidth, SheetLocalHeight);
            Fill(paper, new Color(0.96f, 0.92f, 0.80f, 1f));
            Border(paper, new Color(0.58f, 0.49f, 0.36f, 0.78f), 1.5f);

            // Notebook rules and red left margin.
            Color ruled = new Color(0.62f, 0.70f, 0.80f, 0.55f);
            for (float y = 108f; y < 535f; y += 36f)
                Fill(new Rect(77f, y, 674f, 1.2f), ruled);
            Fill(new Rect(70f, 0f, 1.6f, SheetLocalHeight), new Color(0.75f, 0.25f, 0.23f, 0.56f));

            DrawBinderHole(31f, 165f);
            DrawBinderHole(31f, 390f);
            DrawSheetTape(new Rect(18f, 7f, 72f, 22f), -9f);
            DrawSheetTape(new Rect(670f, 8f, 72f, 22f), 8f);

            Color blueInk = new Color(0.13f, 0.20f, 0.45f);
            Color greenInk = new Color(0.10f, 0.45f, 0.22f);
            Color redPen = new Color(0.75f, 0.17f, 0.14f);

            Text(new Rect(90f, 18f, 570f, 42f), "Куда поступать — считаем", sheetTitleStyle, blueInk);
            Fill(new Rect(90f, 59f, 565f, 2.2f), redPen);
            Fill(new Rect(94f, 62f, 550f, 1.2f), new Color(redPen.r, redPen.g, redPen.b, 0.72f));

            string[] headers = { "Дизайн", "Экономика", "Информатика" };
            for (int p = 0; p < 3; p++)
                Text(new Rect(250f + p * 170f, 70f, 170f, 42f), headers[p], sheetHeaderStyle, blueInk);

            string[] rows = { "Где жить?", "Сколько это будет стоить?", "Где практика?" };
            for (int row = 0; row < 3; row++)
                Text(new Rect(80f, 120f + row * 120f, 160f, 110f), rows[row], sheetRowStyle, blueInk);

            string[,] shortFacts =
            {
                { "общага — уточнить", "планшет, ноутбук, программы — отдельно", "проекты с партнёрами" },
                { "порядок заселения есть", "расходы на месяц посчитаны", "список мест есть" },
                { "общежитие есть", "стоимость указана", "позже узнаем" }
            };

            bool corrections = phase == Phase.MomSees &&
                (momSeesStep == MomSeesStep.Corrections || momSeesStep == MomSeesStep.FinalDialogue);

            for (int row = 0; row < 3; row++)
            {
                for (int program = 0; program < 3; program++)
                {
                    Rect cell = SheetCellLocalRect(row, program);
                    bool attached = programAttached[program] || corrections;
                    bool correctedDesignCell = corrections && program == 0 && row < 2 && designCellsResolved[row];

                    if (!attached)
                    {
                        DrawPencilPlaceholder(cell);
                        continue;
                    }

                    bool clear = ProgramFactsClear[program, row];
                    if (corrections && program == 0 && row < 2)
                    {
                        if (correctedDesignCell)
                        {
                            Text(new Rect(cell.x + 8f, cell.y + 24f, cell.width - 16f, 58f), "выясним вместе", sheetCellStyle, greenInk);
                            Text(new Rect(cell.x + cell.width - 32f, cell.y + 2f, 22f, 25f), "?", sheetHeaderStyle, redPen);
                            FillRotatedRect(new Rect(cell.x + cell.width - 33f, cell.y + 15f, 27f, 2.5f), greenInk, -28f);
                        }
                        else
                        {
                            Text(new Rect(cell.x + 8f, cell.y + 9f, cell.width - 36f, 70f), shortFacts[program, row], sheetCellStyle, redPen);
                            Text(new Rect(cell.x + cell.width - 30f, cell.y + 2f, 22f, 25f), "?", sheetHeaderStyle, redPen);
                            Fill(new Rect(cell.x + 8f, cell.y + 91f, cell.width - 25f, 1.8f), redPen);
                            Border(Inset(cell, 2f), new Color(Honey.r, Honey.g, Honey.b, 0.88f), 2f);
                            if (row < designCellHover.Length && designCellHover[row])
                                Border(Inset(cell, 1f), Honey, 3.5f);
                        }
                    }
                    else if (clear)
                    {
                        Text(new Rect(cell.x + 8f, cell.y + 10f, cell.width - 18f, 79f), shortFacts[program, row], sheetCellStyle, greenInk);
                        DrawHandTick(cell.x + cell.width - 28f, cell.y + 76f, greenInk);
                    }
                    else
                    {
                        Text(new Rect(cell.x + 8f, cell.y + 9f, cell.width - 36f, 70f), shortFacts[program, row], sheetCellStyle, redPen);
                        Text(new Rect(cell.x + cell.width - 30f, cell.y + 2f, 22f, 25f), "?", sheetHeaderStyle, redPen);
                        Fill(new Rect(cell.x + 8f, cell.y + 91f, cell.width - 25f, 1.8f), redPen);
                    }
                }
            }

            // The Economics column receives a hand-drawn red circle once all programs were attached.
            if (attachedProgramCount == 3 || (programAttached[0] && programAttached[1] && programAttached[2]))
                DrawEconomyCircle(redPen);

            // Small pencil notes appear after the design column is attached.
            if (programAttached[0] || corrections)
            {
                Text(new Rect(84f, 474f, 255f, 18f), "ноутбук + планшет = ?", sheetScribbleStyle, blueInk);
                Text(new Rect(84f, 490f, 255f, 18f), "сапоги = программа", sheetScribbleStyle, blueInk);
                Text(new Rect(84f, 506f, 255f, 18f), "позвонить в общежитие", sheetScribbleStyle, blueInk);
            }

            if (corrections && designCellsResolved[0] && designCellsResolved[1])
                Text(new Rect(365f, 512f, 380f, 22f), "Общежитие — позвонить. Планшет — посчитать.", sheetScribbleStyle, greenInk);

            if (phase == Phase.Argument && hoverSheet)
                Border(new Rect(5f, 5f, 750f, 530f), Honey, 4f);

            GUI.matrix = old;
        }

        private Rect SheetCellLocalRect(int row, int program)
        {
            return new Rect(250f + program * 170f, 120f + row * 120f, 170f, 110f);
        }

        private Vector2 SheetLocalPoint(Vector2 stagePoint, Rect area, float angleDegrees)
        {
            float scale = area.width / SheetLocalWidth;
            Vector2 centered = stagePoint - area.center;
            Vector3 unrotated = Quaternion.Euler(0f, 0f, -angleDegrees) * new Vector3(centered.x / scale, centered.y / scale, 0f);
            return new Vector2(unrotated.x + 380f, unrotated.y + 270f);
        }

        private bool IsPointerOnSheet(Vector2 pointer, Rect area, float angleDegrees)
        {
            Vector2 local = SheetLocalPoint(pointer, area, angleDegrees);
            return new Rect(0f, 0f, SheetLocalWidth, SheetLocalHeight).Contains(local);
        }

        private bool IsPointerInSheetCell(Vector2 pointer, Rect area, float angleDegrees, int row, int program)
        {
            Vector2 local = SheetLocalPoint(pointer, area, angleDegrees);
            return SheetCellLocalRect(row, program).Contains(local);
        }

        private void DrawPencilPlaceholder(Rect cell)
        {
            Color pencil = new Color(0.48f, 0.47f, 0.43f, 0.27f);
            for (int line = 0; line < 3; line++)
            {
                float y = cell.y + 27f + line * 20f;
                float width = cell.width - 30f - line * 16f;
                for (float x = cell.x + 9f; x < cell.x + 9f + width; x += 12f)
                    Fill(new Rect(x, y, 6f, 1.2f), pencil);
            }
        }

        private void DrawHandTick(float x, float y, Color color)
        {
            FillRotatedRect(new Rect(x, y + 4f, 12f, 2.8f), color, 42f);
            FillRotatedRect(new Rect(x + 8f, y - 1f, 22f, 2.8f), color, -43f);
        }

        private void DrawEconomyCircle(Color color)
        {
            // Four slightly uneven strokes, repeated with a small offset, form a loose pen oval.
            Fill(new Rect(427f, 63f, 158f, 2.5f), color);
            Fill(new Rect(432f, 477f, 148f, 2.5f), color);
            Fill(new Rect(425f, 82f, 2.5f, 378f), color);
            Fill(new Rect(584f, 77f, 2.5f, 386f), color);

            Fill(new Rect(430f, 66f, 151f, 2f), new Color(color.r, color.g, color.b, 0.88f));
            Fill(new Rect(429f, 480f, 153f, 2f), new Color(color.r, color.g, color.b, 0.88f));
            Fill(new Rect(428f, 80f, 2f, 384f), new Color(color.r, color.g, color.b, 0.88f));
            Fill(new Rect(581f, 82f, 2f, 379f), new Color(color.r, color.g, color.b, 0.88f));
        }

        private void DrawBinderHole(float x, float y)
        {
            Color edge = new Color(0.38f, 0.33f, 0.26f, 0.55f);
            Color dark = new Color(0.08f, 0.065f, 0.05f, 0.78f);
            Fill(new Rect(x - 2f, y - 7f, 4f, 1.5f), edge);
            Fill(new Rect(x - 5f, y - 5.5f, 10f, 2f), edge);
            Fill(new Rect(x - 7f, y - 3.5f, 14f, 7f), edge);
            Fill(new Rect(x - 5f, y + 3.5f, 10f, 2f), edge);
            Fill(new Rect(x - 2f, y + 5.5f, 4f, 1.5f), edge);
            Fill(new Rect(x - 4f, y - 3f, 8f, 6f), dark);
            Fill(new Rect(x - 2f, y - 2f, 4f, 4f), new Color(0.025f, 0.02f, 0.015f, 0.85f));
            Fill(new Rect(x - 4f, y - 4f, 3f, 1.2f), new Color(1f, 1f, 1f, 0.22f));
        }

        private void DrawSheetTape(Rect rect, float angleDegrees)
        {
            FillRotatedRect(rect, new Color(0.91f, 0.78f, 0.39f, 0.48f), angleDegrees);
            FillRotatedRect(new Rect(rect.x + 7f, rect.y + 5f, rect.width - 14f, 1.2f), new Color(1f, 0.94f, 0.67f, 0.22f), angleDegrees);
        }

        private void FillRotatedRect(Rect rect, Color color, float angleDegrees)
        {
            Matrix4x4 old = GUI.matrix;
            GUIUtility.RotateAroundPivot(angleDegrees, rect.center);
            Fill(rect, color);
            GUI.matrix = old;
        }

        private Rect GetVisibleSheetRect()
        {
            Rect visible = sheetRect;
            if (sheetMoving && sheetShakeTimer > 0f)
                visible.x += Mathf.Sin((0.22f - sheetShakeTimer) * 75f) * 5f;
            return visible;
        }

        private void DrawFlipAnimation()
        {
            float widthFactor = Mathf.Abs(1f - 2f * flipProgress);
            Rect flipRect = new Rect(houseCurrentRect.center.x - houseCurrentRect.width * widthFactor * 0.5f,
                houseCurrentRect.y, houseCurrentRect.width * widthFactor, houseCurrentRect.height);
            if (flipProgress < 0.5f)
            {
                if (flipRect.width > 1f)
                    DrawSelectedPainting(flipRect);
            }
            else
            {
                if (flipRect.width > 1f)
                    DrawKraftBackBase(flipRect);
            }
        }

        private void DrawSketchBack()
        {
            DrawKraftBackBase(SketchBackRect);
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, sketchBackAlpha);
            for (int i = 0; i < SketchCardRects.Length; i++)
                DrawSketchCard(SketchCardRects[i], i, sketchMarked[i]);
            GUI.color = old;
            if (momSeesStep == MomSeesStep.FadingBack && sketchBackAlpha > 0f)
                Fill(SketchBackRect, new Color(0.08f, 0.052f, 0.034f, 1f - sketchBackAlpha));
        }

        private void DrawKraftBackBase(Rect r)
        {
            Fill(new Rect(r.x + 10f, r.y + 12f, r.width, r.height), new Color(0.025f, 0.018f, 0.012f, 0.40f));
            Fill(r, new Color(0.67f, 0.47f, 0.30f));
            Border(r, new Color(0.29f, 0.19f, 0.12f), 3f);
            Text(new Rect(r.x + 35f, r.y + 18f, r.width - 70f, 42f), "Наброски", titleStyle, new Color(0.22f, 0.16f, 0.11f));
        }

        private void DrawSketchCard(Rect r, int index, bool marked)
        {
            Fill(new Rect(r.x + 6f, r.y + 7f, r.width, r.height), new Color(0.06f, 0.045f, 0.03f, 0.30f));
            Fill(r, new Color(0.96f, 0.91f, 0.80f));
            Border(r, marked ? Honey : new Color(0.48f, 0.39f, 0.29f), marked ? 4f : 1.5f);

            Rect window = new Rect(r.x + 95f, r.y + 34f, 140f, 112f);
            Color line = Pencil;
            if (PickedWork != 2)
            {
                // Details from the drawing that the player actually put on the table.
                Rect detail = new Rect(r.center.x - 89, r.y + 21, 178, 134);
                GUI.DrawTextureWithTexCoords(detail, GetSketchTexture(PickedWork),
                    new Rect(.05f + index % 2 * .38f, .43f - index / 2 * .38f, .52f, .52f));
                Border(detail, line, 1);
            }
            else Border(window, line, 3f);

            if (PickedWork == 2 && index == 0)
            {
                Border(new Rect(window.center.x - 1.5f, window.y + 2f, 3f, window.height - 4f), line, 2f);
                Border(new Rect(window.x + 2f, window.center.y - 1.5f, window.width - 4f, 3f), line, 2f);
            }
            else if (PickedWork == 2 && index == 1)
            {
                Border(new Rect(window.center.x - 1.5f, window.y + 2f, 3f, window.height - 4f), line, 2f);
                Border(new Rect(window.x + 2f, window.y + window.height / 3f, window.width - 4f, 2f), line, 2f);
                Border(new Rect(window.x + 2f, window.y + window.height * 2f / 3f, window.width - 4f, 2f), line, 2f);
                Border(new Rect(window.x - 10f, window.y - 15f, window.width + 20f, 8f), line, 2f);
            }
            else if (PickedWork == 2 && index == 2)
            {
                Rect leftShutter = new Rect(window.x - 25f, window.y + 5f, 20f, window.height - 5f);
                Rect rightShutter = new Rect(window.xMax + 5f, window.y + 5f, 20f, window.height - 5f);
                Border(leftShutter, line, 2f);
                Border(rightShutter, line, 2f);
                Border(new Rect(leftShutter.x + 3f, leftShutter.y + 25f, leftShutter.width - 6f, 2f), line, 1.5f);
                Border(new Rect(rightShutter.x + 3f, rightShutter.y + 25f, rightShutter.width - 6f, 2f), line, 1.5f);
                Border(new Rect(window.center.x - 1f, window.y, 2f, window.height), line, 2f);
                Border(new Rect(window.x, window.center.y - 1f, window.width, 2f), line, 2f);
            }
            else if (PickedWork == 2)
            {
                Border(new Rect(window.center.x - 1.5f, window.y + 2f, 3f, window.height - 4f), line, 2f);
                Border(new Rect(window.x + 2f, window.center.y - 1.5f, window.width - 4f, 3f), line, 2f);
                Rect flowerBox = new Rect(window.x - 8f, window.yMax + 5f, window.width + 16f, 13f);
                Border(flowerBox, line, 2f);
                for (int i = 0; i < 3; i++)
                {
                    Fill(new Rect(flowerBox.x + 22f + i * 44f, flowerBox.y - 13f, 2f, 13f), line);
                    Fill(new Rect(flowerBox.x + 16f + i * 44f, flowerBox.y - 17f, 14f, 6f), line);
                }
            }

            string[] dates = { "14 января", "2 февраля", "21 февраля", "9 марта" };
            Text(new Rect(r.x + 15f, r.y + r.height - 34f, r.width - 30f, 25f), dates[index], smallStyle, Muted);
        }

        private void DrawPortraits()
        {
            DrawPortrait(Character.Nadya);
            DrawPortrait(Character.Mom);
        }

        private void DrawPortrait(Character character)
        {
            bool active = activeCharacter == character;
            float baseY = active ? 565f : 589f;
            if (character == Character.Nadya && nadyaWithdrawn && (phase == Phase.Argument || phase == Phase.MomSees))
                baseY = 613f;
            float bob = active ? Mathf.Sin(bobTime * 2.2f) * 3f : 0f;
            float x = character == Character.Nadya ? 30f : 1280f;
            Rect portraitRect = new Rect(x, baseY + bob, 290f, 335f);
            Texture2D texture = character == Character.Nadya ? nadyaArt : momArt;
            Rect uv = GetPortraitUv(character);
            bool gateTarget = gateActive && gateType == GateType.Portrait && portraitGateTarget == character;
            bool hovered = character == Character.Nadya ? hoverNadya : hoverMom;
            bool highlight = gateTarget || hovered;
            float pulse = gateTarget ? GetPulseAlpha(2.5f) : (hovered ? GetPulseAlpha(2f) : 1f);

            Color old = GUI.color;
            GUI.color = active ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
            if (texture != null)
            {
                Texture2D outline = highlight ? GetCachedOutline(texture) : null;
                if (outline != null)
                    DrawTextureCoords(portraitRect, outline, uv, new Color(1f, 1f, 1f, pulse));
                else if (highlight)
                    DrawFallbackHighlight(portraitRect, pulse);
                GUI.DrawTextureWithTexCoords(portraitRect, texture, uv, true);
            }
            else
            {
                Fill(portraitRect, new Color(0.30f, 0.22f, 0.16f, 0.95f));
                Text(new Rect(portraitRect.x + 10f, portraitRect.y + 120f, portraitRect.width - 20f, 50f), character == Character.Nadya ? "Надя" : "Мама", centeredSmallStyle, Cream);
                if (highlight)
                    DrawFallbackHighlight(portraitRect, pulse);
            }
            GUI.color = old;

            Rect tag = new Rect(x + 54f, 850f, 182f, 32f);
            Fill(tag, new Color(0.10f, 0.075f, 0.055f, 0.85f));
            Text(tag, character == Character.Nadya ? "Надя" : "Мама", centeredSmallStyle, Cream);
        }

        private Rect GetPortraitRect(Character character)
        {
            bool active = activeCharacter == character;
            float baseY = active ? 565f : 589f;
            if (character == Character.Nadya && nadyaWithdrawn && (phase == Phase.Argument || phase == Phase.MomSees))
                baseY = 613f;
            float bob = active ? Mathf.Sin(bobTime * 2.2f) * 3f : 0f;
            float x = character == Character.Nadya ? 30f : 1280f;
            return new Rect(x, baseY + bob, 290f, 335f);
        }

        private void DrawDialogue()
        {
            if (!dialogueVisible)
                return;

            Rect panel = dialoguePanelRect;
            bool hasFrame = dialogueFrame != null;
            if (hasFrame)
            {
                DrawNineSlice(panel, dialogueFrame, frameSourcePx, frameCornerPx, frameCornerPx * frameCornerScale);
            }
            else
            {
                Fill(panel, Panel);
                Fill(new Rect(panel.x, panel.y, panel.width, 3f), Honey);
            }

            Color speakerColor = hasFrame ? new Color(0.55f, 0.18f, 0.10f) : Honey;
            Color dialogueColor = hasFrame ? new Color(0.20f, 0.12f, 0.07f) : Cream;
            Color remarkColor = hasFrame ? new Color(0.38f, 0.28f, 0.18f) : Muted;
            Color hintColor = hasFrame ? new Color(0.45f, 0.33f, 0.20f) : Muted;

            if (!string.IsNullOrEmpty(currentDialogue.Speaker))
            {
                Text(new Rect(panel.x + 95f, panel.y + 38f, 520f, 34f), currentDialogue.Speaker, speakerStyle, speakerColor);
                Text(new Rect(panel.x + 95f, panel.y + 76f, panel.width - 430f, 120f), currentDialogue.Text, bodyStyle, dialogueColor);
            }
            else
            {
                Text(new Rect(panel.x + 95f, panel.y + 76f, panel.width - 430f, 120f), currentDialogue.Text, remarkStyle, remarkColor);
            }

            Rect buttonRect = GetDialogueButtonRect();
            bool hover = buttonRect.Contains(pointerPosition);
            if (hasFrame)
            {
                Color wood = hover ? new Color(0.63f, 0.40f, 0.23f) : new Color(0.50f, 0.30f, 0.14f);
                Fill(buttonRect, wood);
                Border(buttonRect, Honey, 2f);
                Text(buttonRect, "Далее", buttonStyle, Cream);
            }
            else
            {
                Fill(buttonRect, hover ? Cream : Honey);
                Border(buttonRect, Honey, 3f);
                Text(buttonRect, "Далее", buttonStyle, Ink);
            }

            Rect hintRect = new Rect(panel.xMax - 310f, panel.yMax - 38f, 230f, 22f);
            Text(hintRect, "Пробел / Enter", dialogueHintStyle, hintColor);
        }

        private void DrawNotice()
        {
            string visibleNotice = gateActive && !string.IsNullOrEmpty(gateHint) ? gateHint : notice;
            if (string.IsNullOrEmpty(visibleNotice) || (noticeTimer <= 0f && !gateActive))
                return;

            bool hasFrame = dialogueFrame != null;
            if (hasFrame)
                DrawNineSlice(NoticeRect, dialogueFrame, frameSourcePx, frameCornerPx, frameCornerPx * 0.15f);
            else
            {
                Fill(NoticeRect, Panel);
                Border(NoticeRect, new Color(Honey.r, Honey.g, Honey.b, 0.8f), 2f);
            }

            Color textColor = hasFrame ? new Color(0.25f, 0.16f, 0.10f) : Cream;
            Text(new Rect(NoticeRect.x + 18f, NoticeRect.y + 8f, NoticeRect.width - 36f, NoticeRect.height - 16f), visibleNotice, smallStyle, textColor);
        }

        private Rect GetFolderInsertRect(int work)
        {
            return new Rect(folderDrawRect.x + 48f + Mathf.Clamp(work, 0, 2) * 18f, folderDrawRect.y - 15f, 220f, 145f);
        }

        private bool HitBrushJar(Vector2 pointer)
        {
            return brushJarArt != null ? HitSprite(Stage, brushJarArt, new Rect(0f, 0f, 1f, 1f), pointer, brushJar) : brushJar.Contains(pointer);
        }

        private bool HitPalette(Vector2 pointer)
        {
            return paletteArt != null ? HitSprite(Stage, paletteArt, new Rect(0f, 0f, 1f, 1f), pointer, palette) : palette.Contains(pointer);
        }

        private bool HitFolder(Vector2 pointer)
        {
            return folderClosedArt != null ? HitSprite(folderDrawRect, folderClosedArt, new Rect(0f, 0f, 1f, 1f), pointer, folder) : folder.Contains(pointer);
        }

        private bool HitPortrait(Character character, Vector2 pointer)
        {
            Texture2D texture = character == Character.Nadya ? nadyaArt : momArt;
            Rect rect = GetPortraitRect(character);
            Rect uv = GetPortraitUv(character);
            return texture == null ? rect.Contains(pointer) : HitSprite(rect, texture, uv, pointer);
        }

        private void RefreshHoverStates(Vector2 pointer)
        {
            bool onSheet = paintLoaded && canvas.Contains(pointer);
            hoverBrushJar = phase == Phase.PaintWorks && !onSheet && HitBrushJar(pointer);
            hoverPalette = phase == Phase.PaintWorks && !onSheet && HitPalette(pointer);
            bool folderCanHighlight = (phase == Phase.PaintWorks && WorkReady) || (phase == Phase.Submit && !folderTaken);
            hoverFolder = folderCanHighlight && HitFolder(pointer);
            hoverNadya = gateActive && gateType == GateType.Portrait && portraitGateTarget == Character.Nadya && HitPortrait(Character.Nadya, pointer);
            hoverMom = gateActive && gateType == GateType.Portrait && portraitGateTarget == Character.Mom && HitPortrait(Character.Mom, pointer);
            hoverSheet = phase == Phase.Argument && gateActive && gateType == GateType.PushSheet && IsPointerOnSheet(pointer, GetVisibleSheetRect(), SheetAngle);

            for (int i = 0; i < workChoiceHover.Length; i++)
                workChoiceHover[i] = phase == Phase.Argument && workSelectionVisible && !animatingPickedWork && GetWorkChoiceHitRect(i).Contains(pointer);

            for (int row = 0; row < designCellHover.Length; row++)
                designCellHover[row] = phase == Phase.MomSees && momSeesStep == MomSeesStep.Corrections && !designCellsResolved[row] && IsPointerInSheetCell(pointer, MomSeesSheetRect, SheetAngle, row, 0);

            RefreshMomRoomHover(pointer);
        }

        private void UpdateOutlineCache()
        {
            if (phase == Phase.PaintWorks)
            {
                if (!brushTaken || hoverBrushJar)
                    BuildOutline(brushJarArt);
                if (!paintLoaded || hoverPalette)
                    BuildOutline(paletteArt);
                if (hoverFolder)
                    BuildOutline(folderClosedArt);
            }
            else if (phase == Phase.Submit && hoverFolder)
            {
                BuildOutline(folderClosedArt);
            }

            if (gateActive && gateType == GateType.Portrait)
                BuildOutline(portraitGateTarget == Character.Nadya ? nadyaArt : momArt);

        }

        private Texture2D GetCachedOutline(Texture2D source)
        {
            if (source == null)
                return null;
            Texture2D cached;
            return outlineCache.TryGetValue(source, out cached) ? cached : null;
        }

        private bool HitSprite(Rect dest, Texture2D tex, Rect uvRect, Vector2 pointer)
        {
            return HitSprite(dest, tex, uvRect, pointer, dest);
        }

        private bool HitSprite(Rect dest, Texture2D tex, Rect uvRect, Vector2 pointer, Rect fallbackRect)
        {
            if (tex == null)
                return fallbackRect.Contains(pointer);
            if (!tex.isReadable)
            {
                WarnUnreadableTexture(tex);
                return fallbackRect.Contains(pointer);
            }
            if (!dest.Contains(pointer))
                return false;

            float localX = Mathf.Clamp01((pointer.x - dest.x) / Mathf.Max(0.001f, dest.width));
            float localY = Mathf.Clamp01((pointer.y - dest.y) / Mathf.Max(0.001f, dest.height));
            float u = uvRect.x + localX * uvRect.width;
            float v = uvRect.y + (1f - localY) * uvRect.height;
            int px = Mathf.Clamp(Mathf.FloorToInt(u * tex.width), 0, tex.width - 1);
            int py = Mathf.Clamp(Mathf.FloorToInt(v * tex.height), 0, tex.height - 1);
            return tex.GetPixel(px, py).a >= 0.1f;
        }

        private Texture2D BuildOutline(Texture2D src)
        {
            if (src == null)
                return null;
            Texture2D cached;
            if (outlineCache.TryGetValue(src, out cached))
                return cached;
            if (!src.isReadable)
            {
                WarnUnreadableTexture(src);
                return null;
            }

            try
            {
                int width = src.width;
                int height = src.height;
                Color32[] source = src.GetPixels32();
                Color32[] result = new Color32[source.Length];
                bool[] opaque = new bool[source.Length];
                int minOpaqueX = width;
                int minOpaqueY = height;
                int maxOpaqueX = -1;
                int maxOpaqueY = -1;
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        int index = y * width + x;
                        if (source[index].a >= 26)
                        {
                            opaque[index] = true;
                            if (x < minOpaqueX) minOpaqueX = x;
                            if (x > maxOpaqueX) maxOpaqueX = x;
                            if (y < minOpaqueY) minOpaqueY = y;
                            if (y > maxOpaqueY) maxOpaqueY = y;
                        }
                    }
                }

                if (maxOpaqueX >= 0)
                {
                    int radius = Mathf.Clamp(outlinePx, 1, 32);
                    int radiusSquared = radius * radius;
                    Color32 color = outlineColor;
                    int startX = Mathf.Max(0, minOpaqueX - radius);
                    int endX = Mathf.Min(width - 1, maxOpaqueX + radius);
                    int startY = Mathf.Max(0, minOpaqueY - radius);
                    int endY = Mathf.Min(height - 1, maxOpaqueY + radius);

                    for (int y = startY; y <= endY; y++)
                    {
                        for (int x = startX; x <= endX; x++)
                        {
                            int index = y * width + x;
                            if (opaque[index])
                                continue;

                            int nearestSquared = int.MaxValue;
                            int minY = Mathf.Max(startY, y - radius);
                            int maxY = Mathf.Min(endY, y + radius);
                            int minX = Mathf.Max(startX, x - radius);
                            int maxX = Mathf.Min(endX, x + radius);
                            for (int ny = minY; ny <= maxY; ny++)
                            {
                                int dy = ny - y;
                                for (int nx = minX; nx <= maxX; nx++)
                                {
                                    int dx = nx - x;
                                    int distanceSquared = dx * dx + dy * dy;
                                    if (distanceSquared > radiusSquared || distanceSquared >= nearestSquared)
                                        continue;
                                    if (opaque[ny * width + nx])
                                    {
                                        nearestSquared = distanceSquared;
                                        if (nearestSquared == 1)
                                            break;
                                    }
                                }
                                if (nearestSquared == 1)
                                    break;
                            }

                            if (nearestSquared != int.MaxValue)
                            {
                                float distance = Mathf.Sqrt(nearestSquared);
                                float falloff = Mathf.Clamp01(1f - distance / (radius + 1f));
                                byte alpha = (byte)Mathf.RoundToInt(color.a * falloff);
                                result[index] = new Color32(color.r, color.g, color.b, alpha);
                            }
                        }
                    }
                }

                Texture2D generated = new Texture2D(width, height, TextureFormat.RGBA32, false);
                generated.name = "Outline_" + src.name;
                generated.filterMode = FilterMode.Bilinear;
                generated.wrapMode = TextureWrapMode.Clamp;
                generated.SetPixels32(result);
                generated.Apply(false, false);
                outlineCache.Add(src, generated);
                return generated;
            }
            catch (System.Exception)
            {
                WarnUnreadableTexture(src);
                return null;
            }
        }

        private void WarnUnreadableTexture(Texture2D texture)
        {
            if (texture == null || unreadableTextureWarnings.Contains(texture))
                return;
            unreadableTextureWarnings.Add(texture);
            Debug.LogWarning("Texture '" + texture.name + "' cannot be read; enable Read/Write to build its outline. Falling back to rectangular highlight.", this);
        }

        private void DrawTextureCoords(Rect rect, Texture2D texture, Rect uv, Color tint)
        {
            if (texture == null)
                return;
            Color old = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(rect, texture, uv, true);
            GUI.color = old;
        }

        private void DrawFallbackHighlight(Rect rect, float alpha)
        {
            Color color = outlineColor;
            color.a *= alpha;
            Border(rect, color, Mathf.Max(1f, outlinePx));
        }

        private float GetPulseAlpha(float speed)
        {
            return 0.825f + 0.175f * Mathf.Sin(bobTime * speed);
        }

        private Rect FitTextureRect(Rect bounds, Texture2D texture, bool alignBottom)
        {
            if (texture == null || texture.width <= 0 || texture.height <= 0)
                return bounds;
            float aspect = (float)texture.width / texture.height;
            float boundsAspect = bounds.width / Mathf.Max(0.001f, bounds.height);
            Rect result;
            if (aspect >= boundsAspect)
            {
                float height = bounds.width / aspect;
                result = new Rect(bounds.x, bounds.y, bounds.width, height);
            }
            else
            {
                float width = bounds.height * aspect;
                result = new Rect(bounds.x + (bounds.width - width) * 0.5f, bounds.y, width, bounds.height);
            }
            result.y = alignBottom ? bounds.yMax - result.height : bounds.y + (bounds.height - result.height) * 0.5f;
            return result;
        }

        private Rect GetPortraitUv(Character character)
        {
            Rect uv = character == Character.Nadya ? nadyaPortraitUv : momPortraitUv;
            if (character == Character.Mom)
                uv = new Rect(uv.x + uv.width, uv.y, -uv.width, uv.height);
            return uv;
        }

        private void OnDestroy()
        {
            if (painted != null)
            {
                if (Application.isPlaying) Destroy(painted);
                else DestroyImmediate(painted);
            }
            foreach (KeyValuePair<Texture2D, Texture2D> entry in outlineCache)
            {
                if (entry.Value == null)
                    continue;
                if (Application.isPlaying)
                    Destroy(entry.Value);
                else
                    DestroyImmediate(entry.Value);
            }
            outlineCache.Clear();
            unreadableTextureWarnings.Clear();
        }

        private void DrawNineSlice(Rect dest, Texture2D tex, Rect srcPx, float cornerSrc, float cornerDest)
        {
            if (tex == null || tex.width <= 0 || tex.height <= 0 || srcPx.width <= 0f || srcPx.height <= 0f)
                return;

            float sourceCorner = Mathf.Clamp(cornerSrc, 0f, Mathf.Min(srcPx.width, srcPx.height) * 0.5f);
            float destinationCorner = Mathf.Clamp(cornerDest, 0f, Mathf.Min(dest.width, dest.height) * 0.5f);

            float sx0 = srcPx.x;
            float sx1 = srcPx.x + sourceCorner;
            float sx2 = srcPx.xMax - sourceCorner;
            float sx3 = srcPx.xMax;

            float sy0 = srcPx.y;
            float sy1 = srcPx.y + sourceCorner;
            float sy2 = srcPx.yMax - sourceCorner;
            float sy3 = srcPx.yMax;

            float dx0 = dest.x;
            float dx1 = dest.x + destinationCorner;
            float dx2 = dest.xMax - destinationCorner;
            float dx3 = dest.xMax;

            float dy0 = dest.y;
            float dy1 = dest.y + destinationCorner;
            float dy2 = dest.yMax - destinationCorner;
            float dy3 = dest.yMax;

            DrawNineSlicePiece(new Rect(dx0, dy0, dx1 - dx0, dy1 - dy0), new Rect(sx0, sy0, sx1 - sx0, sy1 - sy0), tex);
            DrawNineSlicePiece(new Rect(dx1, dy0, dx2 - dx1, dy1 - dy0), new Rect(sx1, sy0, sx2 - sx1, sy1 - sy0), tex);
            DrawNineSlicePiece(new Rect(dx2, dy0, dx3 - dx2, dy1 - dy0), new Rect(sx2, sy0, sx3 - sx2, sy1 - sy0), tex);

            DrawNineSlicePiece(new Rect(dx0, dy1, dx1 - dx0, dy2 - dy1), new Rect(sx0, sy1, sx1 - sx0, sy2 - sy1), tex);
            DrawNineSlicePiece(new Rect(dx1, dy1, dx2 - dx1, dy2 - dy1), new Rect(sx1, sy1, sx2 - sx1, sy2 - sy1), tex);
            DrawNineSlicePiece(new Rect(dx2, dy1, dx3 - dx2, dy2 - dy1), new Rect(sx2, sy1, sx3 - sx2, sy2 - sy1), tex);

            DrawNineSlicePiece(new Rect(dx0, dy2, dx1 - dx0, dy3 - dy2), new Rect(sx0, sy2, sx1 - sx0, sy3 - sy2), tex);
            DrawNineSlicePiece(new Rect(dx1, dy2, dx2 - dx1, dy3 - dy2), new Rect(sx1, sy2, sx2 - sx1, sy3 - sy2), tex);
            DrawNineSlicePiece(new Rect(dx2, dy2, dx3 - dx2, dy3 - dy2), new Rect(sx2, sy2, sx3 - sx2, sy3 - sy2), tex);
        }

        private void DrawNineSlicePiece(Rect dest, Rect sourcePx, Texture2D tex)
        {
            if (dest.width <= 0f || dest.height <= 0f || sourcePx.width <= 0f || sourcePx.height <= 0f)
                return;

            float u = sourcePx.x / tex.width;
            float v = 1f - (sourcePx.y + sourcePx.height) / tex.height;
            Rect uv = new Rect(u, v, sourcePx.width / tex.width, sourcePx.height / tex.height);
            Color old = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(dest, tex, uv, true);
            GUI.color = old;
        }

        private void DrawCardButton(Rect rect, string label, bool emphasized, bool hover)
        {
            Fill(rect, hover ? Cream : (emphasized ? Honey : Panel));
            Border(rect, hover || emphasized ? Honey : new Color(Honey.r, Honey.g, Honey.b, 0.55f), hover || emphasized ? 3f : 2f);
            Text(new Rect(rect.x + 8f, rect.y + 5f, rect.width - 16f, rect.height - 10f), label, buttonStyle, hover ? Ink : (emphasized ? Ink : Cream));
        }

        private void DrawFade()
        {
            if (fade > 0f)
                Fill(Stage, new Color(0.08f, 0.052f, 0.034f, Mathf.Clamp01(fade)));
        }

        private void DrawTexture(Rect rect, Texture2D texture, string label, Color fallback)
        {
            if (texture != null)
            {
                Color old = GUI.color;
                GUI.color = Color.white;
                GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill);
                GUI.color = old;
            }
            else
            {
                Fill(rect, fallback);
                Border(rect, new Color(Honey.r, Honey.g, Honey.b, 0.75f), 1.5f);
                Text(new Rect(rect.x + 8f, rect.y + 8f, rect.width - 16f, rect.height - 16f), label, smallStyle, Ink);
            }
        }

        private void DrawTextureWithAlpha(Rect rect, Texture2D texture, string label, Color alphaColor)
        {
            if (texture != null)
            {
                Color old = GUI.color;
                GUI.color = alphaColor;
                GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill);
                GUI.color = old;
            }
            else
            {
                Fill(rect, new Color(0.84f * alphaColor.r, 0.78f * alphaColor.g, 0.65f * alphaColor.b, alphaColor.a));
                Border(rect, new Color(Honey.r, Honey.g, Honey.b, 0.55f * alphaColor.a), 1.5f);
                Text(new Rect(rect.x + 8f, rect.y + 8f, rect.width - 16f, rect.height - 16f), label, smallStyle, new Color(Ink.r, Ink.g, Ink.b, alphaColor.a));
            }
        }

        private void Fill(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void Border(Rect rect, Color color, float thickness)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
            Fill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        private void Text(Rect rect, string value, GUIStyle style, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.Label(rect, value, style);
            GUI.color = old;
        }

        private static Rect Inset(Rect rect, float amount)
        {
            return new Rect(rect.x + amount, rect.y + amount, Mathf.Max(1f, rect.width - amount * 2f), Mathf.Max(1f, rect.height - amount * 2f));
        }

        private Texture2D GetSketchTexture(int index)
        {
            switch (index)
            {
                case 0: return stillSketch;
                case 1: return streetSketch;
                default: return houseSketch;
            }
        }

        private Texture2D GetColorTexture(int index)
        {
            switch (index)
            {
                case 0: return stillColor;
                case 1: return streetColor;
                default: return houseColor;
            }
        }

        private string GetWorkName(int index)
        {
            switch (index)
            {
                case 0: return "Натюрморт";
                case 1: return "Улица";
                default: return "Дом с окнами";
            }
        }

        private static float EaseInOut(float value)
        {
            return value * value * (3f - 2f * value);
        }

        private static Rect LerpRect(Rect a, Rect b, float t)
        {
            return new Rect(
                Mathf.Lerp(a.x, b.x, t),
                Mathf.Lerp(a.y, b.y, t),
                Mathf.Lerp(a.width, b.width, t),
                Mathf.Lerp(a.height, b.height, t));
        }

        [Header("Комната мамы")]
        [SerializeField] private Texture2D momRoom;
        [SerializeField] private Texture2D calculatorArt; // Используется в окне калькулятора, а не для клика по фону.

        // Контуры заданы по исходному фону комнаты 1280x720.
        // Фон растягивается на игровую область 1600x900, поэтому координаты
        // автоматически масштабируются вместе с ним.
        private const float MomRoomSourceWidth = 1280f;
        private const float MomRoomSourceHeight = 720f;
        private static readonly Vector2[] MomRoomPhoneContour =
        {
            new Vector2(55f, 391f), new Vector2(61f, 381f), new Vector2(73f, 375f),
            new Vector2(88f, 370f), new Vector2(92f, 362f), new Vector2(102f, 356f),
            new Vector2(137f, 353f), new Vector2(154f, 356f), new Vector2(169f, 365f),
            new Vector2(178f, 377f), new Vector2(181f, 399f), new Vector2(173f, 411f),
            new Vector2(157f, 417f), new Vector2(113f, 418f), new Vector2(91f, 412f),
            new Vector2(73f, 409f), new Vector2(60f, 402f)
        };
        private static readonly Vector2[] MomRoomCalculatorContour =
        {
            new Vector2(617f, 395f), new Vector2(620f, 372f), new Vector2(631f, 362f),
            new Vector2(645f, 358f), new Vector2(648f, 341f), new Vector2(653f, 328f),
            new Vector2(669f, 326f), new Vector2(680f, 340f), new Vector2(682f, 353f),
            new Vector2(695f, 357f), new Vector2(701f, 371f), new Vector2(703f, 391f),
            new Vector2(693f, 402f), new Vector2(632f, 407f), new Vector2(621f, 402f)
        };
        private static readonly Vector2[] MomRoomBrochuresContour =
        {
            new Vector2(763f, 397f), new Vector2(769f, 389f), new Vector2(780f, 384f),
            new Vector2(795f, 387f), new Vector2(854f, 397f), new Vector2(864f, 405f),
            new Vector2(862f, 413f), new Vector2(851f, 419f), new Vector2(784f, 416f),
            new Vector2(766f, 408f)
        };

        private static readonly Rect MomRoomProgramCloseRect = new Rect(1410f, 90f, 110f, 48f);
        private static readonly Rect MomRoomCalculatorCloseRect = new Rect(1410f, 90f, 110f, 48f);
        private static readonly Rect MomRoomCalculatorPanelRect = new Rect(70f, 65f, 1460f, 770f);
        private static readonly Rect MomRoomCalculatorDisplayRect = new Rect(930f, 155f, 350f, 76f);
        private static readonly Rect MomRoomCalculatorTapeRect = new Rect(930f, 250f, 350f, 455f);

        private static readonly string[] MomRoomEconomyTagNames =
        {
            "Общежитие",
            "Еда",
            "Проезд",
            "Учебники"
        };

        private static readonly int[] MomRoomEconomyTagAmounts = { 40, 220, 30, 25 };

        private static readonly string[] MomRoomDesignTagNames =
        {
            "Общежитие",
            "Еда",
            "Проезд",
            "Материалы",
            "Программа для рисования",
            "Планшет",
            "Ноутбук"
        };

        private static readonly int[] MomRoomDesignTagAmounts = { 0, 220, 30, 60, 90, 1100, 1800 };

        private readonly bool[] momRoomEconomyEntered = new bool[4];
        private readonly bool[] momRoomDesignEntered = new bool[7];
        private readonly List<string> momRoomEconomyTape = new List<string>();
        private readonly List<string> momRoomDesignTape = new List<string>();
        private readonly Queue<(string speaker, string text)> momRoomDialogueQueue = new Queue<(string speaker, string text)>();

        private bool momRoomProgramOverlayOpen;
        private bool momRoomCalculatorOpen;
        private bool momRoomBrochuresDone;
        private bool momRoomPhoneDone;
        private bool momRoomCalculatorDone;
        private bool momRoomActivitiesRemarkStarted;
        private bool momRoomShowSheet;
        private bool momRoomCalculatorDialogueStarted;
        private bool momRoomDesignDormUnknown;
        private int momRoomEconomyTotal;
        private int momRoomDesignTotal;

        private bool hoverMomRoomCalculator;
        private bool hoverMomRoomPhone;
        private bool hoverMomRoomBrochures;

        private AudioSource momRoomAudioSource;
        private Action momRoomDialogueDone;

        private void EnterMomRoom()
        {
            activeCharacter = Character.Mom;
            momRoomProgramOverlayOpen = false;
            momRoomCalculatorOpen = false;
            momRoomBrochuresDone = false;
            momRoomPhoneDone = false;
            momRoomCalculatorDone = false;
            momRoomActivitiesRemarkStarted = false;
            momRoomShowSheet = false;
            momRoomCalculatorDialogueStarted = false;
            momRoomDesignDormUnknown = false;
            momRoomEconomyTotal = 0;
            momRoomDesignTotal = 0;
            hoverMomRoomCalculator = false;
            hoverMomRoomPhone = false;
            hoverMomRoomBrochures = false;
            momRoomDialogueQueue.Clear();
            momRoomDialogueDone = null;

            selectedProgram = -1;
            attachedProgramCount = 0;
            programsDialogueShown = false;
            showArgumentChoices = false;
            for (int i = 0; i < programAttached.Length; i++)
                programAttached[i] = false;
            for (int i = 0; i < momRoomEconomyEntered.Length; i++)
                momRoomEconomyEntered[i] = false;
            for (int i = 0; i < momRoomDesignEntered.Length; i++)
                momRoomDesignEntered[i] = false;
            momRoomEconomyTape.Clear();
            momRoomDesignTape.Clear();

            SetNotice(string.Empty);
            SayLines(null, ("", "Тем временем мама сидит над расчётами."));
        }

        private void DrawMomRoom()
        {
            DrawMomRoomScene();
            DrawMomRoomQuest();

            if (momRoomProgramOverlayOpen)
            {
                Fill(Stage, new Color(0.025f, 0.018f, 0.012f, 0.68f));
                DrawMomRoomQuest();
                DrawMomAnalysisOverlay();
                DrawCardButton(MomRoomProgramCloseRect, "Закрыть", false, MomRoomProgramCloseRect.Contains(pointerPosition));
            }
            else if (momRoomCalculatorOpen)
            {
                DrawCalculatorOverlay();
                DrawMomRoomQuest();
            }
            else if (momRoomShowSheet)
            {
                DrawSheet(ProgramSheetRect, SheetAngle);
                if (showArgumentChoices)
                    DrawArgumentChoiceButtons();
            }

            DrawNotice();
            DrawDialogue();
        }

        private void DrawMomRoomScene()
        {
            // Мама и все три предмета уже нарисованы на фоне комнаты.
            // Повторно накладываем только тонкий контур наведённого предмета.
            DrawTexture(Stage, momRoom, "Комната мамы", new Color(0.28f, 0.23f, 0.18f));

            bool canUseObjects = !momRoomProgramOverlayOpen && !momRoomCalculatorOpen && !showArgumentChoices && !dialogueVisible;
            if (canUseObjects && hoverMomRoomPhone)
                DrawMomRoomObjectContour(MomRoomPhoneContour);
            if (canUseObjects && hoverMomRoomCalculator)
                DrawMomRoomObjectContour(MomRoomCalculatorContour);
            if (canUseObjects && hoverMomRoomBrochures)
                DrawMomRoomObjectContour(MomRoomBrochuresContour);
        }

        private void DrawMomRoomObjectContour(Vector2[] sourceContour)
        {
            if (sourceContour == null || sourceContour.Length < 3)
                return;

            float pulse = GetPulseAlpha(2.1f);
            Color glow = outlineColor;
            glow.a *= 0.24f * pulse;
            Color edge = outlineColor;
            edge.a *= 0.95f * pulse;

            for (int i = 0; i < sourceContour.Length; i++)
            {
                Vector2 a = MomRoomSourceToStage(sourceContour[i]);
                Vector2 b = MomRoomSourceToStage(sourceContour[(i + 1) % sourceContour.Length]);
                DrawMomRoomContourSegment(a, b, 8f, glow);
                DrawMomRoomContourSegment(a, b, 3f, edge);
            }
        }

        private void DrawMomRoomContourSegment(Vector2 a, Vector2 b, float thickness, Color color)
        {
            Vector2 difference = b - a;
            float length = difference.magnitude;
            if (length <= 0.01f)
                return;

            Vector2 center = (a + b) * 0.5f;
            float angle = Mathf.Atan2(difference.y, difference.x) * Mathf.Rad2Deg;
            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.matrix = oldMatrix
                * Matrix4x4.TRS(new Vector3(center.x, center.y, 0f), Quaternion.Euler(0f, 0f, angle), Vector3.one)
                * Matrix4x4.TRS(new Vector3(-center.x, -center.y, 0f), Quaternion.identity, Vector3.one);
            Fill(new Rect(center.x - length * 0.5f, center.y - thickness * 0.5f, length, thickness), color);
            GUI.matrix = oldMatrix;
        }

        private Vector2 MomRoomSourceToStage(Vector2 sourcePoint)
        {
            return new Vector2(sourcePoint.x / MomRoomSourceWidth * Width, sourcePoint.y / MomRoomSourceHeight * Height);
        }

        private void DrawMomRoomQuest()
        {
            string brochuresLine = momRoomBrochuresDone
                ? "✓ Брошюры изучены"
                : "○ Брошюры " + attachedProgramCount + "/3";
            string phoneLine = momRoomPhoneDone ? "✓ Звонок сделан" : "○ Позвонить в общежитие";
            string calculatorLine = momRoomCalculatorDone ? "✓ Расходы посчитаны" : "○ Посчитать расходы";
            DrawQuest("Расчёты мамы", new string[] { brochuresLine, phoneLine, calculatorLine });
        }

        private void UpdateMomRoom(Vector2 pointer, bool click)
        {
            if (momRoomProgramOverlayOpen)
            {
                if (click && MomRoomProgramCloseRect.Contains(pointer))
                {
                    momRoomProgramOverlayOpen = false;
                    selectedProgram = -1;
                    SetNotice("Мама возвращается к расчётам.");
                    return;
                }

                int previousAttachedCount = attachedProgramCount;
                UpdateMom(pointer, click);
                if (attachedProgramCount > previousAttachedCount)
                    PlayMomRoomSound("Paper");
                return;
            }

            if (momRoomCalculatorOpen)
            {
                UpdateMomRoomCalculator(pointer, click);
                return;
            }

            if (showArgumentChoices)
            {
                UpdateMom(pointer, click);
                return;
            }

            if (!click || dialogueVisible)
                return;

            if (HitMomRoomContour(MomRoomBrochuresContour, pointer))
            {
                if (momRoomBrochuresDone)
                {
                    SetNotice("Все три программы уже изучены.");
                    return;
                }

                momRoomProgramOverlayOpen = true;
                selectedProgram = -1;
                PlayMomRoomSound("Paper");
                SetNotice("Сравни три программы и прикрепи сведения к листу.");
                return;
            }

            if (HitMomRoomContour(MomRoomPhoneContour, pointer))
            {
                if (momRoomPhoneDone)
                {
                    SetNotice("Мама уже звонила в общежитие.");
                    return;
                }

                PlayMomRoomSound("Phone");
                StartMomRoomPhoneCall();
                return;
            }

            if (HitMomRoomContour(MomRoomCalculatorContour, pointer))
            {
                if (momRoomCalculatorDone)
                {
                    SetNotice("Расходы уже посчитаны.");
                    return;
                }

                momRoomCalculatorOpen = true;
                PlayMomRoomSound("Paper");
                SetNotice("Заполни обе колонки расходов.");
            }
        }

        private bool HitMomRoomContour(Vector2[] sourceContour, Vector2 pointer)
        {
            if (sourceContour == null || sourceContour.Length < 3)
                return false;

            // Сначала проверяем попадание рядом с самой линией контура,
            // затем используем правило нечётного числа пересечений.
            bool inside = false;
            const float edgeTolerance = 3.5f;
            for (int i = 0, j = sourceContour.Length - 1; i < sourceContour.Length; j = i++)
            {
                Vector2 a = MomRoomSourceToStage(sourceContour[j]);
                Vector2 b = MomRoomSourceToStage(sourceContour[i]);
                if (DistanceToSegment(pointer, a, b) <= edgeTolerance)
                    return true;

                bool crosses = (a.y > pointer.y) != (b.y > pointer.y);
                if (crosses)
                {
                    float intersectionX = (b.x - a.x) * (pointer.y - a.y) / (b.y - a.y) + a.x;
                    if (pointer.x < intersectionX)
                        inside = !inside;
                }
            }
            return inside;
        }

        private float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSquared = ab.sqrMagnitude;
            if (lengthSquared <= 0.0001f)
                return Vector2.Distance(point, a);
            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSquared);
            Vector2 closest = a + ab * t;
            return Vector2.Distance(point, closest);
        }

        private void RefreshMomRoomHover(Vector2 pointer)
        {
            bool roomActive = phase == Phase.MomRoom && !momRoomProgramOverlayOpen && !momRoomCalculatorOpen && !showArgumentChoices && !dialogueVisible;
            hoverMomRoomCalculator = roomActive && HitMomRoomContour(MomRoomCalculatorContour, pointer);
            hoverMomRoomPhone = roomActive && HitMomRoomContour(MomRoomPhoneContour, pointer);
            hoverMomRoomBrochures = roomActive && HitMomRoomContour(MomRoomBrochuresContour, pointer);
        }

        private void StartMomRoomPhoneCall()
        {
            SayLines(() =>
            {
                momRoomPhoneDone = true;
                CheckMomRoomActivities();
                SetNotice("Звонок завершён.");
            },
                ("Мама", "Алло, это общежитие? Я по поводу экономики."),
                ("Голос в трубке", "Заявление принесите, комнаты есть. Порядок заселения на сайте."),
                ("", "Мама набирает другой номер. Долгие гудки."),
                ("Голос в трубке", "Приёмная работает до пяти. Позвоните завтра."),
                ("Мама", "Опять не дозвонилась."));
        }

        private void OnMomRoomProgramsCompleted()
        {
            momRoomBrochuresDone = true;
            momRoomProgramOverlayOpen = false;
            selectedProgram = -1;
            SetNotice("Три программы изучены.");
            CheckMomRoomActivities();
        }

        private void CheckMomRoomActivities()
        {
            if (momRoomActivitiesRemarkStarted || !momRoomBrochuresDone || !momRoomPhoneDone || !momRoomCalculatorDone)
                return;

            momRoomActivitiesRemarkStarted = true;
            momRoomShowSheet = true;
            PlayMomRoomSound("Paper");
            SayLines(() =>
            {
                showArgumentChoices = true;
                SetNotice("Выбери, с какого аргумента мама начнёт разговор.");
            }, ("", "Мама обводит экономику красным."));
        }

        private void OnMomRoomArgumentChosen()
        {
            showArgumentChoices = false;
            momRoomShowSheet = true;
            PlayMomRoomSound("Paper");
            SayLines(() => TransitionTo(Phase.Argument), ("", "Мама берёт свой лист и идёт к Наде."));
        }

        private void MomRoomDevSkip()
        {
            ChosenArgument = 0;
            attachedProgramCount = 3;
            for (int i = 0; i < programAttached.Length; i++)
                programAttached[i] = true;
            momRoomBrochuresDone = true;
            momRoomPhoneDone = true;
            momRoomCalculatorDone = true;
            momRoomProgramOverlayOpen = false;
            momRoomCalculatorOpen = false;
            momRoomShowSheet = true;
            showArgumentChoices = false;
            momRoomDialogueQueue.Clear();
            momRoomDialogueDone = null;
            TransitionTo(Phase.Argument);
        }

        private void SayLines(Action done, params (string speaker, string text)[] lines)
        {
            momRoomDialogueQueue.Clear();
            if (lines != null)
            {
                for (int i = 0; i < lines.Length; i++)
                    momRoomDialogueQueue.Enqueue(lines[i]);
            }

            momRoomDialogueDone = done;
            AdvanceMomRoomDialogue();
        }

        private void AdvanceMomRoomDialogue()
        {
            if (momRoomDialogueQueue.Count > 0)
            {
                (string speaker, string text) line = momRoomDialogueQueue.Dequeue();
                StartDialogue(line.speaker, line.text, DialogueNext.Custom);
                return;
            }

            Action done = momRoomDialogueDone;
            momRoomDialogueDone = null;
            if (done != null)
                done();
        }

        private void DrawCalculatorOverlay()
        {
            Fill(Stage, new Color(0.025f, 0.018f, 0.012f, 0.73f));
            Fill(MomRoomCalculatorPanelRect, Panel);
            Border(MomRoomCalculatorPanelRect, Honey, 3f);
            Text(new Rect(105f, 88f, 800f, 52f), "Расходы за первый месяц", titleStyle, Cream);
            DrawCardButton(MomRoomCalculatorCloseRect, "Закрыть", false, MomRoomCalculatorCloseRect.Contains(pointerPosition));

            Text(new Rect(115f, 155f, 370f, 36f), "Экономика", bodyStyle, Cream);
            Text(new Rect(520f, 155f, 370f, 36f), "Графический дизайн", bodyStyle, Cream);

            for (int i = 0; i < MomRoomEconomyTagNames.Length; i++)
                DrawMomRoomPriceTag(0, i);
            for (int i = 0; i < MomRoomDesignTagNames.Length; i++)
                DrawMomRoomPriceTag(1, i);

            Fill(MomRoomCalculatorDisplayRect, new Color(0.88f, 0.91f, 0.82f));
            Border(MomRoomCalculatorDisplayRect, new Color(0.34f, 0.40f, 0.31f), 2f);
            string economyDisplay = momRoomEconomyTotal.ToString() + (AllMomRoomEconomyTagsEntered() ? " ₽" : " ₽ ...");
            string designDisplay = momRoomDesignTotal.ToString() + (momRoomDesignDormUnknown ? " + ?" : string.Empty);
            if (AllMomRoomDesignTagsEntered())
                designDisplay = "3300 + ?";
            Text(new Rect(MomRoomCalculatorDisplayRect.x + 14f, MomRoomCalculatorDisplayRect.y + 8f, MomRoomCalculatorDisplayRect.width - 28f, 27f), "Экономика: " + economyDisplay, smallStyle, new Color(0.15f, 0.24f, 0.17f));
            Text(new Rect(MomRoomCalculatorDisplayRect.x + 14f, MomRoomCalculatorDisplayRect.y + 39f, MomRoomCalculatorDisplayRect.width - 28f, 27f), "Дизайн: " + designDisplay, smallStyle, new Color(0.15f, 0.24f, 0.17f));

            Fill(MomRoomCalculatorTapeRect, new Color(0.96f, 0.93f, 0.82f));
            Border(MomRoomCalculatorTapeRect, new Color(0.48f, 0.42f, 0.31f), 2f);
            Text(new Rect(MomRoomCalculatorTapeRect.x + 14f, MomRoomCalculatorTapeRect.y + 8f, MomRoomCalculatorTapeRect.width - 28f, 30f), "ЛЕНТА РАСЧЁТОВ", sheetHeaderStyle, new Color(0.18f, 0.25f, 0.19f));
            Text(new Rect(MomRoomCalculatorTapeRect.x + 14f, MomRoomCalculatorTapeRect.y + 44f, MomRoomCalculatorTapeRect.width - 28f, 390f), BuildMomRoomTapeText(), smallStyle, new Color(0.18f, 0.22f, 0.17f));

            Rect calculatorDisplayArtRect = new Rect(1320f, 205f, 165f, 445f);
            DrawTexture(calculatorDisplayArtRect, calculatorArt, "Калькулятор", new Color(0.30f, 0.33f, 0.30f));
        }

        private void DrawMomRoomPriceTag(int column, int index)
        {
            bool isEconomy = column == 0;
            bool entered = isEconomy ? momRoomEconomyEntered[index] : momRoomDesignEntered[index];
            Rect rect = GetMomRoomPriceTagRect(column, index);
            bool hovered = rect.Contains(pointerPosition) && !entered && !momRoomCalculatorDialogueStarted;
            Fill(rect, entered ? new Color(0.20f, 0.30f, 0.21f, 0.94f) : Panel);
            Border(rect, hovered ? Honey : (entered ? ClearGreen : new Color(Honey.r, Honey.g, Honey.b, 0.48f)), hovered ? 3f : 1.5f);

            string name = isEconomy ? MomRoomEconomyTagNames[index] : MomRoomDesignTagNames[index];
            string amount;
            Color amountColor = entered ? ClearGreen : Cream;
            if (!isEconomy && index == 0)
            {
                amount = "?";
                amountColor = new Color(0.75f, 0.17f, 0.14f);
            }
            else
            {
                int value = isEconomy ? MomRoomEconomyTagAmounts[index] : MomRoomDesignTagAmounts[index];
                amount = value.ToString() + " ₽";
            }

            Text(new Rect(rect.x + 12f, rect.y + 5f, rect.width - 110f, rect.height - 10f), name, smallStyle, entered ? ClearGreen : Cream);
            Text(new Rect(rect.xMax - 105f, rect.y + 5f, 92f, rect.height - 10f), entered ? "добавлено" : amount, centeredSmallStyle, amountColor);
        }

        private Rect GetMomRoomPriceTagRect(int column, int index)
        {
            if (column == 0)
                return new Rect(110f, 205f + index * 103f, 370f, 76f);
            return new Rect(515f, 205f + index * 67f, 375f, 58f);
        }

        private string BuildMomRoomTapeText()
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("Экономика:");
            for (int i = 0; i < momRoomEconomyTape.Count; i++)
                builder.Append("  ").AppendLine(momRoomEconomyTape[i]);
            if (AllMomRoomEconomyTagsEntered())
                builder.AppendLine("Итого: 315 ₽");

            builder.AppendLine();
            builder.AppendLine("Графический дизайн:");
            for (int i = 0; i < momRoomDesignTape.Count; i++)
                builder.Append("  ").AppendLine(momRoomDesignTape[i]);
            if (AllMomRoomDesignTagsEntered())
                builder.AppendLine("Итого: 3300 ₽ + ?");
            return builder.ToString();
        }

        private void UpdateMomRoomCalculator(Vector2 pointer, bool click)
        {
            if (!click)
                return;

            if (MomRoomCalculatorCloseRect.Contains(pointer))
            {
                momRoomCalculatorOpen = false;
                SetNotice("Мама возвращается к расчётам.");
                return;
            }

            if (momRoomCalculatorDialogueStarted)
                return;

            for (int i = 0; i < MomRoomEconomyTagNames.Length; i++)
            {
                if (!momRoomEconomyEntered[i] && GetMomRoomPriceTagRect(0, i).Contains(pointer))
                {
                    momRoomEconomyEntered[i] = true;
                    momRoomEconomyTotal += MomRoomEconomyTagAmounts[i];
                    momRoomEconomyTape.Add(MomRoomEconomyTagNames[i] + " — " + MomRoomEconomyTagAmounts[i] + " ₽");
                    PlayMomRoomSound("Paper");
                    TryCompleteMomRoomCalculator();
                    return;
                }
            }

            for (int i = 0; i < MomRoomDesignTagNames.Length; i++)
            {
                if (!momRoomDesignEntered[i] && GetMomRoomPriceTagRect(1, i).Contains(pointer))
                {
                    momRoomDesignEntered[i] = true;
                    if (i == 0)
                    {
                        momRoomDesignDormUnknown = true;
                        momRoomDesignTape.Add("Общежитие — ?");
                    }
                    else
                    {
                        momRoomDesignTotal += MomRoomDesignTagAmounts[i];
                        momRoomDesignTape.Add(MomRoomDesignTagNames[i] + " — " + MomRoomDesignTagAmounts[i] + " ₽");
                    }
                    PlayMomRoomSound("Paper");
                    TryCompleteMomRoomCalculator();
                    return;
                }
            }
        }

        private void TryCompleteMomRoomCalculator()
        {
            if (momRoomCalculatorDialogueStarted || !AllMomRoomEconomyTagsEntered() || !AllMomRoomDesignTagsEntered())
                return;

            momRoomCalculatorDialogueStarted = true;
            SayLines(() =>
            {
                momRoomCalculatorOpen = false;
                momRoomCalculatorDone = true;
                SetNotice("Расходы посчитаны.");
                CheckMomRoomActivities();
            },
                ("Мама", "Триста пятнадцать против трёх тысяч трёхсот."),
                ("Мама", "И это без общежития."));
        }

        private bool AllMomRoomEconomyTagsEntered()
        {
            for (int i = 0; i < momRoomEconomyEntered.Length; i++)
            {
                if (!momRoomEconomyEntered[i])
                    return false;
            }
            return true;
        }

        private bool AllMomRoomDesignTagsEntered()
        {
            for (int i = 0; i < momRoomDesignEntered.Length; i++)
            {
                if (!momRoomDesignEntered[i])
                    return false;
            }
            return momRoomDesignDormUnknown;
        }

        private void PlayMomRoomSound(string clipName)
        {
            if (momRoomAudioSource == null)
            {
                momRoomAudioSource = GetComponent<AudioSource>();
                if (momRoomAudioSource == null)
                    momRoomAudioSource = gameObject.AddComponent<AudioSource>();
                momRoomAudioSource.playOnAwake = false;
            }

            AudioClip clip = Resources.Load<AudioClip>("Foley/" + clipName);
            if (clip != null)
                momRoomAudioSource.PlayOneShot(clip);
        }


    }
}
