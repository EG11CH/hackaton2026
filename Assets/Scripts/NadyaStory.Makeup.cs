using System.Collections.Generic;
using UnityEngine;

namespace SNimiYaDoma
{
    public sealed partial class NadyaStory
    {
        private enum MakeupStep { Palette, Intro, Reference, Apply, Reveal, Outfit, Phone, DevelopingPhoto, PhotoReview }
        private enum Cosmetic { Foundation, Concealer, Blush, Shadow, Lipstick, Liner, Lashes }

        private sealed class CosmeticOption
        {
            public readonly string Name;
            public readonly Color Tint;

            public CosmeticOption(string name, uint rgb, float alpha = 1)
            {
                Name = name;
                Tint = new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);
            }
        }

        [SerializeField] private Texture2D mirrorIllustration;
        [SerializeField] private Texture2D makeupNadyaArt;
        [SerializeField] private Texture2D makeupReferenceArt;
        [SerializeField] private Texture2D makeupToolArt;

        private static readonly string[] CosmeticNames =
            { "Тон", "Консилер", "Румяна", "Тени", "Помада", "Подводка", "Ресницы" };
        private static readonly CosmeticOption[][] Options =
        {
            new[] { new CosmeticOption("Лёгкий тон", 0xf6c29d, 0.21f) },
            new[] { new CosmeticOption("Светлый", 0xffd9ba, 0.53f) },
            new[] { new CosmeticOption("Персиковые", 0xea794f, 0.58f), new CosmeticOption("Розовые", 0xd95176, 0.52f) },
            new[] { new CosmeticOption("Бежевые", 0xab784e, 0.77f), new CosmeticOption("Лиловые", 0x9a619f, 0.77f),
                new CosmeticOption("Дымчатые", 0x58526b, 0.78f) },
            new[] { new CosmeticOption("Коралловая", 0xc65347, 0.82f), new CosmeticOption("Пыльно-розовая", 0x9a5064, 0.78f),
                new CosmeticOption("Ягодная", 0x802046, 0.85f) },
            new[] { new CosmeticOption("Тонкая коричневая", 0x643a2d), new CosmeticOption("Чёрная стрелка", 0x241920) },
            new[] { new CosmeticOption("Естественные", 0x5b3931), new CosmeticOption("К уголкам", 0x3e2830),
                new CosmeticOption("Объёмные", 0x241920) }
        };

        private static readonly string[] ReferenceNames = { "Тёплый", "Лиловый", "Вечерний" };
        private static readonly int[][] ReferenceLooks =
        {
            new[] { 0, 0, 0, 0, 0, 0, 0 },
            new[] { 0, 0, 1, 1, 1, 1, 1 },
            new[] { 0, 0, 1, 2, 2, 1, 2 }
        };
        private static readonly Rect[,] ReferenceColorZones =
        {
            { new Rect(0.24f, 0.506f, 0.18f, 0.086f), new Rect(0.274f, 0.379f, 0.163f, 0.054f),
                new Rect(0.403f, 0.607f, 0.190f, 0.046f) },
            { new Rect(0.19f, 0.502f, 0.176f, 0.089f), new Rect(0.257f, 0.381f, 0.164f, 0.061f),
                new Rect(0.397f, 0.612f, 0.190f, 0.047f) },
            { new Rect(0.163f, 0.517f, 0.198f, 0.090f), new Rect(0.225f, 0.378f, 0.201f, 0.063f),
                new Rect(0.409f, 0.616f, 0.195f, 0.046f) }
        };
        private static readonly float[] ReferenceShadowStrength = { 0.24f, 0.49f, 0.64f };
        private const float PigmentRevealTime = 0.24f;
        private const float ApplicationFeedbackTime = 1.15f;
        private const float LenaAsideTime = 4.2f;
        private const float ShutterTime = 0.55f;
        private const float FeedTime = 0.85f;
        private const float PhotoDevelopmentTime = FeedTime + 3.25f;
        private static readonly Rect ReplayPhoto = new Rect(618, 689, 364, 54);

        private static readonly string[] ZoneHints =
            { "на лицо", "под глазами", "на скулы", "на веки", "на губы", "на верхнее веко", "на ресницы" };

        private static readonly Rect[] FaceZones =
        {
            new Rect(0.18f, 0.19f, 0.62f, 0.70f),
            new Rect(0.252f, 0.512f, 0.143f, 0.052f),
            new Rect(0.228f, 0.572f, 0.156f, 0.084f),
            new Rect(0.243f, 0.423f, 0.143f, 0.035f),
            new Rect(0.394f, 0.710f, 0.218f, 0.058f),
            new Rect(0.235f, 0.448f, 0.160f, 0.052f),
            new Rect(0.222f, 0.435f, 0.179f, 0.060f)
        };
        private static readonly Rect MirrorFrame = new Rect(153, 94, 516, 552);
        private static readonly Rect MirrorFace = new Rect(207, 135, 407, 512);
        private static readonly Vector2 NadyaPortraitSize = new Vector2(1119, 1406);
        private static readonly Rect FaceCropPixels = new Rect(0, 0, 342, 430);

        // These paths follow the skin boundary and upper eyelids in MakeupNadya.png.
        private static readonly Vector2[] FoundationPath =
        {
            FacePoint(471, 301), FacePoint(505, 284), FacePoint(549, 296), FacePoint(576, 306),
            FacePoint(611, 284), FacePoint(643, 287), FacePoint(676, 336), FacePoint(686, 424),
            FacePoint(674, 509), FacePoint(708, 555), FacePoint(778, 607), FacePoint(852, 667),
            FacePoint(870, 717), FacePoint(861, 865), FacePoint(829, 990), FacePoint(752, 1116),
            FacePoint(631, 1207), FacePoint(571, 1233), FacePoint(526, 1226), FacePoint(428, 1166),
            FacePoint(312, 1064), FacePoint(250, 945), FacePoint(222, 833), FacePoint(220, 709),
            FacePoint(248, 658), FacePoint(334, 586), FacePoint(427, 507), FacePoint(453, 417)
        };

        private static readonly Vector2[][] UpperLids =
        {
            new[] { FacePoint(466, 709), FacePoint(381, 608), FacePoint(253, 674) },
            new[] { FacePoint(643, 712), FacePoint(732, 608), FacePoint(855, 674) }
        };

        private static readonly Rect ReferenceThumbnail = new Rect(816, 63, 174, 215);
        private static readonly Rect ReferenceMiddle = new Rect(897, 64, 158, 198);
        private static readonly Rect ReferenceBack = new Rect(956, 74, 158, 198);
        private static readonly Rect[] TableTools =
        {
            new Rect(814, 309, 158, 123), new Rect(978, 353, 155, 120),
            new Rect(1154, 302, 141, 109), new Rect(1334, 334, 156, 121),
            new Rect(836, 479, 152, 118), new Rect(1001, 494, 151, 117),
            new Rect(1167, 471, 152, 118), new Rect(1336, 496, 152, 118)
        };
        private static readonly float[] ToolAngles = { -9, 8, -4, 8, -10, -19, 9, -7 };
        private const float ReferenceFrontAngle = -5;
        private const float ReferenceMiddleAngle = 6;
        private const float ReferenceBackAngle = 12;
        private static readonly Rect FinishMakeup = new Rect(1285, 800, 227, 49);
        private static readonly Color DeskPaper = new Color(0.94f, 0.84f, 0.70f);
        private static readonly Color DeskPaperShade = new Color(0.74f, 0.55f, 0.39f);
        private static readonly Color DeskInk = new Color(0.24f, 0.16f, 0.18f);
        private static readonly Color DeskAccent = new Color(0.26f, 0.40f, 0.34f);
        private static readonly Rect ReviewedPrint = new Rect(548, 47, 504, 630);
        private static readonly Rect ExitPhoto = new Rect(618, 759, 364, 58);

