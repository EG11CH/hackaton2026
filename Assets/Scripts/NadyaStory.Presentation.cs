using System.Collections.Generic;
using UnityEngine;

namespace VseNaSvoihMestah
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
                case View.Letter:
                case View.Writing:
                    DrawRecipe();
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

            if (page == Page.Closed) DrawPageTabs();
            if (openCabinet.HasValue)
                DrawCabinet(openCabinet.Value);
            if (page == Page.Closed && notice != null && Time.unscaledTime < noticeUntil && !HasDialogue && !openCabinet.HasValue)
                DrawNotice();
            if (HasDialogue)
                DrawDialogue();
            if (fade > 0)
                Fill(Stage, new Color(0.08f, 0.052f, 0.034f, fade));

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
            buttonLeft = MakeStyle(27, FontStyle.Normal, TextAnchor.UpperLeft);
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
                if (pullingStool && !standingOnStool && Vector2.Distance(pointer, stoolGrab) > 24)
                    feet.x = Mathf.Clamp(pointer.x, buffetStool.x, movedStool.x);
                DrawStool(feet, canHover && SpriteContains(StoolArea(feet), stoolArt, pointer));
                if (tableSet)
                    DrawSetTable();

                DrawPerson(grandmother, 1170, FloorY - 5, 394, true, false, new Color(0.52f, 0.30f, 0.27f));
                Texture2D child = standingOnStool && childBack != null ? childBack : youngNadya;
                float floor = standingOnStool ? StoolArea(StoolFeet).y + 13 : FloorY + 9;
                DrawPerson(child, playerX, floor, 304, !standingOnStool && facingLeft, moving, new Color(0.40f, 0.47f, 0.32f));
                DrawSideStove(canHover, pointer);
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
                DrawSceneSprite(new Rect(playerX - 56, FloorY - 189, 112, 90), stovePot);
            if (kitchenPhase == KitchenPhase.TakePan)
                DrawSceneSprite(FindArea(Spot.PanStorage), panSide, canHover && SpriteContains(FindArea(Spot.PanStorage), panSide, pointer));
            if (kitchenPhase == KitchenPhase.LightStove)
                DrawSceneSprite(FindArea(Spot.Stove), panSide);
        }

        private void DrawKitchenFixtureOutline(Spot spot)
        {
            switch (spot)
            {
                case Spot.Table:
                    Trace(new Vector2(702, 473), new Vector2(950, 473), new Vector2(957, 489),
                        new Vector2(957, 501), new Vector2(699, 501), new Vector2(698, 485));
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

        private void DrawPerson(Texture2D portrait, float x, float floor, float height, bool flipped, bool walking, Color coat)
        {
            Ellipse(new Rect(x - height * 0.18f, floor - 8, height * 0.36f, 15), new Color(0.12f, 0.08f, 0.05f, 0.36f));
            if (walking && portrait == adultNadya && walkFrames != null)
            {
                // Same hip anchor and scale across the original 2560 x 1440 canvases.
                float width = height * 336f / 720f;
                float bottom = walkFrame % 2 == 0 ? 1313f : 1317f;
                var uv = new Rect((flipped ? 532f : 196f) / 2560f, (1440f - bottom) / 1440f,
                    (flipped ? -336f : 336f) / 2560f, 720f / 1440f);
                GUI.DrawTextureWithTexCoords(new Rect(x - width / 2, floor - height, width, height),
                    walkFrames[walkFrame % walkFrames.Length], uv);
                return;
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
            DrawSceneSprite(new Rect(734, 434, 67, 45), bowlArt);
            DrawSceneSprite(new Rect(806, 417, 45, 59), graterArt);
            DrawSceneSprite(new Rect(856, 448, 32, 24), ItemTexture(Item.Potato));
            DrawSceneSprite(new Rect(881, 449, 31, 24), ItemTexture(Item.Potato2));
            DrawSceneSprite(new Rect(903, 440, 32, 24), ItemTexture(Item.Potato3));
            DrawSceneSprite(new Rect(877, 425, 28, 29), ItemTexture(Item.Onion));
            DrawSceneSprite(new Rect(850, 425, 26, 22), ItemTexture(Item.Egg));
            DrawSceneSprite(new Rect(910, 411, 29, 42), ItemTexture(Item.Flour));
            DrawSceneSprite(new Rect(937, 418, 24, 35), ItemTexture(Item.Salt));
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
                PlaySound(shutter);
            }
            float reveal = quietMotion ? 1 : Mathf.SmoothStep(0, 1, (Time.unscaledTime - familyStarted) / 2.2f);
            var paper = new Rect(333, 35, 934, 694);
            var image = new Rect(357, 59, 886, 591);
            Matrix4x4 old = TurnDrawingAt(paper.center, -1.6f);
            DrawPaper(paper);
            GUI.DrawTexture(image, familyPrint);
            if (reveal < 1) Fill(image, new Color(.21f, .16f, .18f, 1 - reveal));
            Text(new Rect(346, 654, 908, 65), "Мой день рождения. Наконец-то все в кадре.", button, DeskInk);
            GUI.matrix = old;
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
                case KitchenPhase.ClearStove: return standingOnStool || AtTable
                    ? "Слезь и отодвинь табурет от ящика."
                    : "Сними кастрюлю с плиты.";
                case KitchenPhase.StorePot: return openCabinet == Spot.Drawer
                    ? "Поставь кастрюлю в центр ящика."
                    : "Открой нижний ящик для кастрюли.";
                case KitchenPhase.TakePan: return "Возьми сковороду справа от плиты.";
                case KitchenPhase.PlacePan: return "Поставь сковороду на плиту.";
                case KitchenPhase.LightStove: return "Нажми на ручку конфорки.";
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
                GUI.DrawTexture(area, questPanel, ScaleMode.StretchToFill, true);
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
                Text(new Rect(58, y, 295, lines.Length == 1 ? 78 : 28), line, small, Ink);
                y += 24;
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
            DrawFixtures(spot, pointer, true);
            if (spot == Spot.Drawer && kitchenPhase == KitchenPhase.StorePot)
            {
                bool over = PotInDrawer.Contains(pointer);
                Ellipse(new Rect(608, 449, 358, 86), new Color(0.99f, 0.83f, 0.52f, over ? 0.75f : 0.39f));
                DrawSceneSprite(new Rect(pointer.x - 117, pointer.y - 143, 234, 180), stovePot);
            }
            else if (spot == Spot.Drawer && kitchenPhase >= KitchenPhase.TakePan)
                DrawSceneSprite(PotInDrawer, stovePot);
            if (spot == Spot.Fridge)
                DrawSceneSprite(new Rect(792, 569, 153, 99), sourCream);
            DrawKitchenTasks();

            foreach (Item item in Contents[spot])
            {
                if (!IsCabinetItemVisible(item))
                    continue;

                Rect area = CabinetItemArea(item);
                Texture2D texture = ItemTexture(item);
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
            else if (spot == Spot.Drawer && drawerCleared)
                DrawSceneSprite(new Rect(199, 426, 175, 107), coverCloth);
            else if (spot == Spot.Fridge && fridgeCleared)
                DrawSceneSprite(new Rect(915, 399, 106, 101), coverJar);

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

        private void DrawPreparation()
        {
            DrawWorkspaceBackground(preparationBackground);
            Vector2 pointer = Pointer();
            bool active = !HasDialogue && !mixFinished;
            DrawBowl(BowlArea, active && draggedIngredient.HasValue && SpriteContains(BowlArea, BowlTexture(), pointer));

            foreach (Item item in Vegetables)
            {
                if (StateOf(item) == IngredientState.Grated || draggedIngredient == item)
                    continue;
                Rect area = VegetableArea(item);
                Texture2D texture = CurrentIngredientTexture(item);
                DrawSceneSprite(area, texture, active && StateOf(item) != IngredientState.Peeled && SpriteContains(area, texture, pointer));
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
                    DrawSceneSprite(area, ItemTexture(item), active && gratedCount == Vegetables.Length && SpriteContains(area, ItemTexture(item), pointer));
            }

            DrawSceneSprite(GraterArea, graterArt, active && gratedCount == 0 && SpriteContains(GraterArea, graterArt, pointer));
            if (draggedIngredient != Item.Peeler && gratedCount == 0)
                DrawSceneSprite(PeelerArea, peelerArt, active && SpriteContains(PeelerArea, peelerArt, pointer));
            if (draggedIngredient != Item.Spoon)
                DrawSceneSprite(SpoonArea, spoonArt, active && ReadyToMix() && SpriteContains(SpoonArea, spoonArt, pointer));

            if (draggedIngredient.HasValue)
            {
                Item item = draggedIngredient.Value;
                DrawSceneSprite(new Rect(pointer.x - 55, pointer.y - 38, 110, 76), CurrentIngredientTexture(item));
                if ((SinkArea.Contains(pointer) && IsPotato(item) && StateOf(item) == IngredientState.Raw)
                    || (BoardArea.Contains(pointer) && (StateOf(item) == IngredientState.Washed || item == Item.Onion)))
                    Ellipse(new Rect(pointer.x - 37, pointer.y + 24, 74, 13), new Color(1, 0.93f, 0.65f, 0.42f));
            }

            DrawQuest("Готовим смесь", new[] { PreparationHint() });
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
            if (!mixFinished && StateOf(Item.Egg) == IngredientState.Added)
                DrawSceneSprite(new Rect(area.center.x - 62, area.center.y - 45, 124, 90), crackedEgg);
            if (!mixFinished && StateOf(Item.Flour) == IngredientState.Added)
                Ellipse(new Rect(area.center.x - 56, area.center.y - 13, 30, 17), Cream);
            if (!mixFinished && StateOf(Item.Salt) == IngredientState.Added)
                Ellipse(new Rect(area.center.x + 31, area.center.y + 3, 10, 7), Color.white);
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
            var area = new Rect(309, 755, 945, 127);
            DrawQuestPaper(area);
            Text(new Rect(361, 779, 841, 76), notice, button, Ink);
        }

        private void DrawDialogue()
        {
            DialogueLine line = dialogue[dialogueIndex];
            DrawQuestPaper(new Rect(20, 629, 1560, 264));
            Text(new Rect(128, 672, 870, 38), line.Speaker, buttonLeft, new Color(0.48f, 0.17f, 0.09f));
            Text(new Rect(128, 711, 1070, 130), line.Text, body, Ink);
            DrawButton(ContinueArea, "Далее");
            Text(new Rect(1254, 808, 255, 34), "Пробел / Enter", small, Ink);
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
            Fill(area, area.Contains(Pointer()) ? Cream : Honey);
            Text(area, label, button, Ink);
        }

        private static void Text(Rect bounds, string value, GUIStyle style, Color color)
        {
            style.normal.textColor = color;
            style.Draw(bounds, new GUIContent(value), false, false, false, false);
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
