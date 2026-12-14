using System.Collections.Generic;
using UnityEngine;

namespace SNimiYaDoma
{
    public sealed partial class NadyaStory
    {
        private static readonly Color Ink = new Color(0.13f, 0.095f, 0.071f);
        private static readonly Color Panel = new Color(0.16f, 0.115f, 0.085f, 0.94f);
        private static readonly Color Cream = new Color(0.98f, 0.91f, 0.75f);
        private static readonly Color Muted = new Color(0.83f, 0.74f, 0.60f);
        private static readonly Color Honey = new Color(0.92f, 0.69f, 0.39f);
        private static readonly Color Sage = new Color(0.71f, 0.80f, 0.57f);
        private static readonly Rect Stage = new Rect(0, 0, Width, Height);
        private static readonly Rect ContinueArea = new Rect(1248, 732, 218, 58);

        private GUIStyle title;
        private GUIStyle body;
        private GUIStyle small;
        private GUIStyle button;
        private GUIStyle buttonLeft;
        private Texture2D circle;
        private readonly Dictionary<Texture2D, Texture2D> silhouettes = new Dictionary<Texture2D, Texture2D>();

        private static float ScreenScale()
        {
            return Mathf.Max(0.001f, Mathf.Min(Screen.width / Width, Screen.height / Height));
        }

        private static Vector2 ScreenOrigin(float scale)
        {
            return new Vector2((Screen.width - Width * scale) / 2, (Screen.height - Height * scale) / 2);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            EnsureStyles();
            float scale = ScreenScale();
            Vector2 origin = ScreenOrigin(scale);
            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1));
            GUI.BeginGroup(Stage);

            if (page != Page.Closed) DrawPage();
            else if (memoryZoom > 0) DrawMemoryZoom();
            else switch (view)
            {
                case View.Makeup: DrawMakeup(); break;
                case View.DemoEnd: DrawDemoEnd(); break;
                case View.Prologue:
                    DrawWorkspaceBackground(Art(dialogueIndex < 2 ? "Birthday" : "Doorway"));
                    break;
                case View.Window:
                    DrawWorkspaceBackground(Art("ViewOutside"));
                    DrawButton(CabinetBack, "Назад");
                    break;
                case View.Letter:
                case View.Writing:
                    DrawRecipe();
                    break;
                case View.Onion:
                    DrawOnion();
                    break;
                case View.GrandmaFrying:
                    DrawGrandmaFrying();
                    break;
                case View.Peeling:
                    DrawPeeling();
                    break;
                case View.Palette:
                case View.Snapshot:
                case View.Ticket:
                case View.Case:
                case View.Doll:
                case View.Dresser:
                    DrawMemory();
                    break;
                case View.Preparation:
                    DrawPreparation();
                    break;
                case View.Grating:
                    DrawGrating();
                    break;
                case View.Frying:
                    DrawFrying();
                    break;
                case View.Meal:
                    DrawMeal();
                    break;
                default:
                    DrawSideView();
                    break;
            }

            if (page == Page.Closed && !transitioning) DrawPageTabs();
            if (openCabinet.HasValue)
                DrawCabinet(openCabinet.Value);
            if (!transitioning && page == Page.Closed && notice != null && Time.unscaledTime < noticeUntil && !HasDialogue && !openCabinet.HasValue)
                DrawNotice();
            if (HasDialogue)
                DrawDialogue();
            if (fade > 0)
                Fill(Stage, new Color(0.08f, 0.052f, 0.034f, fade));