        private MakeupStep makeupStep;
        private int referenceLook = -1;
        private static readonly Rect EnlargeReference = new Rect(1174, 201, 145, 44);
        private static readonly Rect SwitchReference = new Rect(1329, 201, 155, 44);
        private static readonly Rect UndoMakeup = new Rect(788, 800, 227, 49);
        private readonly Stack<(int tool, int previous)> makeupHistory = new Stack<(int, int)>();
        private int activeCosmetic;
        private bool holdingTool;
        private int activeOption;
        private bool referencePreview;
        private bool gaveZoneHint;
        private bool gaveProgressAside;
        private bool gaveReferenceAside;
        private int lipstickRevisions;
        private string lenaAside;
        private float lenaAsideUntil;
        private static readonly Rect ReplayFromPocket = new Rect(618, 821, 364, 54);
        private bool replayFromPocket;
        private float photoElapsed;
        private int lastPhotoFrame;
        private Texture2D cosmeticBrush;
        private Texture2D foundationBrush;
        private Texture2D mirrorGlass;
        private Texture2D shadowLayer;
        private int wipedLipstick = -1;
        private AudioClip makeupTap;
        private int lastAppliedCosmetic = -1;
        private float lastApplicationTime;
        private readonly float[] toolLift = new float[CosmeticNames.Length + 1];
        private readonly float[] revealUntil = new float[CosmeticNames.Length];
        private readonly Texture2D[] targetLayers = new Texture2D[CosmeticNames.Length];
        private readonly Texture2D[] linerLayers = new Texture2D[2];
        private readonly Texture2D[] lashLayers = new Texture2D[3];
        private int[] appliedLook = { -1, -1, -1, -1, -1, -1, -1 };

        private void EnterMakeup()
        {
            StoryMusic.SetScene(true);
            view = View.Makeup;
            makeupStep = MakeupStep.Palette;
            Say(() =>
            {
                makeupStep = MakeupStep.Intro;
                Say(() => makeupStep = MakeupStep.Reference,
                    new DialogueLine("Надя", "Это просто ужас, я выгляжу отвратительно! А вдруг я не понравлюсь Артёму!"),
                    new DialogueLine("Лена", "Надь, вы просто гулять идёте. Ты чего так завелась?"),
                    new DialogueLine("Надя", "Да ты вообще меня не понимаешь! Я вся отёкшая, у меня круги под глазами, и вообще! Да я даже не знаю, что ему скажу, когда увижу!"),
                    new DialogueLine("Лена", "Прости, Надюш. Садись за стол, выдохни. Я рядом, сейчас помогу тебе накраситься."),
                    new DialogueLine("Надя", "Спасибо. А то у меня уже руки трясутся."),
                    new DialogueLine("Лена", "Давай. Я нашла три варианта макияжа. Покажи, какой тебе нравится."));
            }, new DialogueLine("Надя про себя", "Я Лену тогда позвала так, будто у нас дома пожар."));
        }

        private static int CountApplied(int[] look)
        {
            int count = 0;
            foreach (int option in look)
                if (option >= 0)
                    count++;
            return count;
        }

        private static int MatchPercent(int[] look, int[] reference)
        {
            int matches = 0;
            for (int i = 0; i < reference.Length; i++)
                if (look[i] == reference[i])
                    matches++;
            return Mathf.RoundToInt(matches * 100f / reference.Length);
        }

        private void UpdateMakeup(Vector2 pointer)
        {
            if (makeupStep == MakeupStep.Outfit)
            {
                if (ClickPressed()) ClickOutfit(pointer);
                if (closingPin && MouseReleased())
                {
                    if (PinEnd.Contains(pointer)) ClickOutfit(pointer);
                    else closingPin = false;
                }
                return;
            }
            int hoveredTool = makeupStep == MakeupStep.Apply && !referencePreview ? ToolAt(pointer) : -1;
            for (int i = 0; i < toolLift.Length; i++)
            {
                bool onTable = i == Options.Length ? appliedLook[activeCosmetic] >= 0
                    : !holdingTool || i != activeCosmetic;
                bool hovered = onTable && i == hoveredTool && !LockedTool(i);
                toolLift[i] = Mathf.MoveTowards(toolLift[i], hovered ? 1 : 0, Time.unscaledDeltaTime * 10);
            }

            if (ClickPressed())
                HandleMakeupClick(pointer);
        }

        private void HandleMakeupClick(Vector2 pointer)
        {
            if (makeupStep == MakeupStep.Outfit)
                ClickOutfit(pointer);
            else if (makeupStep == MakeupStep.Phone)
                AnswerPhone(pointer);
            else if (makeupStep == MakeupStep.PhotoReview && ReplayPhoto.Contains(pointer))
                TakeMakeupPhoto();
            else if (makeupStep == MakeupStep.PhotoReview &&
                (ReviewedPrint.Contains(pointer) || ExitPhoto.Contains(pointer)))
            {
                if (replayFromPocket)
                {
                    replayFromPocket = false;
                    view = View.Case;
                    return;
                }
                progress.Look = (int[])appliedLook.Clone();
                StartSnapshot();
            }
            else if (makeupStep == MakeupStep.Reference)
            {
                for (int i = 0; i < ReferenceLooks.Length; i++)
                {
                    if (!ReferenceCard(i).Contains(pointer))
                        continue;
                    int previousReference = referenceLook;
                    referenceLook = i;
                    makeupStep = MakeupStep.Apply;
                    if (previousReference < 0)
                        Say(null, new DialogueLine("Лена", "Сначала тон, потом консилер под глаза и румяна на скулы. Дальше как захочешь."));
                    else if (previousReference != i && !gaveReferenceAside && CountApplied(appliedLook) > 0)
                    {
                        gaveReferenceAside = true;
                        ShowLenaAside("Давай сверимся с новой картинкой. То, что нравится, оставь.");
                    }
                    return;
                }
            }
            else if (makeupStep == MakeupStep.Apply)
                ApplyMakeupClick(pointer);
        }

        private int NextBase()
        {
            for (int i = 0; i <= (int)Cosmetic.Blush; i++)
                if (appliedLook[i] < 0) return i;
            return -1;
        }

        private bool LockedTool(int tool) => tool < Options.Length && NextBase() >= 0 && tool > NextBase();

        private void ApplyMakeupClick(Vector2 pointer)
        {
            if (referencePreview)
            {
                if (ExitPhoto.Contains(pointer))
                    referencePreview = false;
                return;
            }

            if (UndoMakeup.Contains(pointer) && makeupHistory.Count > 0)
            {
                var change = makeupHistory.Pop();
                activeCosmetic = change.tool;
                appliedLook[activeCosmetic] = change.previous;
                activeOption = Mathf.Max(0, change.previous);
                revealUntil[activeCosmetic] = 0;
                holdingTool = false;
                lastAppliedCosmetic = -1;
                lenaAside = null;
                return;
            }
            if (EnlargeReference.Contains(pointer) || TurnedRectContains(ReferenceThumbnail, ReferenceFrontAngle, pointer))
            {
                referencePreview = true;
                return;
            }
            if (SwitchReference.Contains(pointer) || ReferenceStackContains(pointer))
            {
                makeupStep = MakeupStep.Reference;
                return;
            }
            int tool = ToolAt(pointer);
            if (tool == Options.Length)
            {
                if (appliedLook[activeCosmetic] >= 0)
                {
                    makeupHistory.Push((activeCosmetic, appliedLook[activeCosmetic]));
                    if (activeCosmetic == (int)Cosmetic.Lipstick) wipedLipstick = appliedLook[activeCosmetic];
                    appliedLook[activeCosmetic] = -1;
                    lenaAside = null;
                    holdingTool = false;
                    if (lastAppliedCosmetic == activeCosmetic)
                        lastAppliedCosmetic = -1;
                }
                return;
            }
            if (FinishMakeup.Contains(pointer) && CountApplied(appliedLook) == Options.Length)
            {
                FinishMakeupScene();
                return;
            }
            if (tool >= 0)
            {
                if (LockedTool(tool))
                {
                    ShowLenaAside("Давай по порядку. Сейчас возьми " + CosmeticNames[NextBase()].ToLowerInvariant() + ".");
                    return;
                }
                if (appliedLook[tool] >= 0)
                {
                    activeCosmetic = tool;
                    holdingTool = false;
                    ShowLenaAside("Сначала сотри прежний слой салфеткой справа.");
                    return;
                }
                if (NextBase() >= 0) lenaAside = null;
                if (holdingTool && activeCosmetic == tool)
                    holdingTool = false;
                else
                {
                    activeCosmetic = tool;
                    activeOption = Mathf.Max(0, appliedLook[tool]);
                    holdingTool = true;
                }
                return;
            }

            if (!holdingTool)
                return;

            for (int i = 0; i < Options[activeCosmetic].Length; i++)
            {
                if (!OptionButton(i).Contains(pointer))
                    continue;
                activeOption = i;
                return;
            }

            if (InCosmeticZone(MirrorFace, (Cosmetic)activeCosmetic, pointer))
            {
                ApplySelectedCosmetic();
            }
            else if (MirrorFrame.Contains(pointer) && !gaveZoneHint)
            {
                gaveZoneHint = true;
                ShowLenaAside("Попробуй нажать " + ZoneHints[activeCosmetic] + ".");
            }
        }

