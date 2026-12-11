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
        private static readonly Rect ContinueArea = new Rect(1248, 765, 258, 58);

        private GUIStyle title;
        private GUIStyle body;
        private GUIStyle small;
        private GUIStyle button;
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

            switch (view)
            {
                case View.Letter:
                    DrawLetter();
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

            if (openCabinet.HasValue)
                DrawCabinet(openCabinet.Value);
            if (notice != null && Time.unscaledTime < noticeUntil && !HasDialogue && !openCabinet.HasValue)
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
            button = MakeStyle(23, FontStyle.Bold, TextAnchor.MiddleCenter);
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
            if (circle != null)
                Destroy(circle);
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

            Vector2 pointer = Pointer();
            bool canHover = SideControls && !openCabinet.HasValue;
            if (IsBedroom)
            {
                Rect paper = FindArea(Spot.Letter);
                if (letterSprite != null)
                    DrawSceneSprite(paper, letterSprite, canHover && SpriteContains(paper, letterSprite, pointer));
                else
                    Fill(new Rect(paper.x + 14, paper.y + 13, paper.width - 28, paper.height - 26), Cream);
                DrawPerson(adultNadya, playerX, FloorY, 432, facingLeft, moving, new Color(0.39f, 0.41f, 0.26f));
                DrawBedroomTasks();
            }
            else
            {
                Vector2 feet = StoolFeet;
                if (pullingStool && !standingOnStool && Vector2.Distance(pointer, stoolGrab) > 24)
                    feet.x = Mathf.Clamp(pointer.x, parkedStool.x, movedStool.x);
                DrawStool(feet, canHover && SpriteContains(StoolArea(feet), stoolArt, pointer));
                if (tableSet)
                    DrawSetTable();
                DrawSideStove(canHover, pointer);
                DrawPerson(grandmother, 1170, FloorY - 5, 394, true, false, new Color(0.52f, 0.30f, 0.27f));
                Texture2D child = standingOnStool && childBack != null ? childBack : youngNadya;
                float floor = standingOnStool ? StoolArea(StoolFeet).y + 13 : FloorY + 9;
                DrawPerson(child, playerX, floor, 304, !standingOnStool && facingLeft, moving, new Color(0.40f, 0.47f, 0.32f));
                if (kitchenIntroComplete)
                    DrawKitchenTasks();
            }

            if (canHover && !pullingStool && SpriteContains(StoolArea(StoolFeet), stoolArt, pointer) && !IsBedroom)
                DrawHoverName(pointer, standingOnStool ? "Слезть" : "Залезть · потянуть, чтобы передвинуть");
            else if (canHover && TryHotspot(pointer, out Hotspot spot))
            {
                if (!IsBedroom && SideHotspotTexture(spot.Id) == null)
                    DrawKitchenFixtureOutline(spot.Id);
                DrawHoverName(pointer, SpotName(spot.Id));
            }
        }

        private void DrawSideStove(bool canHover, Vector2 pointer)
        {
            if (kitchenPhase == KitchenPhase.Search || kitchenPhase == KitchenPhase.ClearStove)
                DrawSceneSprite(FindArea(Spot.Stove), stovePot, canHover && kitchenPhase == KitchenPhase.ClearStove && SpriteContains(FindArea(Spot.Stove), stovePot, pointer));
            if (kitchenPhase == KitchenPhase.TakePan)
                DrawSceneSprite(FindArea(Spot.PanStorage), panSide, canHover && SpriteContains(FindArea(Spot.PanStorage), panSide, pointer));
            if (kitchenPhase == KitchenPhase.LightStove || kitchenPhase == KitchenPhase.Serve)
                DrawSceneSprite(FindArea(Spot.Stove), panSide, canHover && kitchenPhase == KitchenPhase.LightStove && SpriteContains(FindArea(Spot.Stove), panSide, pointer));
        }

        private void DrawKitchenFixtureOutline(Spot spot)
        {
            switch (spot)
            {
                case Spot.Buffet:
                    Trace(new Vector2(203, 171), new Vector2(471, 169), new Vector2(491, 190),
                        new Vector2(492, 458), new Vector2(498, 470), new Vector2(498, 490),
                        new Vector2(492, 490), new Vector2(490, 702), new Vector2(210, 705),
                        new Vector2(207, 489), new Vector2(203, 487));
                    break;
                case Spot.Cupboard:
                    Trace(new Vector2(541, 163), new Vector2(698, 163), new Vector2(857, 164),
                        new Vector2(857, 313), new Vector2(541, 313));
                    break;
                case Spot.Drawer:
                    Trace(new Vector2(712, 646), new Vector2(945, 647), new Vector2(945, 713),
                        new Vector2(711, 713));
                    break;
                case Spot.Fridge:
                    Trace(new Vector2(1297, 302), new Vector2(1298, 262), new Vector2(1310, 245),
                        new Vector2(1330, 235), new Vector2(1482, 231), new Vector2(1506, 240),
                        new Vector2(1518, 256), new Vector2(1520, 682), new Vector2(1510, 710),
                        new Vector2(1495, 720), new Vector2(1314, 720), new Vector2(1297, 704));
                    break;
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
                GUIUtility.RotateAroundPivot(Mathf.Atan2(edge.y, edge.x) * Mathf.Rad2Deg, from);
                Fill(new Rect(from.x, from.y - 1, edge.magnitude + 1, 2), Cream);
                GUI.matrix = original;
            }
        }

        private void DrawHoverName(Vector2 pointer, string value)
        {
            Rect label = new Rect(Mathf.Clamp(pointer.x - 132, 20, Width - 348), Mathf.Max(12, pointer.y - 46), 325, 34);
            Fill(label, Panel);
            Text(label, value, small, Cream);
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

        private void DrawPerson(Texture2D portrait, float x, float floor, float height, bool flipped, bool walking, Color coat)
        {
            Ellipse(new Rect(x - height * 0.18f, floor - 8, height * 0.36f, 15), new Color(0.12f, 0.08f, 0.05f, 0.36f));
            float bob = walking ? Mathf.Abs(Mathf.Sin(Time.unscaledTime * 10)) * 5 : 0;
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
            float stride = walking ? Mathf.Sin(Time.unscaledTime * 10) * h * 0.063f : 0;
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

        private void DrawBedroomTasks()
        {
            DrawQuest("День рождения", kitchenMemoryComplete
                ? new[] { "Найти фотоаппарат", "Кассета в коробке у зеркала" }
                : new[] { "Найти фотоаппарат", "Найти кассету для снимков" });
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
                Check("Выложить продукты на стол", tableSet)
            });
        }

        private string SideKitchenHint()
        {
            switch (kitchenPhase)
            {
                case KitchenPhase.ClearStove: return "Отодвинь табурет и убери кастрюлю.";
                case KitchenPhase.TakePan: return "Возьми сковороду справа от плиты.";
                case KitchenPhase.PlacePan: return "Поставь сковороду на плиту.";
                case KitchenPhase.LightStove: return "Нажми на плиту, чтобы включить огонь.";
                default: return "Достань сметану из холодильника.";
            }
        }

        private static string Check(string value, bool done)
        {
            return (done ? "✓  " : "·  ") + value;
        }

        private void DrawQuest(string heading, string[] lines)
        {
            var area = new Rect(24, 21, 319, lines.Length > 2 ? 143 : 116);
            if (questPanel != null)
                GUI.DrawTexture(area, questPanel, ScaleMode.StretchToFill, true);
            else
                Fill(area, Cream);
            Text(new Rect(46, 37, 273, 35), heading, body, Ink);
            float y = 71;
            foreach (string line in lines)
            {
                Text(new Rect(47, y, 267, lines.Length == 1 ? 61 : 23), line, small, Ink);
                y += 20;
            }
        }

        private void DrawLetter()
        {
            Fill(Stage, Ink);
            if (letterInHands != null)
                GUI.DrawTexture(Stage, letterInHands, ScaleMode.StretchToFill);
            else if (letterSprite != null)
                GUI.DrawTexture(new Rect(407, 88, 786, 586), letterSprite, ScaleMode.ScaleToFit, true);
            else
                Fill(new Rect(469, 88, 662, 586), Cream);
        }

        private void DrawCabinet(Spot spot)
        {
            Texture2D background = CabinetTexture(spot);
            if (background != null)
                GUI.DrawTexture(Stage, background, ScaleMode.StretchToFill);
            else
                Fill(Stage, Panel);
            DrawKitchenTasks();
            Vector2 pointer = Pointer();

            foreach (Item item in Contents[spot])
            {
                if (!IsCabinetItemVisible(item))
                    continue;

                Rect area = CabinetItemArea(item);
                Texture2D texture = ItemTexture(item);
                bool hovered = SpriteContains(area, texture, pointer);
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

            if (notice != null && Time.unscaledTime < noticeUntil)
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
                pixels[i] = new Color32(255, 255, 255, pixels[i].a > 20 ? pixels[i].a : (byte)0);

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
            DrawBowl(BowlArea, active && SpriteContains(BowlArea, BowlTexture(), pointer));

            foreach (Item item in Vegetables)
            {
                if (StateOf(item) == IngredientState.Grated || draggedIngredient == item)
                    continue;
                Rect area = VegetableArea(item);
                Texture2D texture = CurrentIngredientTexture(item);
                DrawSceneSprite(area, texture, active && SpriteContains(area, texture, pointer));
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
                    DrawSceneSprite(area, ItemTexture(item), active && SpriteContains(area, ItemTexture(item), pointer));
            }

            DrawSceneSprite(GraterArea, graterArt, active && SpriteContains(GraterArea, graterArt, pointer));
            if (draggedIngredient != Item.Peeler && gratedCount == 0)
                DrawSceneSprite(PeelerArea, peelerArt, active && SpriteContains(PeelerArea, peelerArt, pointer));
            if (draggedIngredient != Item.Spoon)
                DrawSceneSprite(SpoonArea, spoonArt, active && SpriteContains(SpoonArea, spoonArt, pointer));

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

        private void DrawGrating()
        {
            DrawWorkspaceBackground(gratingBackground);
            Vector2 pointer = Pointer();
            float y = gratingInProgress ? Mathf.Clamp(pointer.y, 324, 635) : 481;
            float size = Mathf.Lerp(118, 74, grateStrokes / 6f);
            Texture2D vegetable = gratedCount == 3 ? peeledOnionArt : peeledPotatoArt;
            DrawSceneSprite(new Rect(678 - size / 2, y + 8 - size / 2, size, size), vegetable);
            DrawSceneSprite(new Rect(614, y - 119, 986, 321), gratingHand);
            DrawQuest("Натираем овощи", new[]
            {
                "Зажми мышь и води вверх-вниз. Готово: " + gratedCount + "/4."
            });
        }

        private void DrawFrying()
        {
            DrawWorkspaceBackground(stoveTop);
            Vector2 pointer = Pointer();
            if (oilInPan)
                Ellipse(new Rect(562, 312, 305, 286), new Color(0.81f, 0.55f, 0.13f, 0.23f));
            DrawSceneSprite(FryBowlArea, bowlMixed);
            if (!spoonLoaded && oilInPan && plated < pancakes.Length)
                DrawSceneSprite(FrySpoonArea, spoonArt, SpriteContains(FrySpoonArea, spoonArt, pointer));
            if (!oilInPan && draggedIngredient != Item.Oil)
                DrawSceneSprite(OilArea, oilArt, SpriteContains(OilArea, oilArt, pointer));
            DrawSceneSprite(PlateArea, plateArt, SpriteContains(PlateArea, plateArt, pointer));
            if (!turnerHeld)
                DrawSceneSprite(TurnerArea, turnerArt, SpriteContains(TurnerArea, turnerArt, pointer));
            for (int i = 0; i < pancakes.Length; i++)
            {
                Rect area = PancakeArea(i);
                if (pancakes[i] == PancakeStage.Plated)
                    area = new Rect(PlateArea.center.x - 69 + (i % 2) * 47, PlateArea.center.y - 61 + i * 22, 103, 87);
                if (pancakes[i] != PancakeStage.Empty && draggedPancake != i)
                {
                    Texture2D texture = pancakes[i] == PancakeStage.FirstSide ? rawPancake : friedPancake;
                    float sinceChange = Time.unscaledTime - pancakeChangedAt[i];
                    if (pancakes[i] == PancakeStage.FirstSide && sinceChange < 0.28f)
                    {
                        float scale = Mathf.Lerp(0.35f, 1, sinceChange / 0.28f);
                        area = ResizeAtCenter(area, scale, scale);
                    }
                    else if (pancakes[i] == PancakeStage.SecondSide && sinceChange < 0.32f)
                    {
                        float tilt = Mathf.Abs(Mathf.Cos(sinceChange / 0.32f * Mathf.PI));
                        area = ResizeAtCenter(area, Mathf.Max(0.08f, tilt), 1);
                        if (sinceChange < 0.16f)
                            texture = rawPancake;
                    }
                    bool highlight = pancakes[i] != PancakeStage.Plated && SpriteContains(area, texture, pointer);
                    DrawSceneSprite(area, texture, highlight);
                }
            }

            if (draggedIngredient == Item.Oil)
                DrawSceneSprite(new Rect(pointer.x - 40, pointer.y - 64, 80, 128), oilArt);
            if (spoonLoaded || turnerHeld)
                DrawSceneSprite(new Rect(pointer.x - 22, pointer.y - 39, 67, 132), spoonLoaded ? spoonArt : turnerArt);
            if (draggedPancake >= 0)
                DrawSceneSprite(new Rect(pointer.x - 65, pointer.y - 49, 130, 98), friedPancake);

            string hint = !oilInPan ? "Перетащи масло на сковороду."
                : plated == pancakes.Length ? "На тарелке четыре драника."
                : "Выложи смесь ложкой. Переверни, когда схватится, и перенеси на тарелку.";
            DrawQuest("Жарим драники", new[] { hint });
            if (plated == pancakes.Length)
                DrawButton(KitchenAction, "Сметана");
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
            var area = new Rect(406, 801, 788, 63);
            Fill(area, Panel);
            Text(area, notice, button, Cream);
        }

        private void DrawDialogue()
        {
            DialogueLine line = dialogue[dialogueIndex];
            var area = new Rect(65, 674, 1470, 177);
            Fill(area, Panel);
            Fill(new Rect(area.x, area.y, area.width, 3), Honey);
            Text(new Rect(96, 691, 450, 35), line.Speaker, small, Honey);
            Text(new Rect(96, 731, 1114, 89), line.Text, body, Cream);
            DrawButton(ContinueArea, "Далее");
            Text(new Rect(1285, 827, 211, 23), "Пробел / Enter", small, Muted);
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
            GUI.Label(bounds, value, style);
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