            if (paused) DrawPause();
            GUI.EndGroup();
            GUI.matrix = oldMatrix;
        }

        private void EnsureStyles()
        {
            if (body != null)
                return;

            title = MakeStyle(31, FontStyle.Bold, TextAnchor.UpperLeft);
            body = MakeStyle(24, FontStyle.Normal, TextAnchor.UpperLeft);
            small = MakeStyle(19, FontStyle.Normal, TextAnchor.UpperLeft);
            button = MakeStyle(23, FontStyle.Normal, TextAnchor.MiddleCenter);
            buttonLeft = MakeStyle(23, FontStyle.Bold, TextAnchor.UpperLeft);
            circle = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            circle.hideFlags = HideFlags.HideAndDontSave;
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                    circle.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(32 - distance)));
                }
            }
            circle.Apply();
        }

        private void OnDestroy()
        {
            if (readyBell != null) Destroy(readyBell);
            if (shadowLayer != null) Destroy(shadowLayer);
            ReleaseOnion();
            if (flourPile != null) Destroy(flourPile);
            if (saltPile != null) Destroy(saltPile);
            ReleasePotato();
            foreach (var layer in cheekLayers) if (layer != null) Destroy(layer);
            if (windowGlow != null) Destroy(windowGlow);
            if (coverShade != null) Destroy(coverShade);
            ReleaseMakeupDetails();
            if (circle != null)
                Destroy(circle);
            if (cosmeticBrush != null)
                Destroy(cosmeticBrush);
            if (foundationBrush != null)
                Destroy(foundationBrush);
            if (mirrorGlass != null)
                Destroy(mirrorGlass);
            if (makeupTap != null)
                Destroy(makeupTap);
            foreach (Texture2D layer in targetLayers)
                if (layer != null)
                    Destroy(layer);
            foreach (Texture2D layer in linerLayers)
                if (layer != null)
                    Destroy(layer);
            foreach (Texture2D layer in lashLayers)
                if (layer != null)
                    Destroy(layer);
            foreach (Texture2D silhouette in silhouettes.Values)
                Destroy(silhouette);
        }

        private GUIStyle MakeStyle(int size, FontStyle weight, TextAnchor anchor)
        {
            return new GUIStyle(GUI.skin.label)
            {
                font = interfaceFont != null ? interfaceFont : GUI.skin.font,
                fontSize = size,
                fontStyle = weight,
                alignment = anchor,
                wordWrap = true
            };
        }

        private void DrawSideView()
        {
            Fill(Stage, Ink);
            if (roomBackground != null)
                GUI.DrawTexture(Stage, roomBackground, ScaleMode.StretchToFill);
            else
                DrawBackdropFallback();
            if (memoryZoom > 0) SoftenBackground();
            DrawWindowLight();

            Vector2 pointer = Pointer();
            bool canHover = SideControls && !openCabinet.HasValue;
            if (IsBedroom)
            {
                DrawKeepsakes(canHover, pointer);
                Rect paper = FindArea(Spot.Letter);
                if (letterSprite != null)
                    DrawSceneSprite(paper, letterSprite, canHover && SpriteContains(paper, letterSprite, pointer));
                else
                    Fill(new Rect(paper.x + 14, paper.y + 13, paper.width - 28, paper.height - 26), Cream);
                DrawPerson(adultNadya, playerX, FloorY, 432, facingLeft, moving, new Color(0.39f, 0.41f, 0.26f));
                if (memoryZoom <= 0) DrawBedroomTasks();
            }
            else
            {
                DrawFixtures(null, pointer, canHover);
                Vector2 feet = StoolFeet;
                if (!carryingStool || liftingStool)
                    DrawStool(feet, canHover && SpriteContains(StoolArea(feet), stoolArt, pointer));
                else
                    Ellipse(new Rect(stoolTarget - 52, feet.y - 7, 104, 13), new Color(.95f,.8f,.46f,.48f));
                if (tableSet)
                    DrawSetTable();

                if (kitchenPhase < KitchenPhase.PlacePan)
                    DrawSceneSprite(HangingPan, Art("PanHook"));
                if (kitchenPhase != KitchenPhase.StorePot) DrawSideStove(canHover, pointer);
                float step = kitchenPhase == KitchenPhase.PlacePan ? Mathf.Sin(panMove * Mathf.PI) : 0;
                DrawPerson(grandmother, 1220 - 83 * step, FloorY - 5, 394, true, step > .1f, new Color(0.52f, 0.30f, 0.27f));
                Texture2D child = standingOnStool && !AtWindow && childBack != null ? childBack : youngNadya;
                float floor = standingOnStool ? StoolArea(StoolFeet).y + 13 : FloorY + 9;
                DrawPerson(child, playerX, floor, 304, standingOnStool ? AtWindow : facingLeft, moving, new Color(.40f,.47f,.32f));
                if (carryingStool && !liftingStool)
                    DrawStool(new Vector2(playerX + (facingLeft ? -42 : 42), floor - 35), false);
                if (kitchenPhase == KitchenPhase.StorePot) DrawSideStove(canHover, pointer);
                if (kitchenIntroComplete)
                    DrawKitchenTasks();
            }

            if (canHover && !pullingStool && SpriteContains(StoolArea(StoolFeet), stoolArt, pointer) && !IsBedroom)
                DrawHoverName(pointer, standingOnStool ? "Слезть" : "Залезть · потянуть, чтобы передвинуть");
            else if (canHover && TryHotspot(pointer, out Hotspot spot))
            {
                if (!IsBedroom && !Contents.ContainsKey(spot.Id) && SideHotspotTexture(spot.Id) == null)
                    DrawKitchenFixtureOutline(spot.Id);
                DrawHoverName(pointer, SpotName(spot.Id));
            }
        }

        private void DrawSideStove(bool canHover, Vector2 pointer)
        {
            if (kitchenPhase == KitchenPhase.Search || kitchenPhase == KitchenPhase.ClearStove)
            {
                Rect stove = FindArea(Spot.Stove);
                DrawSceneSprite(stove, stovePot, canHover && kitchenPhase == KitchenPhase.ClearStove && SpriteContains(stove, stovePot, pointer));
            }
            if (kitchenPhase == KitchenPhase.StorePot && !openCabinet.HasValue)
                DrawSceneSprite(new Rect(playerX - 56, (standingOnStool ? StoolArea(StoolFeet).y : FloorY) - 189, 112, 90), stovePot);
            if (kitchenPhase == KitchenPhase.PlacePan)
            {
                float t = Mathf.SmoothStep(0, 1, panMove);
                Vector2 pos = Vector2.Lerp(HangingPan.center, PanOnStove.center, t);
                pos.y -= Mathf.Sin(t * Mathf.PI) * 32;
                var old = TurnDrawingAt(pos, 90 * t);
                float height = Mathf.Lerp(HangingPan.height, PanOnStove.width, t);
                float width = Mathf.Lerp(HangingPan.width, PanOnStove.height, t);
                DrawSceneSprite(new Rect(pos.x - width / 2, pos.y - height / 2, width, height), Art("PanHook"));
                GUI.matrix = old;
            }
            if (kitchenPhase >= KitchenPhase.LightStove) DrawPanOnStove();
        }

        private static readonly Rect PanOnStove = new Rect(990, 419, 133, 75);
        private void DrawPanOnStove()
        {
            DrawSceneSprite(PanOnStove, panSide);
        }

        private void DrawKitchenFixtureOutline(Spot spot)
        {
            switch (spot)
            {
                case Spot.Window:
                    if (standingOnStool && AtWindow) OutlineRectangle(new Rect(0, 125, 165, 380));
                    break;
                case Spot.Table:
                    OutlineRectangle(FindArea(Spot.Table));
                    break;
                case Spot.StoveControl:
                    for (int i = 0; i < 5; i++)
                    {
                        float x = 989 + i * 36;
                        Trace(new Vector2(x - 8, 518), new Vector2(x - 5, 509), new Vector2(x + 5, 509),
                            new Vector2(x + 9, 518), new Vector2(x + 5, 527), new Vector2(x - 5, 527));
                    }
                    break;
            }
        }

        private static void Trace(params Vector2[] outline)
        {
            Matrix4x4 original = GUI.matrix;
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 from = outline[i];
                Vector2 to = outline[(i + 1) % outline.Length];
                Vector2 edge = to - from;
                TurnDrawingAt(from, Mathf.Atan2(edge.y, edge.x) * Mathf.Rad2Deg);
                Fill(new Rect(from.x, from.y - 1, edge.magnitude + 1, 2), Cream);
                GUI.matrix = original;
            }
        }

        private void DrawHoverName(Vector2 pointer, string value)
        {
            float width = small.CalcSize(new GUIContent(value)).x + 26;
            Rect label = new Rect(Mathf.Clamp(pointer.x - width / 2, 20, Width - width - 20),
                Mathf.Max(12, pointer.y - 77), width, 36);
            Fill(label, Panel);
            Text(new Rect(label.x + 11, label.y + 3, width - 18, 30), value, small, Cream);
        }

        private Rect FindArea(Spot id)
        {
            if (hotspots != null)
            {
                foreach (Hotspot spot in hotspots)
                {
                    if (spot.Id == id)
                        return HotspotArea(spot);
                }
            }
            return Rect.zero;
        }

        private void DrawBackdropFallback()
        {
            Fill(new Rect(0, 0, Width, 700), new Color(0.54f, 0.47f, 0.36f));
            Fill(new Rect(0, 700, Width, 200), new Color(0.47f, 0.30f, 0.18f));
            foreach (Hotspot spot in hotspots)
            {
                Rect area = HotspotArea(spot);
                Fill(area, new Color(0.39f, 0.26f, 0.17f));
                Text(area, SpotName(spot.Id), button, Cream);
            }
        }

        private Texture2D[] walkFrames;

        private void LoadWalkFrames()
        {
            var frames = new Texture2D[4];
            for (int i = 0; i < frames.Length; i++)
            {
                frames[i] = Resources.Load<Texture2D>("NadyaWalk/Walk0" + (3 * i));
                if (frames[i] == null) return;
            }
            walkFrames = frames;
        }

        // Original 2560 × 1440 animation sheets. Align each planted foot to the floor.
        private static void DrawWalkPose(Texture2D pose, float x, float floor, float height,
            bool flipped, float center, float bottom, float canvasHeight)
        {
            const float span = 336f;
            float width = height * span / canvasHeight;
            float dx = flipped ? -span : span;
            var uv = new Rect((center - dx/2) / 2560f, (1440f - bottom) / 1440f, dx / 2560f, canvasHeight / 1440f);
            GUI.DrawTextureWithTexCoords(new Rect(x - width/2, floor - height, width, height), pose, uv);
        }

        private readonly Texture2D[] childPoses = new Texture2D[5];
        private static readonly string[] ChildPoseNames = { "Child00", "Child03", "Child06", "Child09", "ChildIdle" };
        private static readonly float[] ChildFeet = { 1316, 1320, 1315, 1318 };

        private void DrawPerson(Texture2D portrait, float x, float floor, float height, bool flipped, bool walking, Color coat)
        {
            Ellipse(new Rect(x - height * 0.18f, floor - 8, height * 0.36f, 15), new Color(0.12f, 0.08f, 0.05f, 0.36f));
            if (walking && portrait == adultNadya && IsBedroom && walkFrames != null)
            {
                DrawWalkPose(walkFrames[walkFrame % walkFrames.Length], x, floor, height, flipped,
                    364, walkFrame % 2 == 0 ? 1313 : 1317, 720);
                return;
            }
            if (!IsBedroom && portrait == youngNadya)
            {
                // Land on frames 03 and 09 as Footstep crosses each step boundary.
                int i = (Mathf.FloorToInt(childTravel * 2 / StepLength) + 1) % 4;
                int slot = walking ? i : 4;
                if (childPoses[slot] == null)
                    childPoses[slot] = Resources.Load<Texture2D>("NadyaWalk/" + ChildPoseNames[slot]);
                var pose = childPoses[slot];
                if (pose != null)
                {
                    DrawWalkPose(pose, x, floor, height, flipped, walking ? 360 : 352,
                        walking ? ChildFeet[i] : 1317, 628);
                    return;
                }
            }
            float bob = walking ? Mathf.Abs(Mathf.Sin(WalkPhase)) * 5 : 0;
            var bounds = new Rect(x - height * 0.31f, floor - height - bob, height * 0.62f, height);
            Matrix4x4 original = GUI.matrix;
            if (flipped)
                GUIUtility.ScaleAroundPivot(new Vector2(-1, 1), new Vector2(x, floor));
            if (portrait != null)
                DrawSceneSprite(bounds, portrait);
            else
                DrawPersonFallback(x, floor, height, bob, walking, coat);
            GUI.matrix = original;
        }

        private void DrawPersonFallback(float x, float feet, float h, float bob, bool walking, Color coat)
        {
            Color skin = new Color(0.82f, 0.62f, 0.45f);
            Color hair = new Color(0.28f, 0.17f, 0.11f);
            if (coat.r > 0.5f)
                hair = new Color(0.70f, 0.64f, 0.54f);
            float y = feet - h - bob;
            Ellipse(new Rect(x - h * 0.13f, y + h * 0.03f, h * 0.17f, h * 0.23f), hair);
            Ellipse(new Rect(x - h * 0.12f, y + h * 0.017f, h * 0.026f, h * 0.08f), hair);
            Ellipse(new Rect(x - h * 0.067f, y + h * 0.065f, h * 0.14f, h * 0.20f), skin);
            Ellipse(new Rect(x + h * 0.037f, y + h * 0.125f, h * 0.051f, h * 0.055f), skin);
            Ellipse(new Rect(x + h * 0.028f, y + h * 0.109f, h * 0.016f, h * 0.02f), Ink);
            Ellipse(new Rect(x - h * 0.135f, y + h * 0.23f, h * 0.23f, h * 0.43f), coat);
            Ellipse(new Rect(x - h * 0.03f, y + h * 0.29f, h * 0.068f, h * 0.33f), new Color(coat.r * 0.83f, coat.g * 0.83f, coat.b * 0.83f));
            Ellipse(new Rect(x - h * 0.025f, y + h * 0.57f, h * 0.045f, h * 0.093f), skin);
            float stride = walking ? Mathf.Sin(WalkPhase) * h * 0.063f : 0;
            DrawLeg(x - h * 0.083f, y + h * 0.57f, feet, h, stride);
            DrawLeg(x - h * 0.008f, y + h * 0.57f, feet, h, -stride);
        }

        private void DrawLeg(float x, float y, float feet, float h, float stride)
        {
            Color trouser = new Color(0.28f, 0.24f, 0.18f);
            Ellipse(new Rect(x + stride / 2, y, h * 0.085f, feet - y - h * 0.025f), trouser);
            Ellipse(new Rect(x + stride - 2, feet - h * 0.052f, h * 0.12f, h * 0.05f), Ink);
        }

        private void DrawStool(Vector2 feet, bool hovered)
        {
            Rect area = StoolArea(feet);
            if (stoolArt != null)
            {
                DrawSceneSprite(area, stoolArt, hovered);
                return;
            }

            Color wood = new Color(0.45f, 0.25f, 0.14f);
            Fill(new Rect(area.x + 14, area.y + 17, 15, area.height - 17), wood);
            Fill(new Rect(area.xMax - 29, area.y + 17, 15, area.height - 17), wood);
            Fill(new Rect(area.x, area.y, area.width, 22), Honey);
        }

        private void DrawSetTable()
        {
            if (!mixFinished)
            {
                DrawSceneSprite(new Rect(727,398,235,79), Art("Groceries"));
                return;
            }
            DrawSceneSprite(new Rect(734, 434, 67, 45), bowlArt);
            DrawSceneSprite(new Rect(806, 417, 45, 59), graterArt);
            DrawSceneSprite(new Rect(855, 448, 40, 26), eggShell);
            DrawSceneSprite(new Rect(886, 419, 37, 54), ItemTexture(Item.Flour));
            DrawSceneSprite(new Rect(925, 431, 28, 43), ItemTexture(Item.Salt));
        }

        private void DrawCounterItem(Rect area, Texture2D texture, bool hovered)
        {
            Rect r = FittedSprite(area, texture);
            Ellipse(new Rect(r.x + r.width*.08f, r.yMax-10, r.width*.9f, 15),new Color(.25f,.12f,.045f,.24f));
            DrawSceneSprite(area,texture,hovered);
        }

        private static bool InsidePath(Vector2[] path, Vector2 point)
        {
            bool inside = false;
            for (int i = 0, j = path.Length - 1; i < path.Length; j = i++)
            {
                Vector2 a = path[i];
                Vector2 b = path[j];
                if ((a.y > point.y) != (b.y > point.y)
                    && point.x < a.x + (b.x - a.x) * (point.y - a.y) / (b.y - a.y))
                    inside = !inside;
            }
            return inside;
        }

        private Texture2D familyPrint;
        private float familyStarted = -1;

        private void DrawDemoEnd()
        {
            DrawWorkspaceBackground(roomBackground);
            Fill(Stage, new Color(0.16f, 0.09f, 0.06f, 0.73f));
            if (familyStarted < 0)
            {
                familyStarted = Time.unscaledTime;
                familyPrint = Resources.Load<Texture2D>("FamilyPrint");
            }
            float elapsed = Time.unscaledTime - familyStarted;
            if (elapsed < 4)
            {
                DrawWorkspaceBackground(Art("TimerRoom"));
                Fill(Stage, new Color(.15f,.08f,.04f,.08f));
                float run = Mathf.SmoothStep(0,1,(elapsed-.9f)/2.8f);
                walkFrame = (int)(elapsed * 13);
                DrawPerson(adultNadya, 248 + run*582, 826-run*163, 538-run*105, elapsed<.85f, run>0 && run<1, Ink);
                DrawSceneSprite(new Rect(Mathf.SmoothStep(104,26,elapsed/.85f), Mathf.SmoothStep(458,557,elapsed/.85f),150,126),cameraArt);
                DrawQuest("Семейное фото",new[]{ elapsed<1 ? "Надя ставит таймер…" : "Улыбаемся!   "+Mathf.CeilToInt(4-elapsed) });
                return;
            }
            if (!snapped) { snapped=true; PlaySound(shutter); }
            float reveal = Mathf.SmoothStep(0, 1, (elapsed-4) / 1.6f);
            var paper = new Rect(333, 35, 934, 694);
            var image = new Rect(357, 59, 886, 591);
            Matrix4x4 old = TurnDrawingAt(paper.center, -1.6f);
            DrawPaper(paper);
            GUI.DrawTexture(image, familyPrint, ScaleMode.ScaleAndCrop);
            if (reveal < 1) Fill(image, new Color(.21f, .16f, .18f, 1 - reveal));
            Text(new Rect(346, 654, 908, 65), "Мой день рождения. Наконец-то все в кадре.", button, DeskInk);
            GUI.matrix = old;
            if(elapsed<4.3f) Fill(Stage,new Color(1,.96f,.86f,1-(elapsed-4)/.3f));
            DrawDeskButton(ExitPhoto, "Сыграть снова", Pointer());
        }

        private void DrawBedroomTasks()
        {
            DrawQuest("День рождения", new[] {
                Check(progress.Camera ? "Polaroid" : progress.CaseOpen ? "Взять Polaroid" : progress.LenaHint ? "Открыть чемодан" : "Осмотреть палетку", progress.Camera),
                Check(progress.Film ? "Фотобумага" : progress.Key ? "Проверить комод" : progress.GrandmaHint ? "Открыть матрёшку" : "Прочитать рецепт", progress.Film)
            });
        }

        private void DrawKitchenTasks()
        {
            if (kitchenPhase != KitchenPhase.Search)
            {
                DrawQuest("Кухня бабушки", new[] { SideKitchenHint() });
                return;
            }
            DrawQuest("Драники с бабушкой", new[]
            {
                Check("Миска и тёрка", collected.Contains(Item.Bowl) && collected.Contains(Item.Grater)),
                Check("Картошка " + PotatoCount() + "/3 и лук", PotatoCount() == 3 && collected.Contains(Item.Onion)),
                Check("Яйцо, мука и соль", collected.Contains(Item.Egg) && collected.Contains(Item.Flour) && collected.Contains(Item.Salt)),
                Check("Накрыть стол", tableSet)
            });
        }

        private string SideKitchenHint()
        {
            switch (kitchenPhase)
            {
                case KitchenPhase.FetchCream: return standingOnStool ? "Слезь с табурета и подойди к холодильнику." : "Достань сметану из холодильника.";
                case KitchenPhase.ClearStove: return standingOnStool && AtStove
                    ? "Сними кастрюлю с плиты." : StoveHint;
                case KitchenPhase.StorePot: return openCabinet == Spot.Drawer
                    ? "Поставь кастрюлю в центр ящика."
                    : standingOnStool ? "Слезь с табурета." : AtTable ? "Отодвинь табурет." : "Открой нижний ящик для кастрюли.";
                case KitchenPhase.PlacePan: return "Бабушка ставит сковороду.";
                case KitchenPhase.LightStove: return !standingOnStool || !AtStove ? StoveHint : "Нажми на ручку конфорки.";
                default: return "Подойди к плите.";
            }
        }

        private static string Check(string value, bool done)
        {
            return (done ? "✓  " : "·  ") + value;
        }

        private static Rect QuestArea(int count) => new Rect(24, 21, 365, Mathf.Max(164, 101 + count * 25));
        private Rect KitchenQuestArea => QuestArea(kitchenPhase == KitchenPhase.Search ? 4 : 1);

        private void DrawQuestPaper(Rect area)
        {
            if (questPanel != null)
                StoryPaper.Panel(area, questPanel);
            else
                Fill(area, Cream);
        }

        private void DrawQuest(string heading, string[] lines)
        {
            DrawQuestPaper(QuestArea(lines.Length));
            Text(new Rect(58, 48, 295, 35), heading, body, Ink);
            float y = 81;
            foreach (string line in lines)
            {
                Text(new Rect(58, y, 295, lines.Length == 1 ? 72 : 26), line, small, Ink);
                y += 26;
            }
        }

        private void DrawCabinet(Spot spot)
        {
            Texture2D background = CabinetTexture(spot);
            if (background != null)
                GUI.DrawTexture(Stage, background, ScaleMode.StretchToFill);
            else
                Fill(Stage, Panel);
            Vector2 pointer = Pointer();
            // The new cupboard and refrigerator backgrounds already include the doors and shelves.
            if (spot == Spot.Drawer) DrawFixtures(spot, pointer, true);
            if (spot == Spot.Drawer && kitchenPhase == KitchenPhase.StorePot)
            {
                bool over = PotInDrawer.Contains(pointer);
                Ellipse(new Rect(608, 449, 358, 86), new Color(0.99f, 0.83f, 0.52f, over ? 0.75f : 0.39f));
                DrawSceneSprite(new Rect(pointer.x - 117, pointer.y - 143, 234, 180), stovePot);
            }
            else if (spot == Spot.Drawer && kitchenPhase >= KitchenPhase.PlacePan)
                DrawSceneSprite(PotInDrawer, stovePot);
            if (spot == Spot.Fridge)
            {
                if (collected.Contains(Item.Egg))
                    DrawSceneSprite(CabinetItemArea(Item.Egg), Art("EggTrayFive"));
                bool hovered = kitchenPhase == KitchenPhase.FetchCream && SpriteContains(CreamArea, sourCream, pointer);
                DrawSceneSprite(CreamArea, sourCream, hovered);
                if (hovered) DrawHoverName(pointer, "Сметана");
            }
            DrawKitchenTasks();

            foreach (Item item in Contents[spot])
            {
                if (!IsCabinetItemVisible(item))
                    continue;

                Rect area = CabinetItemArea(item);
                Texture2D texture = CabinetSprite(item);
                bool hovered = !KitchenQuestArea.Contains(pointer) && SpriteContains(area, texture, pointer);
                if (texture != null)
                    DrawSceneSprite(area, texture, hovered);
                else
                    DrawCard(area, ItemName(item), "Взять", true, false);
                if (hovered)
                    DrawHoverName(pointer, ItemName(item));
            }

            Texture2D cover = CabinetCoverTexture(spot);
            if (cover != null)
            {
                Rect coverArea = CabinetCoverArea(spot);
                bool hovered = SpriteContains(coverArea, cover, pointer);
                DrawSceneSprite(coverArea, cover, hovered);
                if (hovered)
                    DrawHoverName(pointer, "Отодвинуть");
            }
            else if ((spot == Spot.Drawer && drawerCleared) || (spot == Spot.Fridge && fridgeCleared))
            {
                bool jar = spot == Spot.Fridge;
                Rect area = CabinetCoverArea(spot);
                float elapsed = Time.unscaledTime - (jar ? jarMovedAt : clothMovedAt);
                area.x = Mathf.SmoothStep(area.x, jar ? 817 : 137, elapsed / .34f);
                DrawSceneSprite(area, jar ? coverJar : coverCloth);
            }

            if (page == Page.Closed && notice != null && Time.unscaledTime < noticeUntil)
                DrawNotice();
            DrawButton(CabinetBack, "Назад");
        }

        private Texture2D CabinetTexture(Spot spot)
        {
            switch (spot)
            {
                case Spot.Buffet: return buffetBackground;
                case Spot.Drawer: return lowerDrawerBackground;
                case Spot.Fridge: return fridgeBackground;
                case Spot.Cupboard: return upperCabinetBackground;
                default: return null;
            }
        }

        private Rect SpriteUv(Texture2D texture)
        {
            // The ticket has large transparent margins above and below the printed stock.
            if (texture != null && texture == ticketArt) return new Rect(.05f, .26f, .93f, .52f);
            if (spriteFrames != null)
            {
                foreach (SpriteFrame frame in spriteFrames)
                {
                    if (frame.Texture == texture)
                        return frame.Uv;
                }
            }
            return new Rect(0, 0, 1, 1);
        }

        private Rect FittedSprite(Rect area, Texture2D texture)
        {
            Rect uv = SpriteUv(texture);
            float width = texture.width * uv.width;
            float height = texture.height * uv.height;
            if (width <= 0 || height <= 0)
                return area;

            float scale = Mathf.Min(area.width / width, area.height / height);
            return new Rect(area.center.x - width * scale / 2, area.center.y - height * scale / 2,
                width * scale, height * scale);
        }

        private void DrawSceneSprite(Rect area, Texture2D texture, bool hovered = false)
        {
            if (texture == null)
                return;
            Rect sprite = FittedSprite(area, texture);
            Rect uv = SpriteUv(texture);
            if (hovered && texture.isReadable)
            {
                Texture2D mask = Silhouette(texture);
                Color oldColor = GUI.color;
                GUI.color = Cream;
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 4;
                    var offset = new Rect(sprite.x + Mathf.Cos(angle) * 3, sprite.y + Mathf.Sin(angle) * 3, sprite.width, sprite.height);
                    GUI.DrawTextureWithTexCoords(offset, mask, uv, true);
                }
                GUI.color = oldColor;
            }
            GUI.DrawTextureWithTexCoords(sprite, texture, uv, true);
        }

        private Texture2D Silhouette(Texture2D texture)
        {
            if (silhouettes.TryGetValue(texture, out Texture2D cached))
                return cached;

            Color32[] pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, pixels[i].a > 76 ? pixels[i].a : (byte)0);

            var mask = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            mask.hideFlags = HideFlags.HideAndDontSave;
            mask.SetPixels32(pixels);
            mask.Apply(false, true);
            silhouettes.Add(texture, mask);
            return mask;
        }

        private bool SpriteContains(Rect area, Texture2D texture, Vector2 pointer)
        {
            if (texture == null)
                return area.Contains(pointer);
            Rect fitted = FittedSprite(area, texture);
            if (!fitted.Contains(pointer))
                return false;
            if (!texture.isReadable)
                return true;

            Rect uv = SpriteUv(texture);
            float u = uv.x + uv.width * (pointer.x - fitted.x) / fitted.width;
            float v = uv.y + uv.height * (1 - (pointer.y - fitted.y) / fitted.height);
            return texture.GetPixelBilinear(u, v).a > 0.30f;
        }

        private void DrawRunningWater()
        {
            float t = Time.unscaledTime;
            const float x = 304;
            const float y = 332;
            Color sheen = new Color(.8f, .94f, 1, .72f);
            Fill(new Rect(x - 6, y, 13, 144), new Color(.62f,.83f,.94f,.52f));
            for (int i = 0; i < 10; i++)
            {
                float f = Mathf.Repeat(t * 3 + i * .31f, 1);
                Fill(new Rect(x - 5 + i % 4 * 3, y + f * 132, 2, 14), sheen);
                float dx = (i % 2 == 0 ? 1 : -1) * (18 + i * 4) * f;
                Ellipse(new Rect(x + dx, y + 145 - 84 * f * (1 - f), 5, 7), sheen);
            }
        }

        private void DrawPreparation()
        {
            DrawWorkspaceBackground(preparationBackground);
            if (Time.unscaledTime < waterUntil) DrawRunningWater();
            Vector2 pointer = Pointer();
            bool active = !HasDialogue && !mixFinished && stirFinish <= 0;
            DrawBowl(BowlArea, active && draggedIngredient.HasValue && SpriteContains(BowlArea, BowlTexture(), pointer));

            foreach (Item item in Vegetables)
            {
                if (StateOf(item) == IngredientState.Grated || draggedIngredient == item)
                    continue;
                Rect area = VegetableArea(item);
                Texture2D texture = CurrentIngredientTexture(item);
                DrawCounterItem(area, texture, active && StateOf(item) != IngredientState.Peeled && SpriteContains(area, texture, pointer));
            }

            foreach (Item item in Additions)
            {
                Rect area = IngredientArea(item);
                if (StateOf(item) == IngredientState.Added)
                {
                    if (item == Item.Egg)
                        DrawSceneSprite(area, eggShell);
                    continue;
                }
                if (draggedIngredient != item)
                    DrawCounterItem(area, ItemTexture(item), active && gratedCount == Vegetables.Length && SpriteContains(area, ItemTexture(item), pointer));
            }

            DrawSceneSprite(GraterArea, graterArt, active && gratedCount == 0 && SpriteContains(GraterArea, graterArt, pointer));
            if (draggedIngredient != Item.Peeler && gratedCount == 0)
                DrawSceneSprite(PeelerArea, peelerArt, active && SpriteContains(PeelerArea, peelerArt, pointer));
            bool stirring = stirFinish > 0 || (draggedIngredient == Item.Spoon && BowlArea.Contains(pointer));
            if (stirring)
            {
                float turns = Mathf.Clamp01(mixingDistance / StirLength) + (stirFinish > 0 ? 1 - stirFinish / StirDuration : 0);
                float angle = turns * Mathf.PI * 2;
                Vector2 head = BowlArea.center + new Vector2(Mathf.Sin(angle) * 55, Mathf.Cos(angle) * 45);
                Matrix4x4 old = TurnDrawingAt(head, 206 + 22 * Mathf.Sin(angle));
                DrawSceneSprite(new Rect(head.x - 34, head.y - 27, 68, 182), spoonArt);
                GUI.matrix = old;
            }
            else if (draggedIngredient != Item.Spoon)
                DrawSceneSprite(SpoonArea, spoonArt, active && ReadyToMix() && SpriteContains(SpoonArea, spoonArt, pointer));

            if (draggedIngredient.HasValue && !stirring)
            {
                Item item = draggedIngredient.Value;
                Vector2 grip = IsPotato(item) && StateOf(item) == IngredientState.Raw && SinkArea.Contains(pointer)
                    ? new Vector2(304, 443) : pointer;
                DrawSceneSprite(new Rect(grip.x - 55, grip.y - 38, 110, 76), CurrentIngredientTexture(item));
            }

            DrawQuest("Готовим смесь", new[] { stirFinish > 0 ? "Перемешиваем…" : PreparationHint() });
            if (mixFinished)
                DrawButton(KitchenAction, "К плите");
        }

        private void DrawWorkspaceBackground(Texture2D texture)
        {
            Fill(Stage, new Color(0.41f, 0.27f, 0.18f));
            if (texture != null)
                GUI.DrawTexture(Stage, texture, ScaleMode.StretchToFill);
        }

        private Texture2D BowlTexture()
        {
            if (mixFinished && bowlMixed != null)
                return bowlMixed;
            if (gratedCount == Vegetables.Length && bowlGrated != null)
                return bowlGrated;
            return bowlTop != null ? bowlTop : bowlArt;
        }

        private void DrawBowl(Rect area, bool hovered)
        {
            DrawSceneSprite(area, BowlTexture(), hovered);
            if (mixFinished) return;
            Matrix4x4 old = GUI.matrix;
            if (stirFinish > 0) TurnDrawingAt(area.center, 360 * (1 - stirFinish / StirDuration));
            if (StateOf(Item.Egg) == IngredientState.Added)
                DrawSceneSprite(new Rect(area.center.x - 65, area.center.y - 63, 124, 90), crackedEgg);
            if (StateOf(Item.Flour) == IngredientState.Added)
                DrawSceneSprite(new Rect(area.center.x - 90, area.center.y - 9, 113, 78), Powder(false));
            if (StateOf(Item.Salt) == IngredientState.Added)
                DrawSceneSprite(new Rect(area.center.x + 19, area.center.y - 6, 70, 53), Powder(true));
            GUI.matrix = old;
            if (stirFinish > 0)
            {
                Color original = GUI.color;
                GUI.color = new Color(1, 1, 1, 1 - stirFinish / StirDuration);
                DrawSceneSprite(area, bowlMixed);
                GUI.color = original;
            }
        }

        private Texture2D flourPile, saltPile;

        // A soft uneven mound for flour, separate bright crystals for salt.
        private Texture2D Powder(bool salt)
        {
            Texture2D cached = salt ? saltPile : flourPile;
            if (cached != null) return cached;
            const int w = 224, h = 156;
            var pixels = new Color32[w * h];
            var random = new System.Random(salt ? 134 : 231);
            for (int k = 0; k < (salt ? 430 : 1300); k++)
            {
                float angle = (float)random.NextDouble() * 6.283f;
                float r = Mathf.Sqrt((float)random.NextDouble());
                int x = 112 + (int)(Mathf.Cos(angle) * r * 92);
                int y = 75 + (int)(Mathf.Sin(angle) * r * 49 + (1 - r) * 22);
                int size = salt ? random.Next(3, 10) : random.Next(7, 18);
                float shade = Mathf.Clamp01((y - 25) / 83f + (float)random.NextDouble() * .28f);
                Color light = salt ? Color.white : new Color(1, .95f, .81f);
                Color baseColor = Color.Lerp(new Color(.65f, .48f, .33f), light, shade);
                for (int dy = -size; dy <= size; dy++)
                for (int dx = -size; dx <= size; dx++)
                {
                    if (salt ? Mathf.Abs(dx) + Mathf.Abs(dy) > size : dx * dx + dy * dy > size * size) continue;
                    pixels[(y + dy) * w + x + dx] = dy < -size * .55f ?
                        Color.Lerp(baseColor, new Color(.43f, .31f, .18f), salt ? .5f : .09f) : baseColor;
                }
            }
            cached = new Texture2D(w, h, TextureFormat.RGBA32, false);
            cached.SetPixels32(pixels);
            cached.Apply(false, true);
            if (salt) saltPile = cached;
            else flourPile = cached;
            return cached;
        }

        private static Rect ResizeAtCenter(Rect rect, float width, float height)
        {
            Vector2 size = new Vector2(rect.width * width, rect.height * height);
            return new Rect(rect.center - size / 2, size);
        }

        private void DrawMeal()
        {
            Fill(Stage, Ink);
            if (mealIllustration != null)
            {
                GUI.DrawTexture(Stage, mealIllustration, ScaleMode.StretchToFill);
                return;
            }
            if (roomBackground != null)
                GUI.DrawTexture(Stage, roomBackground, ScaleMode.StretchToFill);
            Fill(Stage, new Color(0.16f, 0.085f, 0.038f, 0.31f));
            DrawPerson(grandmother, 1024, 637, 286, true, false, new Color(0.52f, 0.30f, 0.27f));
            DrawPerson(youngNadya, 552, 637, 221, false, false, new Color(0.40f, 0.47f, 0.32f));
            Ellipse(new Rect(432, 549, 733, 229), new Color(0.52f, 0.32f, 0.19f));
            Ellipse(new Rect(689, 579, 208, 112), Cream);
            for (int i = 0; i < 5; i++)
                Ellipse(new Rect(712 + i % 3 * 45, 600 + i / 3 * 27, 65, 33), i % 2 == 0 ? Honey : new Color(0.72f, 0.40f, 0.19f));
        }

        private void DrawNotice()
        {
            bool placeAbove = view == View.Case || view == View.Snapshot || (view == View.Side && !openCabinet.HasValue);
            var area = placeAbove ? new Rect(404, 21, 792, 120) : new Rect(328, 678, 944, 120);
            DrawQuestPaper(area);
            Text(new Rect(area.x + 52, area.y + 26, area.width - 104, area.height - 52), notice, button, Ink);
        }

        private void DrawDialogue()
        {
            DialogueLine line = dialogue[dialogueIndex];
            DrawQuestPaper(new Rect(59, 641, 1482, 231));
            Text(new Rect(128, 672, 870, 38), line.Speaker, buttonLeft, StoryPaper.Rust);
            Text(new Rect(128, 711, 1070, 130), line.Text, body, Ink);
            DrawButton(ContinueArea, "Далее");
            StoryPaper.Label(new Rect(ContinueArea.x, 799, ContinueArea.width, 34), "Пробел / Enter", small, Ink, TextAnchor.MiddleCenter);
        }

        private void DrawCard(Rect area, string label, string detail, bool active, bool chosen)
        {
            Fill(area, active ? Panel : new Color(0.20f, 0.17f, 0.13f));
            if (chosen || (active && area.Contains(Pointer())))
                Border(area, Honey, 3);
            Text(new Rect(area.x + 9, area.y + 12, area.width - 18, 36), label, button, active ? Cream : Muted);
            Text(new Rect(area.x + 10, area.y + 51, area.width - 20, 42), detail, small, active ? Honey : Sage);
        }

        private void DrawButton(Rect area, string label)
        {
            StoryPaper.Button(area, questPanel, label, button, area.Contains(Pointer()));
        }

        private static void Text(Rect bounds, string value, GUIStyle style, Color color)
        {
            StoryPaper.Label(bounds, value, style, color);
        }

        private static void Fill(Rect area, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void Ellipse(Rect area, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, circle, ScaleMode.StretchToFill);
            GUI.color = old;
        }

        private static void Border(Rect area, Color color, float thickness)
        {
            Fill(new Rect(area.x, area.y, area.width, thickness), color);
            Fill(new Rect(area.x, area.yMax - thickness, area.width, thickness), color);
            Fill(new Rect(area.x, area.y, thickness, area.height), color);
            Fill(new Rect(area.xMax - thickness, area.y, thickness, area.height), color);
        }

        private static string SpotName(Spot spot)
        {
            switch (spot)
            {
                case Spot.Doll: return "Матрёшка";
                case Spot.Case: return "Чемодан";
                case Spot.Dresser: return "Верхний ящик комода";
                case Spot.Palette: return "Палетка Лены";
                case Spot.Letter: return "Письмо с рецептом";
                case Spot.Window: return "Выглянуть в окно";
                case Spot.Drawer: return "Нижний ящик";
                case Spot.Buffet: return "Буфет";
                case Spot.Cupboard: return "Верхний шкафчик";
                case Spot.Fridge: return "Холодильник";
                case Spot.Stool: return "Табурет";
                case Spot.Stove: return "Плита";
                case Spot.StoveControl: return "Включить огонь";
                case Spot.PanStorage: return "Сковорода";
                default: return "Рабочий стол";
            }
        }
    }
}