        private void ApplySelectedCosmetic()
        {
            int previous = appliedLook[activeCosmetic];
            if (previous >= 0) return;
            makeupHistory.Push((activeCosmetic, previous));
            appliedLook[activeCosmetic] = activeOption;
            if (activeCosmetic == (int)Cosmetic.Lipstick && wipedLipstick >= 0 && wipedLipstick != activeOption)
            {
                wipedLipstick = -1;
                lipstickRevisions++;
                if (lipstickRevisions == 2)
                    ShowLenaAside("Выбирай ту помаду, которая тебе нравится.");
            }
            if (!gaveProgressAside && CountApplied(appliedLook) >= 4)
            {
                gaveProgressAside = true;
                ShowLenaAside("Уже здорово получается. Не торопись, я рядом.");
            }
            holdingTool = false;
            lastAppliedCosmetic = activeCosmetic;
            lastApplicationTime = Time.unscaledTime;
            revealUntil[activeCosmetic] = lastApplicationTime + PigmentRevealTime;
            if (sounds == null)
                return;

            if (makeupTap == null)
                makeupTap = CreateMakeupTap();

            PlaySound(makeupTap);
        }

        private void ShowLenaAside(string line)
        {
            lenaAside = line;
            lenaAsideUntil = Time.unscaledTime + LenaAsideTime;
        }

        private static AudioClip CreateMakeupTap()
        {
            const int sampleRate = 24000;
            var samples = new float[sampleRate * 65 / 1000];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / sampleRate;
                float attack = Mathf.Clamp01(t / 0.0025f);
                float body = 0.15f * Mathf.Sin(2 * Mathf.PI * 625 * t) * Mathf.Exp(-120 * t);
                float edge = 0.035f * Mathf.Sin(2 * Mathf.PI * 1430 * t) * Mathf.Exp(-320 * t);
                samples[i] = attack * (body + edge);
            }

            AudioClip clip = AudioClip.Create("Makeup tap", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void FinishMakeupScene()
        {
            makeupStep = MakeupStep.Reveal;
            smileStarted = Time.unscaledTime;
            string similarity = LookFeedback();
            string reaction = similarity == "Похоже" ? "Очень похоже!" :
                similarity == "Прямо как на картинке!" ? similarity : "Решила добавить что-то своё? Мне нравится!";
            holdingTool = false;
            Say(() => makeupStep = MakeupStep.Outfit,
                new DialogueLine("Лена", reaction),
                new DialogueLine("Лена", "Ну как?"),
                new DialogueLine("Надя", "Всё ещё страшно. Но я уже хочу пойти."),
                new DialogueLine("Лена", "А в чём пойдёшь? Давай разложим вещи. Я пока достану свои брошки."));
        }

        private void TakeMakeupPhoto()
        {
            photoElapsed = 0;
            lastPhotoFrame = -1;
            makeupStep = MakeupStep.DevelopingPhoto;
        }

        // OnGUI can repaint twice per frame or stop repainting while the game is hidden.
        private void AdvancePhoto(int frame, float delta)
        {
            if (frame == lastPhotoFrame)
                return;
            float previous = photoElapsed;
            if (lastPhotoFrame >= 0)
                photoElapsed += Mathf.Clamp(delta, 0, 0.08f);
            if (previous < ShutterTime && photoElapsed >= ShutterTime) PlaySound(shutter);
            lastPhotoFrame = frame;
            if (photoElapsed >= PhotoDevelopmentTime)
                makeupStep = MakeupStep.PhotoReview;
        }

        private static Rect ReferenceCard(int index) => new Rect(203 + 403 * index, 140, 370, 565);
        private static Rect CosmeticButton(int index) => TableTools[index];

        private static int ToolAt(Vector2 pointer)
        {
            for (int i = TableTools.Length - 1; i >= 0; i--)
                if (TurnedRectContains(CosmeticButton(i), ToolAngles[i], pointer))
                    return i;

            return -1;
        }

        private static bool ReferenceStackContains(Vector2 pointer)
        {
            return TurnedRectContains(ReferenceMiddle, ReferenceMiddleAngle, pointer) ||
                TurnedRectContains(ReferenceBack, ReferenceBackAngle, pointer);
        }

        private static bool TurnedRectContains(Rect area, float angle, Vector2 pointer)
        {
            Vector3 local = Quaternion.Euler(0, 0, -angle) * (pointer - area.center);
            return area.Contains(area.center + (Vector2)local);
        }

        private static Matrix4x4 TurnDrawingAt(Vector2 center, float angle)
        {
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = previous * Matrix4x4.Translate(center) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, angle)) *
                Matrix4x4.Translate(-center);
            return previous;
        }
        private static Rect OptionButton(int index) => new Rect(809 + 230 * index, 714, 222, 51);

        private static Vector2 FacePoint(float x, float y)
        {
            return new Vector2(x / NadyaPortraitSize.x, y / NadyaPortraitSize.y);
        }

        private static Rect MapZone(Rect face, Rect zone)
        {
            return new Rect(face.x + zone.x * face.width, face.y + zone.y * face.height,
                zone.width * face.width, zone.height * face.height);
        }

        private static Rect OppositeZone(Rect zone)
        {
            return new Rect(0.986f - zone.xMax, zone.y, zone.width, zone.height);
        }

        private static bool PairedZone(Cosmetic cosmetic)
        {
            return cosmetic != Cosmetic.Foundation && cosmetic != Cosmetic.Lipstick;
        }

        private static bool InCosmeticZone(Rect face, Cosmetic cosmetic, Vector2 pointer)
        {
            if (cosmetic == Cosmetic.Foundation)
            {
                var point = new Vector2((pointer.x - face.x) / face.width, (pointer.y - face.y) / face.height);
                return InsidePath(FoundationPath, point);
            }

            if (cosmetic == Cosmetic.Blush || cosmetic == Cosmetic.Concealer)
            {
                float x = (pointer.x - face.x) / face.width;
                float y = (pointer.y - face.y) / face.height;
                float t = StrokePosition(cosmetic, .493f - Mathf.Abs(x - .493f));
                if (t < 0 || t > 1) return false;
                Vector2 band = StrokeBand(cosmetic, t);
                return Mathf.Abs(y - band.x) <= band.y + .008f;
            }
            Rect zone = FaceZones[(int)cosmetic];
            return InEllipse(MapZone(face, zone), pointer)
                || (PairedZone(cosmetic) && InEllipse(MapZone(face, OppositeZone(zone)), pointer));
        }

        private static bool InEllipse(Rect bounds, Vector2 pointer)
        {
            Vector2 offset = pointer - bounds.center;
            return new Vector2(2 * offset.x / bounds.width, 2 * offset.y / bounds.height).sqrMagnitude <= 1;
        }

        private void DrawMakeup()
        {
            if (makeupStep == MakeupStep.Outfit || makeupStep == MakeupStep.Phone)
            {
                DrawOutfit(Pointer());
                if (makeupStep == MakeupStep.Phone) DrawPhone(Pointer());
                return;
            }
            if (makeupStep == MakeupStep.DevelopingPhoto)
            {
                DrawPhotoDevelopment();
                return;
            }

            if (makeupStep == MakeupStep.PhotoReview)
            {
                DrawPhotoReview();
                return;
            }

            if (makeupStep == MakeupStep.Palette || makeupStep == MakeupStep.Intro)
            {
                bool seated = makeupStep == MakeupStep.Intro && dialogueIndex >= 3;
                DrawWorkspaceBackground(Art(seated ? "AtMirror" : "Nervous"));
                return;
            }
            DrawWorkspaceBackground(mirrorIllustration);
            DrawNadyaPortrait(MirrorFace);
            int blink = BlinkFrame(Time.unscaledTime);
            DrawCosmeticLayers(MirrorFace, appliedLook, animate: true, blink: blink);
            if (makeupStep == MakeupStep.Reveal)
                DrawSmile(MirrorFace, Mathf.SmoothStep(0, 1, (Time.unscaledTime - smileStarted) / 0.72f));
            DrawMirrorGlass();
            DrawMirrorGlint();
            GUI.DrawTexture(new Rect(61, 38, 708, 670), Art("MirrorRim"));
            if (deskLight == null)
                deskLight = CreateDeskLight();
            GUI.DrawTexture(Stage, deskLight);

            Vector2 pointer = Pointer();
            DrawTableTools(pointer);
            if (makeupStep == MakeupStep.Reference)
            {
                DrawReferenceCards(pointer);
                return;
            }
            if (referencePreview)
            {
                DrawLargeReference();
                return;
            }

            if (makeupStep == MakeupStep.Apply)
            {
                DrawPinnedReference(pointer);
                DrawMakeupStatus();
                if (!HasDialogue && lenaAside != null && Time.unscaledTime < lenaAsideUntil)
                    DrawLenaAside();
                if (holdingTool)
                {
                    DrawOptions(pointer);
                    if (!HasDialogue)
                    {
                        DrawTarget();
                        if (Stage.Contains(pointer))
                            DrawToolIcon(new Rect(Mathf.Min(pointer.x + 12, Width - 78),
                                Mathf.Min(pointer.y + 11, Height - 61), 72, 56), activeCosmetic);
                    }
                }
                bool done = CountApplied(appliedLook) == Options.Length;
                DrawDeskButton(UndoMakeup, "Шаг назад", pointer, makeupHistory.Count > 0);
                DrawDeskButton(FinishMakeup, "Готово", pointer, done);
            }
        }

        private void DrawLenaAside()
        {
            var paper = new Rect(95, 4, 660, 90);
            DrawNotebookSlip(paper);
            Text(new Rect(131, 25, 68, 46), "Лена", small, DeskAccent);
            StoryPaper.Label(new Rect(211, 24, 506, 49), lenaAside, small, DeskInk, TextAnchor.MiddleLeft);
        }

        private void DrawPinnedReference(Vector2 pointer)
        {
            bool topHovered = EnlargeReference.Contains(pointer) || TurnedRectContains(ReferenceThumbnail, ReferenceFrontAngle, pointer);
            bool stackHovered = SwitchReference.Contains(pointer) || (!topHovered && ReferenceStackContains(pointer));
            DrawDeskReference(ReferenceBack, ReferenceBackAngle, (referenceLook + 2) % ReferenceLooks.Length, stackHovered);
            DrawDeskReference(ReferenceMiddle, ReferenceMiddleAngle, (referenceLook + 1) % ReferenceLooks.Length, stackHovered);
            DrawDeskReference(ReferenceThumbnail, ReferenceFrontAngle, referenceLook, topHovered);

            DrawNotebookSlip(new Rect(1138, 36, 383, 240));
            StoryPaper.Label(new Rect(1174, 70, 310, 42), ReferenceNames[referenceLook], title, DeskInk, TextAnchor.MiddleCenter);
            for (int i = 0; i < 3; i++)
            {
                int tool = (int)Cosmetic.Blush + i;
                float x = 1174 + 105 * i;
                DrawSwatch(new Vector2(x + 49, 142), Options[tool][ReferenceLooks[referenceLook][tool]].Tint, false);
                StoryPaper.Label(new Rect(x, 163, 99, 32), CosmeticNames[tool], small, DeskInk, TextAnchor.MiddleCenter);
            }
            DrawDeskButton(EnlargeReference, "Крупнее", pointer);
            DrawDeskButton(SwitchReference, "Сменить", pointer);
        }

        private void DrawDeskReference(Rect card, float angle, int reference, bool highlighted)
        {
            Matrix4x4 previous = TurnDrawingAt(card.center, angle);
            DrawPaper(card);
            var image = new Rect(card.x + 8, card.y + 8, card.width - 16, card.height - 26);
            DrawReferencePortrait(image, reference);
            if (highlighted)
                Border(card, Honey, 3);
            GUI.matrix = previous;
        }

        private void DrawReferenceCards(Vector2 pointer)
        {
            Fill(Stage, new Color(0.10f, 0.14f, 0.13f, 0.82f));
            StoryPaper.Label(new Rect(203, 70, 1176, 52), "Выбери макияж", title, Cream, TextAnchor.MiddleCenter);
            for (int i = 0; i < ReferenceLooks.Length; i++)
            {
                Rect card = ReferenceCard(i);
                DrawPaper(card);
                if (card.Contains(pointer) || i == referenceLook)
                    Border(card, Honey, 4);
                DrawReferencePortrait(new Rect(card.x + 22, card.y + 19, 326, 410), i);
                StoryPaper.Label(new Rect(card.x + 22, card.y + 445, card.width - 44, 44), ReferenceNames[i], title, DeskInk, TextAnchor.MiddleCenter);
                for (int j = 2; j < 5; j++)
                {
                    Color tint = Options[j][ReferenceLooks[i][j]].Tint;
                    Ellipse(new Rect(card.x + 24 + (j - 2) * 40, card.y + 503, 26, 26),
                        OpaqueTint(tint));
                }
            }
        }

        private void DrawLargeReference()
        {
            Fill(Stage, new Color(0.10f, 0.14f, 0.13f, 0.84f));
            DrawPaper(new Rect(390, 63, 820, 671));
            DrawReferencePortrait(new Rect(416, 86, 495, 622), referenceLook);
            Fill(new Rect(934, 98, 1, 597), DeskPaperShade);
            Text(new Rect(956, 123, 236, 45), ReferenceNames[referenceLook], title, DeskInk);

            for (int i = 0; i < 3; i++)
            {
                int cosmetic = (int)Cosmetic.Blush + i;
                CosmeticOption option = Options[cosmetic][ReferenceLooks[referenceLook][cosmetic]];
                float y = 201 + 100 * i;
                var swatch = new Rect(958, y + 24, 34, 34);
                Ellipse(swatch, DeskPaperShade);
                const float fillScale = 29f / 34;
                Ellipse(ResizeAtCenter(swatch, fillScale, fillScale), OpaqueTint(option.Tint));
                Text(new Rect(1006, y + 5, 182, 25), CosmeticNames[cosmetic], small, DeskInk);
                Text(new Rect(1006, y + 31, 182, 59), option.Name, body, DeskInk);
            }

            DrawDeskButton(ExitPhoto, "К зеркалу", Pointer());
        }

        private void DrawReferencePortrait(Rect portrait, int reference)
        {
            if (makeupReferenceArt == null)
            {
                Fill(portrait, DeskPaperShade);
                return;
            }

            float inset = 1f / makeupReferenceArt.width;
            GUI.DrawTextureWithTexCoords(portrait, makeupReferenceArt,
                new Rect(reference / 3f + inset, 0, 1 / 3f - 2 * inset, 1), true);

            for (int i = 0; i < 3; i++)
            {
                int cosmetic = (int)Cosmetic.Blush + i;
                Rect zone = ReferenceColorZones[reference, i];
                Color tint = Options[cosmetic][ReferenceLooks[reference][cosmetic]].Tint;
                tint.a = i == 1 ? ReferenceShadowStrength[reference] : i == 0 ? 0.30f : 0.41f;
                DrawPigment(MapZone(portrait, zone), tint);
                if (i < 2)
                {
                    zone.x = 1 - zone.xMax;
                    DrawPigment(MapZone(portrait, zone), tint);
                }
            }
        }

        private static Color OpaqueTint(Color tint)
        {
            tint.a = 1;
            return tint;
        }

        private void DrawMirrorGlass()
        {
            if (mirrorGlass == null)
                mirrorGlass = CreateMirrorGlass();

            GUI.DrawTexture(MirrorFrame, mirrorGlass, ScaleMode.StretchToFill, true);
        }

        private static Texture2D CreateMirrorGlass()
        {
            var bounds = new Rect(0, 0, 258, 276);
            int width = (int)bounds.width;
            int height = (int)bounds.height;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 point = new Vector2((x + 0.5f) / width, 1 - (y + 0.5f) / height);
                    float u = point.x;
                    float v = point.y;
                    Vector2 corner = new Vector2(Mathf.Max(Mathf.Abs(u - 0.5f) - 0.375f, 0),
                        Mathf.Max(Mathf.Abs(v - 0.5f) - 0.382f, 0));
                    float distance = new Vector2(corner.x / 0.125f, corner.y / 0.118f).magnitude;
                    float pane = 1 - Mathf.SmoothStep(0, 1, (distance - 0.94f) / 0.06f);
                    float leftStreak = Mathf.Clamp01(1 - Mathf.Abs(u + 0.52f * v - 0.37f) / 0.042f);
                    float rightStreak = Mathf.Clamp01(1 - Mathf.Abs(u + 0.51f * v - 1.18f) / 0.055f);
                    float leftFade = (1 - Mathf.SmoothStep(0, 1, v / 0.57f)) * Mathf.SmoothStep(0, 1, v / 0.14f);
                    float rightFade = Mathf.SmoothStep(0, 1, (v - 0.39f) / 0.25f) *
                        (1 - Mathf.SmoothStep(0, 1, (v - 0.70f) / 0.28f));
                    float edgeLight = (1 - Mathf.SmoothStep(0, 1, v / 0.055f)) * (1 - u);
                    float opacity = pane * (0.036f + leftStreak * leftFade * 0.20f +
                        rightStreak * rightFade * 0.14f + edgeLight * 0.17f);
                    pixels[y * width + x] = new Color32(246, 245, 220, (byte)Mathf.RoundToInt(opacity * 255));
                }
            }

            return CreateFaceLayer(bounds, pixels);
        }

        private void DrawNadyaPortrait(Rect portrait)
        {
            if (makeupNadyaArt != null)
                GUI.DrawTexture(portrait, makeupNadyaArt, ScaleMode.StretchToFill, true);
            else
                DrawPortraitFallback(portrait);
        }

        private void DrawPortraitFallback(Rect portrait)
        {
            Fill(portrait, new Color(0.38f, 0.30f, 0.24f));
            Ellipse(MapZone(portrait, new Rect(0.08f, 0.03f, 0.84f, 0.92f)), Ink);
            Ellipse(MapZone(portrait, new Rect(0.13f, 0.13f, 0.74f, 0.81f)), new Color(0.85f, 0.61f, 0.46f));
            Ellipse(MapZone(portrait, new Rect(0.24f, 0.43f, 0.15f, 0.065f)), Ink);
            Ellipse(MapZone(portrait, new Rect(0.61f, 0.43f, 0.15f, 0.065f)), Ink);
            Ellipse(MapZone(portrait, new Rect(0.40f, 0.755f, 0.20f, 0.04f)), new Color(0.56f, 0.27f, 0.24f));
        }

        private void DrawTableTools(Vector2 pointer)
        {
            bool interactive = makeupStep == MakeupStep.Apply && !referencePreview && !HasDialogue;
            int hoveredTool = interactive ? ToolAt(pointer) : -1;
            for (int i = 0; i < TableTools.Length; i++)
            {
                Rect slot = CosmeticButton(i);
                bool wipe = i == Options.Length;
                bool held = holdingTool && i == activeCosmetic;
                if (held)
                {
                    Ellipse(new Rect(slot.center.x - 26, slot.center.y + 8, 52, 18),
                        new Color(0.39f, 0.22f, 0.16f, 0.14f));
                    continue;
                }

                float lift = interactive ? toolLift[i] : 0;

                var icon = new Rect(slot.x - 2 * lift, slot.y - 9 * lift,
                    slot.width + 4 * lift, slot.height + 3 * lift);
                Matrix4x4 previous = TurnDrawingAt(icon.center, ToolAngles[i]);
                DrawToolShadow(icon, i, lift);
                Color original = GUI.color;
                if (interactive && LockedTool(i)) GUI.color = new Color(1, 1, 1, 0.46f);
                DrawToolIcon(icon, i);
                GUI.color = original;
                if (interactive && (i == NextBase() || wipe && appliedLook[activeCosmetic] >= 0 && lenaAside != null && Time.unscaledTime < lenaAsideUntil))
                    Border(icon, Cream, 2);
                GUI.matrix = previous;

                if (!wipe && appliedLook[i] >= 0)
                    Text(new Rect(slot.xMax - 38, slot.y + 5, 27, 35), "✓", button, DeskAccent);
            }

            if (hoveredTool >= 0)
            {
                Rect slot = CosmeticButton(hoveredTool);
                bool wipe = hoveredTool == Options.Length;
                string label = wipe ? (appliedLook[activeCosmetic] >= 0
                    ? "Стереть · " + CosmeticNames[activeCosmetic] : "Салфетка") : CosmeticNames[hoveredTool];
                if (holdingTool && hoveredTool == activeCosmetic)
                    label += " · положить";
                var tag = new Rect(Mathf.Clamp(slot.center.x - 158, 778, 1230), Mathf.Min(slot.yMax - 12, 591), 316, 48);
                DrawPaper(tag);
                StoryPaper.Label(new Rect(tag.x+10,tag.y+6,tag.width-20,tag.height-12),label,button,DeskInk,TextAnchor.MiddleCenter);
            }
        }

        private void DrawToolIcon(Rect bounds, int index)
        {
            if (makeupToolArt != null)
                GUI.DrawTextureWithTexCoords(bounds, makeupToolArt,
                    new Rect(index % 4 / 4f, index < 4 ? 0.5f : 0, 0.25f, 0.5f), true);
        }

        private void DrawSwatch(Vector2 center, Color tint, bool selected)
        {
            float x = center.x, y = center.y;
            Ellipse(new Rect(x - 21, y - 20, 42, 42), selected ? DeskAccent : DeskPaperShade);
            Ellipse(new Rect(x - 18, y - 18, 36, 36), Cream);
            Ellipse(new Rect(x - 16, y - 16, 32, 32), OpaqueTint(tint));
            Ellipse(new Rect(x - 9, y - 11, 13, 5), new Color(1, 0.96f, 0.84f, 0.28f));
        }

        private void DrawOptions(Vector2 pointer)
        {
            DrawNotebookSlip(new Rect(769, 645, 770, 150));
            CosmeticOption[] choices = Options[activeCosmetic];
            string heading = CosmeticNames[activeCosmetic] + "   /   " + choices[activeOption].Name;
            Text(new Rect(811, 674, 680, 32), heading, small, DeskInk);
            for (int i = 0; i < choices.Length; i++)
            {
                Rect area = OptionButton(i);
                bool selected = i == activeOption;
                if (area.Contains(pointer))
                    Fill(area, DeskPaperShade);
                DrawSwatch(new Vector2(area.x + 26, area.center.y), choices[i].Tint, selected);
                Text(new Rect(area.x + 54, area.y + 3, area.width - 65, 45), choices[i].Name, small, DeskInk);
                if (selected)
                    Fill(new Rect(area.x, area.yMax - 3, area.width, 3), DeskAccent);
            }
        }

        private void DrawMakeupStatus()
        {
            var paper = new Rect(86, 683, 656, 185);
            DrawNotebookSlip(paper);
            string hint = holdingTool ? CosmeticNames[activeCosmetic] + " · нажми " + ZoneHints[activeCosmetic]
                : "Возьми средство со стола";
            int count = CountApplied(appliedLook);
            bool justApplied = !holdingTool && lastAppliedCosmetic >= 0
                && Time.unscaledTime - lastApplicationTime < ApplicationFeedbackTime;
            if (!holdingTool && NextBase() >= 0)
                hint = "Возьми со стола " + CosmeticNames[NextBase()].ToLowerInvariant();
            else if (justApplied)
                hint = CosmeticNames[lastAppliedCosmetic] + " · нанесено";
            else if (count == Options.Length && !holdingTool)
                hint = "Все средства нанесены";
            Text(new Rect(134, 715, 556, 49), hint, body, DeskInk);

            string similarity = LookFeedback();
            Text(new Rect(134, 769, 190, 27), $"Нанесено {count}/7", small, DeskInk);
            Text(new Rect(335, 766, 356, 34), similarity, small, DeskInk);
            for (int i = 0; i < Options.Length; i++)
            {
                var mark = new Rect(136 + 39 * i, 808, 22, 22);
                Border(mark, DeskPaperShade, 1);
                if (appliedLook[i] >= 0)
                    Text(mark, "✓", button, DeskAccent);
            }
        }

        private string LookFeedback()
        {
            if (appliedLook[(int)Cosmetic.Blush] < 0) return "Пока не похоже";
            int matches = 0;
            int count = CountApplied(appliedLook);
            for (int i = 0; i < appliedLook.Length; i++)
                if (appliedLook[i] == ReferenceLooks[referenceLook][i]) matches++;
            if (matches == appliedLook.Length) return "Прямо как на картинке!";
            return matches * 3 >= count * 2 ? "Похоже" : "Решила добавить что-то своё";
        }

        private void DrawNotebookSlip(Rect area) => DrawQuestPaper(area);

        private static void DrawPaper(Rect area)
        {
            Fill(new Rect(area.x + 4, area.y + 6, area.width, area.height), new Color(0.13f, 0.19f, 0.17f, 0.63f));
            Fill(area, DeskPaper);
            Border(area, DeskPaperShade, 1);
        }

        private void DrawDeskButton(Rect area, string label, Vector2 pointer, bool enabled = true)
        {
            StoryPaper.Button(area, questPanel, label, button, area.Contains(pointer), enabled);
        }

        private void DrawTarget()
        {
            if (targetLayers[activeCosmetic] == null)
                targetLayers[activeCosmetic] = CreateTargetLayer((Cosmetic)activeCosmetic);

            GUI.DrawTexture(MirrorFace, targetLayers[activeCosmetic], ScaleMode.StretchToFill, true);
        }

        private static Texture2D CreateTargetLayer(Cosmetic cosmetic)
        {
            Rect bounds = FaceLayerBounds();
            int pixelCount = (int)(bounds.width * bounds.height);
            var border = new Color32[pixelCount];
            var highlight = new Color32[pixelCount];
            Rect zone = FaceZones[(int)cosmetic];
            bool cheek = cosmetic == Cosmetic.Blush || cosmetic == Cosmetic.Concealer;
            Vector2[] path = cheek ? CheekPath(cosmetic) :
                cosmetic == Cosmetic.Foundation ? FoundationPath : OvalPath(zone);
            PaintTargetPath(border, highlight, bounds, path);
            if (PairedZone(cosmetic))
            {
                for (int i = 0; i < path.Length; i++) path[i].x = .986f - path[i].x;
                PaintTargetPath(border, highlight, bounds, path);
            }

            for (int i = 0; i < pixelCount; i++)
            {
                float light = highlight[i].a / 255f;
                if (light <= 0)
                    continue;
                float dark = border[i].a / 255f * (1 - light);
                float alpha = light + dark;
                Color color = Color.Lerp(border[i], highlight[i], light / alpha);
                color.a = alpha;
                border[i] = color;
            }

            return CreateFaceLayer(bounds, border);
        }

        private static Vector2[] OvalPath(Rect zone)
        {
            var points = new Vector2[48];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = 2 * Mathf.PI * i / points.Length;
                points[i] = zone.center + new Vector2(Mathf.Cos(angle) * zone.width, Mathf.Sin(angle) * zone.height) / 2;
            }
            return points;
        }

        private static void PaintTargetPath(Color32[] border, Color32[] highlight, Rect bounds, Vector2[] path)
        {
            var dark = new Color32(58, 31, 24, 242);
            var light = new Color32(255, 227, 151, 255);
            for (int i = 0; i < path.Length; i++)
            {
                Vector2 from = Vector2.Scale(path[i], bounds.size);
                Vector2 to = Vector2.Scale(path[(i + 1) % path.Length], bounds.size);
                PaintSegment(border, bounds, from, to, 7, dark);
                PaintSegment(highlight, bounds, from, to, 3.7f, light);
            }
        }

        private void DrawCosmeticLayers(Rect face, int[] look, bool animate = false, int blink = 0)
        {
            for (int i = 0; i < look.Length; i++)
            {
                if (look[i] < 0)
                    continue;
                var cosmetic = (Cosmetic)i;
                Rect zone = FaceZones[i];
                Color tint = Options[i][look[i]].Tint;
                float visibility = animate ? Mathf.SmoothStep(0, 1,
                    1 - (revealUntil[i] - Time.unscaledTime) / PigmentRevealTime) : 1;
                if (cosmetic == Cosmetic.Foundation)
                {
                    if (foundationBrush == null)
                        foundationBrush = CreateFoundationBrush();
                    tint.a *= visibility;
                    DrawTintedLayer(face, foundationBrush, tint);
                    continue;
                }
                if (cosmetic == Cosmetic.Liner || cosmetic == Cosmetic.Lashes)
                {
                    if (blink > 0)
                        continue;
                    Texture2D[] layers = cosmetic == Cosmetic.Liner ? linerLayers : lashLayers;
                    int variant = look[i];
                    if (layers[variant] == null)
                        layers[variant] = CreateEyeLayer(cosmetic, variant, tint);
                    DrawTintedLayer(face, layers[variant], new Color(1, 1, 1, visibility));
                    continue;
                }

                tint.a *= visibility;
                if (cosmetic == Cosmetic.Shadow)
                {
                    if (shadowLayer == null) shadowLayer = CreateShadowLayer();
                    DrawTintedLayer(face, shadowLayer, tint);
                    continue;
                }
                if (cosmetic == Cosmetic.Concealer || cosmetic == Cosmetic.Blush)
                {
                    int slot = cosmetic == Cosmetic.Blush ? 1 : 0;
                    if (cheekLayers[slot] == null) cheekLayers[slot] = CreateCheekLayer(cosmetic);
                    DrawTintedLayer(face, cheekLayers[slot], tint);
                    continue;
                }
                DrawPigment(MapZone(face, zone), tint);
                if (PairedZone(cosmetic))
                    DrawPigment(MapZone(face, OppositeZone(zone)), tint);
            }
            if (blink > 0)
                DrawEyelids(face, blink, look);
        }

        private static Vector2 LidPoint(Rect face, Vector2[] lid, float t)
        {
            Vector2 point = Vector2.Lerp(Vector2.Lerp(lid[0], lid[1], t), Vector2.Lerp(lid[1], lid[2], t), t);
            return face.position + new Vector2(point.x * face.width, point.y * face.height);
        }

        private static Texture2D CreateShadowLayer()
        {
            Rect bounds = FaceLayerBounds();
            int w = (int)bounds.width, h = (int)bounds.height;
            var pixels = new Color32[w*h];
            foreach (var lid in UpperLids)
            {
                for (int x = 0; x < w; x++)
                {
                    float t = ((x + .5f) / w - lid[0].x) / (lid[2].x - lid[0].x);
                    if (t <= 0 || t >= 1) continue;
                    float edge = LidPoint(bounds, lid, t).y - 2;
                    float strength = Mathf.Sin(t * Mathf.PI);
                    float depth = 3 + 12 * strength;
                    for (int y = Mathf.CeilToInt(edge - depth); y < edge; y++)
                    {
                        float a = strength * Mathf.SmoothStep(0, 1, (edge - y) / 3)
                            * Mathf.SmoothStep(0, 1, (y - edge + depth) / 7);
                        pixels[(h - y - 1) * w + x] = new Color(1,1,1,a);
                    }
                }
            }
            return CreateFaceLayer(bounds, pixels);
        }

        private static Texture2D CreateEyeLayer(Cosmetic cosmetic, int variant, Color tint)
        {
            Rect bounds = FaceLayerBounds();
            var pixels = new Color32[(int)(bounds.width * bounds.height)];
            for (int eye = 0; eye < UpperLids.Length; eye++)
            {
                if (cosmetic == Cosmetic.Liner)
                    PaintLiner(pixels, bounds, eye, variant, tint);
                else
                    PaintLashes(pixels, bounds, eye, variant, tint);
            }

            return CreateFaceLayer(bounds, pixels);
        }

        private static Rect FaceLayerBounds()
        {
            return new Rect(0, 0, FaceCropPixels.width, FaceCropPixels.height);
        }

        private static Texture2D CreateFaceLayer(Rect bounds, Color32[] pixels)
        {
            var texture = new Texture2D((int)bounds.width, (int)bounds.height, TextureFormat.RGBA32, false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(false);
            return texture;
        }

        private static void PaintLiner(Color32[] pixels, Rect bounds, int eye, int variant, Color32 tint)
        {
            const int segments = 20;
            Vector2[] lid = UpperLids[eye];
            Vector2 previous = LidPoint(bounds, lid, 0.1f);
            for (int i = 1; i <= segments; i++)
            {
                float progress = (float)i / segments;
                Vector2 next = LidPoint(bounds, lid, Mathf.Lerp(0.1f, 1, progress));
                float thickness = Mathf.Lerp(0.8f, variant == 0 ? 1.8f : 2.8f, progress);
                PaintSegment(pixels, bounds, previous, next, thickness, tint);
                previous = next;
            }

            if (variant == 0)
                return;

            int outward = eye == 0 ? -1 : 1;
            Vector2 tip = previous + new Vector2(outward * 12f, -9f);
            for (int i = 0; i < 8; i++)
            {
                float start = i / 8f;
                float end = (i + 1) / 8f;
                PaintSegment(pixels, bounds, Vector2.Lerp(previous, tip, start),
                    Vector2.Lerp(previous, tip, end), Mathf.Lerp(2.8f, 0.6f, end), tint);
            }
        }

        private static void PaintLashes(Color32[] pixels, Rect bounds, int eye, int variant, Color32 tint)
        {
            int outward = eye == 0 ? -1 : 1;
            int count = variant == 2 ? 7 : 5;
            for (int i = 0; i < count; i++)
            {
                float progress = (i + 1f) / count;
                Vector2 root = LidPoint(bounds, UpperLids[eye], Mathf.Lerp(0.14f, 0.96f, progress));
                float length = variant == 1 ? 4f + progress * 6f : 5f + variant * 2.5f;
                Vector2 tip = root + new Vector2(outward * length * progress * 0.62f, -length);
                PaintSegment(pixels, bounds, root, tip, 1.15f, tint);
            }
        }

        private static void PaintSegment(Color32[] pixels, Rect bounds, Vector2 from, Vector2 to, float thickness, Color32 tint)
        {
            int width = (int)bounds.width;
            int height = (int)bounds.height;
            float radius = thickness / 2;
            float margin = radius + 1;
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.x, to.x) - margin));
            int maxX = Mathf.Min(width - 1, Mathf.CeilToInt(Mathf.Max(from.x, to.x) + margin));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.y, to.y) - margin));
            int maxY = Mathf.Min(height - 1, Mathf.CeilToInt(Mathf.Max(from.y, to.y) + margin));
            Vector2 segment = to - from;
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 sample = new Vector2(x + 0.5f, y + 0.5f);
                    float progress = Mathf.Clamp01(Vector2.Dot(sample - from, segment) / segment.sqrMagnitude);
                    float distance = Vector2.Distance(sample, from + segment * progress);
                    byte alpha = (byte)Mathf.RoundToInt(tint.a * Mathf.Clamp01(radius + 0.5f - distance));
                    int index = (height - 1 - y) * width + x;
                    if (alpha > pixels[index].a)
                        pixels[index] = new Color32(tint.r, tint.g, tint.b, alpha);
                }
            }
        }

        private void DrawPigment(Rect area, Color tint)
        {
            if (cosmeticBrush == null)
                cosmeticBrush = CreateCosmeticBrush();
            DrawTintedLayer(area, cosmeticBrush, tint);
        }

        private static void DrawTintedLayer(Rect area, Texture2D layer, Color tint)
        {
            Color previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(area, layer, ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        private readonly Texture2D[] cheekLayers = new Texture2D[2];

        // Coordinates run from temple to nose. Share the curve between paint, hint and hit test.
        private static float StrokePosition(Cosmetic cosmetic, float inward) =>
            cosmetic == Cosmetic.Blush ? (inward - .19f) / .237f : (inward - .225f) / .19f;

        // Centre line and half-width, in normalized portrait coordinates.
        private static Vector2 StrokeBand(Cosmetic cosmetic, float t)
        {
            float arc = Mathf.Sin(t * Mathf.PI);
            return cosmetic == Cosmetic.Blush
                ? new Vector2(.552f + .092f * t + .014f * arc, .033f + .04f * t)
                : new Vector2(.505f + .012f * t + .032f * arc, .009f + .023f * t);
        }

        private static Vector2[] CheekPath(Cosmetic cosmetic)
        {
            var points = new Vector2[48];
            bool blush = cosmetic == Cosmetic.Blush;
            for (int i = 0; i < points.Length; i++)
            {
                float angle = 2 * Mathf.PI * i / points.Length;
                float t = .5f + .48f * Mathf.Cos(angle);
                Vector2 band = StrokeBand(cosmetic, t);
                float x = blush ? .19f + .237f * t : .225f + .19f * t;
                points[i] = new Vector2(x, band.x + band.y * Mathf.Sin(angle));
            }
            return points;
        }

        private static Texture2D CreateCheekLayer(Cosmetic cosmetic)
        {
            Rect bounds = FaceLayerBounds();
            int w = (int)bounds.width, h = (int)bounds.height;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + .5f) / w;
                float v = 1 - (y + .5f) / h;
                float inward = .493f - Mathf.Abs(u - .493f);
                float t = StrokePosition(cosmetic, inward);
                if (t <= 0 || t >= 1 || v < .49f || v > .72f) continue;
                float arc = Mathf.Sin(t * Mathf.PI);
                Vector2 band = StrokeBand(cosmetic, t);
                float d = Mathf.Abs(v - band.x) / band.y;
                if (d >= 1 || !InsidePath(FoundationPath, new Vector2(u, v))) continue;
                float grain = .84f + .24f * Mathf.PerlinNoise(x * .42f, y * .53f);
                float weight = Mathf.SmoothStep(1, 0, d) * arc * grain;
                pixels[y * w + x] = new Color(1, 1, 1, weight);
            }
            return CreateFaceLayer(bounds, pixels);
        }

        private static Texture2D CreateFoundationBrush()
        {
            Rect bounds = FaceLayerBounds();
            int width = (int)bounds.width;
            int height = (int)bounds.height;
            var pixels = new Color32[width * height];
            var leftEye = new Rect(0.226f, 0.443f, 0.173f, 0.073f);
            Rect rightEye = OppositeZone(leftEye);
            Rect lips = FaceZones[(int)Cosmetic.Lipstick];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var point = new Vector2((x + 0.5f) / width, 1 - (y + 0.5f) / height);
                    if (!InsidePath(FoundationPath, point))
                        continue;

                    float edge = 1;
                    for (int i = 0; i < FoundationPath.Length; i++)
                    {
                        Vector2 from = FoundationPath[i];
                        Vector2 segment = FoundationPath[(i + 1) % FoundationPath.Length] - from;
                        float t = Mathf.Clamp01(Vector2.Dot(point - from, segment) / segment.sqrMagnitude);
                        edge = Mathf.Min(edge, Vector2.Distance(point, from + segment * t));
                    }
                    float opacity = Mathf.SmoothStep(0, 0.58f, edge / 0.065f);
                    opacity *= Mathf.Min(EyeAndLipClearance(leftEye, point),
                        Mathf.Min(EyeAndLipClearance(rightEye, point), EyeAndLipClearance(lips, point)));
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * opacity));
                }
            }

            return CreateFaceLayer(bounds, pixels);
        }

        private static float EyeAndLipClearance(Rect zone, Vector2 point)
        {
            Vector2 delta = point - zone.center;
            float radius = new Vector2(2 * delta.x / zone.width, 2 * delta.y / zone.height).magnitude;
            return Mathf.SmoothStep(0, 1, (radius - 0.75f) / 0.45f);
        }

        private static Texture2D CreateCosmeticBrush()
        {
            const int size = 64;
            var brush = new Texture2D(size, size, TextureFormat.RGBA32, false);
            brush.hideFlags = HideFlags.HideAndDontSave;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 offset = new Vector2((x + 0.5f) * 2 / size - 1, (y + 0.5f) * 2 / size - 1);
                    float opacity = 1 - Mathf.SmoothStep(0, 1, offset.magnitude);
                    brush.SetPixel(x, y, new Color(1, 1, 1, opacity));
                }
            }
            brush.Apply(false, true);
            return brush;
        }

        private static void DrawFrame(Rect frame)
        {
            Rect border = new Rect(frame.x - 8, frame.y - 8, frame.width + 16, frame.height + 16);
            Fill(border, Ink);
            Border(border, Honey, 3);
        }

        private static Vector2 PhotoProgress(float elapsed)
        {
            return new Vector2(Mathf.SmoothStep(0, 1, elapsed / 0.88f),
                Mathf.SmoothStep(0, 1, (elapsed - 0.85f) / 2.05f));
        }

        private void DrawPhotoDevelopment()
        {
            if (makeupStep == MakeupStep.Palette || makeupStep == MakeupStep.Intro)
            {
                bool seated = makeupStep == MakeupStep.Intro && dialogueIndex >= 3;
                DrawWorkspaceBackground(Art(seated ? "AtMirror" : "Nervous"));
                return;
            }
            DrawWorkspaceBackground(mirrorIllustration);
            Fill(Stage, new Color(0.16f, 0.095f, 0.07f, 0.64f));
            float arrival = Mathf.SmoothStep(0, 1, photoElapsed / ShutterTime);
            var camera = new Rect(591.5f, Mathf.Lerp(-375, 22, arrival), 417, 371);
            GUI.DrawTexture(camera, instantCameraArt, ScaleMode.ScaleToFit);
            float flash = Mathf.Clamp01(1 - Mathf.Abs(photoElapsed - ShutterTime - 0.08f) / 0.15f);
            if (flash > 0)
                Fill(Stage, new Color(1, 0.97f, 0.88f, flash * 0.88f));

            Vector2 printProgress = PhotoProgress(photoElapsed - FeedTime);
            float slotY = camera.y + camera.height * 0.87f;
            // Only blank paper is visible during ejection. Keep it in stage coordinates.
            if (printProgress.x > 0 && printProgress.x < 1)
            {
                float height = 405 * printProgress.x;
                Fill(new Rect(636, slotY, 328, height), Cream);
                if (height > 56)
                    Fill(new Rect(654, slotY, 292, Mathf.Min(320, height - 56)), new Color(0.22f, 0.16f, 0.20f));
            }
            else if (printProgress.x >= 1)
            {
                float drop = Mathf.SmoothStep(0, 1, (photoElapsed - FeedTime - 0.88f) / 0.24f);
                DrawInstantPrint(new Rect(636, slotY + 45 * drop, 328, 405), printProgress.y, replayFromPocket ? progress.Look : null);
                if (printProgress.y < 1)
                    Text(new Rect(595, 812, 410, 47), "Снимок проявляется", button, Cream);
            }
            if (!paused) AdvancePhoto(Time.frameCount, Time.unscaledDeltaTime);
        }

        private void DrawPhotoReview()
        {
            if (makeupStep == MakeupStep.Palette || makeupStep == MakeupStep.Intro)
            {
                bool seated = makeupStep == MakeupStep.Intro && dialogueIndex >= 3;
                DrawWorkspaceBackground(Art(seated ? "AtMirror" : "Nervous"));
                return;
            }
            DrawWorkspaceBackground(mirrorIllustration);
            Fill(Stage, new Color(0.16f, 0.095f, 0.07f, 0.70f));
            DrawInstantPrint(ReviewedPrint, 1, replayFromPocket ? progress.Look : null);
            Vector2 pointer = Pointer();
            if (ReviewedPrint.Contains(pointer))
                Border(ReviewedPrint, Honey, 2);
            DrawDeskButton(ReplayPhoto, "Посмотреть ещё раз", pointer);
            DrawDeskButton(ExitPhoto, "К чемодану", pointer);
        }

        // The three frames share the same 724px portrait and slightly tilted eye line.
        private void DrawPhotoMakeup(Rect photo, int[] look)
        {
            void Dab(Cosmetic kind, float x, float y, float w, float h)
            {
                int i = (int)kind;
                if (look == null || i >= look.Length || look[i] < 0) return;
                Rect area = MapZone(photo, new Rect((x-w/2)/724, (y-h/2)/724, w/724, h/724));
                Matrix4x4 old = TurnDrawingAt(area.center, -10);
                DrawPigment(area, Options[i][look[i]].Tint);
                GUI.matrix = old;
            }
            Dab(Cosmetic.Blush, 332, 255, 87, 47);
            Dab(Cosmetic.Blush, 443, 234, 63, 39);
            Dab(Cosmetic.Shadow, 322, 202, 71, 22);
            Dab(Cosmetic.Shadow, 435, 182, 63, 21);
            Dab(Cosmetic.Lipstick, 400, 293, 84, 23);
            if (look != null && look.Length > (int)Cosmetic.Lashes)
            {
                float weight = 5 + Mathf.Max(0, look[(int)Cosmetic.Lashes]) * 2;
                Dab(Cosmetic.Liner, 322, 211, 64, 7);
                Dab(Cosmetic.Liner, 435, 191, 55, 7);
                Dab(Cosmetic.Lashes, 297, 218, 28, weight);
                Dab(Cosmetic.Lashes, 458, 188, 24, weight);
            }
        }

        private void DrawInstantPrint(Rect print, float development, int[] look = null)
        {
            Fill(new Rect(print.x + 5, print.y + 7, print.width, print.height), new Color(0.12f, 0.08f, 0.07f, 0.30f));
            Fill(print, Cream);
            float side = Mathf.Min(print.width * .888f, print.height * .79f);
            var photo = new Rect(print.center.x - side/2, print.y + print.height*.047f, side, side);
            Fill(photo, new Color(0.54f, 0.66f, 0.60f));
            var clothes = look != null ? progress.Outfit : outfit;
            bool dressed = clothes != null && clothes.Ready;
            if (dressed)
            {
                GUI.DrawTextureWithTexCoords(photo, Art("DatePortraits"),
                    new Rect((clothes.Top + .004f) / 3, .004f, .992f / 3, .992f));
                DrawGarment(MapZone(photo, new Rect(.247f + .23f * clothes.Place,
                    clothes.Place == 1 ? .69f : .63f, .097f, .097f)), clothes.Pin);
                DrawPhotoMakeup(photo, look ?? appliedLook);
            }
            else
            {
                float width = photo.height * NadyaPortraitSize.x / NadyaPortraitSize.y;
                Rect portrait = new Rect(photo.center.x - width / 2, photo.y, width, photo.height);
                DrawNadyaPortrait(portrait);
                DrawCosmeticLayers(portrait, look ?? appliedLook);
                DrawSmile(portrait, 1);
            }
            if (development < 1)
                Fill(photo, new Color(0.22f, 0.16f, 0.20f, 1 - development));
            if (development >= 1)
                DrawDedication(print);
        }

    }
}
