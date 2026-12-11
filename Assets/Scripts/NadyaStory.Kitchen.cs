using System.Collections.Generic;
using UnityEngine;

namespace VseNaSvoihMestah
{
    public sealed partial class NadyaStory
    {
        private enum KitchenPhase { Search, ClearStove, TakePan, PlacePan, LightStove, Serve }
        private enum PancakeStage { Empty, FirstSide, SecondSide, Plated }

        private static readonly Item[] AllItems =
        {
            Item.Bowl, Item.Grater, Item.Potato, Item.Potato2, Item.Potato3, Item.Onion, Item.Egg, Item.Flour, Item.Salt
        };

        private static readonly Item[] Vegetables = { Item.Potato, Item.Potato2, Item.Potato3, Item.Onion };
        private static readonly Item[] Additions = { Item.Egg, Item.Flour, Item.Salt };
        private static readonly Dictionary<Spot, Item[]> Contents = new Dictionary<Spot, Item[]>
        {
            { Spot.Drawer, new[] { Item.Potato, Item.Potato2, Item.Potato3, Item.Onion } },
            { Spot.Buffet, new[] { Item.Bowl, Item.Grater } },
            { Spot.Cupboard, new[] { Item.Flour, Item.Salt } },
            { Spot.Fridge, new[] { Item.Egg, Item.SourCream } }
        };

        private static readonly Rect CabinetBack = new Rect(1285, 800, 250, 58);
        private static readonly Rect SinkArea = new Rect(52, 282, 421, 304);
        private static readonly Rect BoardArea = new Rect(646, 346, 319, 220);
        private static readonly Rect GraterArea = new Rect(1000, 306, 172, 245);
        private static readonly Rect BowlArea = new Rect(1208, 310, 280, 241);
        private static readonly Rect PeelerArea = new Rect(666, 341, 88, 59);
        private static readonly Rect SpoonArea = new Rect(1517, 375, 66, 166);
        private static readonly Rect KitchenAction = new Rect(1280, 799, 252, 60);
        private static readonly Rect GratingZone = new Rect(390, 185, 720, 545);
        private static readonly Rect PanArea = new Rect(532, 286, 366, 347);
        private static readonly Rect FryBowlArea = new Rect(1230, 130, 278, 235);
        private static readonly Rect OilArea = new Rect(1051, 154, 121, 177);
        private static readonly Rect FrySpoonArea = new Rect(1069, 384, 67, 175);
        private static readonly Rect PlateArea = new Rect(1168, 460, 315, 315);
        private static readonly Rect TurnerArea = new Rect(1506, 406, 71, 185);
        private static readonly Vector2[] FryPositions =
        {
            new Vector2(636, 393), new Vector2(786, 393), new Vector2(636, 524), new Vector2(786, 524)
        };

        private readonly HashSet<Item> collected = new HashSet<Item>();
        private readonly Dictionary<Item, IngredientState> ingredientStates = new Dictionary<Item, IngredientState>();
        private readonly Dictionary<Item, float> peelProgress = new Dictionary<Item, float>();
        private readonly PancakeStage[] pancakes = new PancakeStage[FryPositions.Length];
        private readonly float[] pancakeReadyAt = new float[FryPositions.Length];
        private readonly float[] pancakeChangedAt = new float[FryPositions.Length];

        private bool kitchenIntroComplete;
        private bool stoolMoved;
        private bool standingOnStool;
        private bool pullingStool;
        private Vector2 stoolGrab;
        private bool tableSet;
        private bool drawerCleared;
        private bool fridgeCleared;
        private Spot? openCabinet;
        private Item? draggedIngredient;
        private bool gratingInProgress;
        private int gratedCount;
        private int grateStrokes;
        private float grateAnchor;
        private int grateDirection;
        private float mixingDistance;
        private Vector2 lastPointer;
        private bool mixFinished;
        private KitchenPhase kitchenPhase;
        private bool oilInPan;
        private bool spoonLoaded;
        private bool turnerHeld;
        private int draggedPancake = -1;
        private int plated;

        private Vector2 StoolFeet => stoolMoved ? movedStool : parkedStool;

        private static Rect StoolArea(Vector2 feet)
        {
            return new Rect(feet.x - 56, feet.y - 122, 112, 122);
        }

        private bool IsStoveHotspotActive(Spot spot)
        {
            if (spot == Spot.PanStorage)
                return kitchenPhase == KitchenPhase.TakePan;
            if (spot == Spot.StoveControl)
                return kitchenPhase == KitchenPhase.LightStove;
            return kitchenPhase == KitchenPhase.ClearStove || kitchenPhase == KitchenPhase.PlacePan || kitchenPhase == KitchenPhase.LightStove;
        }

        private Texture2D SideHotspotTexture(Spot spot)
        {
            if (spot == Spot.Letter)
                return letterSprite;
            if (spot == Spot.Stove && (kitchenPhase == KitchenPhase.Search || kitchenPhase == KitchenPhase.ClearStove))
                return stovePot;
            if (spot == Spot.PanStorage && kitchenPhase == KitchenPhase.TakePan)
                return panSide;
            if (spot == Spot.Stove && kitchenPhase == KitchenPhase.LightStove)
                return panSide;
            return null;
        }

        private bool UpdateStool(Vector2 pointer)
        {
            if (!kitchenIntroComplete)
                return false;

            if (!pullingStool && ClickPressed() && SpriteContains(StoolArea(StoolFeet), stoolArt, pointer))
            {
                if (Mathf.Abs(playerX - StoolFeet.x) > interactionDistance)
                {
                    ShowNotice("Подойди к табурету");
                    return true;
                }

                pullingStool = true;
                stoolGrab = pointer;
                return true;
            }

            if (!pullingStool)
                return false;

            if (!MouseReleased() && MouseHeld())
                return true;

            pullingStool = false;
            if (Vector2.Distance(pointer, stoolGrab) > 24)
            {
                if (standingOnStool)
                {
                    ShowNotice("Сначала слезь с табурета");
                    return true;
                }

                stoolMoved = Mathf.Abs(pointer.x - movedStool.x) < Mathf.Abs(pointer.x - parkedStool.x);
                ShowNotice(stoolMoved ? "Табурет у стола. Нажми на него, чтобы залезть." : "Проход свободен");
                return true;
            }

            standingOnStool = !standingOnStool;
            playerX = StoolFeet.x;
            ShowNotice(standingOnStool ? "Нажми на табурет ещё раз, чтобы слезть" : "Можно идти дальше");
            return true;
        }

        private void InteractKitchen(Spot spot)
        {
            if (!kitchenIntroComplete)
                return;

            switch (spot)
            {
                case Spot.Table:
                    InteractTable();
                    return;
                case Spot.Drawer:
                    if (stoolMoved)
                    {
                        ShowNotice("Табурет мешает открыть нижний ящик. Слезь и отодвинь его влево.");
                        return;
                    }
                    break;
                case Spot.Cupboard:
                    if (!standingOnStool || !stoolMoved)
                    {
                        ShowNotice("Бабушка: Подвинь табурет к столу и залезь. Я подержу.");
                        return;
                    }
                    break;
                case Spot.Stove:
                case Spot.StoveControl:
                case Spot.PanStorage:
                    InteractStove(spot);
                    return;
            }

            if (Contents.ContainsKey(spot))
            {
                openCabinet = spot;
                notice = null;
                PlaySound(drawerSound);
            }
        }

        private void InteractTable()
        {
            if (kitchenPhase != KitchenPhase.Search)
                return;

            if (!HasAllItems())
            {
                ShowNotice(NextSearchHint());
                return;
            }

            if (!standingOnStool || !stoolMoved)
            {
                ShowNotice("Встань на табурет у стола, чтобы выложить продукты.");
                return;
            }

            if (!tableSet)
            {
                tableSet = true;
                ShowNotice("Всё на столе. Нажми на стол ещё раз, чтобы готовить.");
                return;
            }

            view = View.Preparation;
            notice = "Бабушка: Промой три картофелины.";
            noticeUntil = Time.unscaledTime + 3;
        }

        private void InteractStove(Spot spot)
        {
            if (kitchenPhase == KitchenPhase.Search || kitchenPhase == KitchenPhase.Serve)
                return;

            if (standingOnStool || stoolMoved)
            {
                ShowNotice("Слезь с табурета и отодвинь его влево, чтобы освободить проход к плите.");
                return;
            }

            if (spot == Spot.PanStorage)
            {
                if (kitchenPhase == KitchenPhase.TakePan)
                {
                    kitchenPhase = KitchenPhase.PlacePan;
                    ShowNotice("Поставь сковороду на плиту");
                }
                else
                    ShowNotice("Сначала освободи конфорку");
                return;
            }

            switch (kitchenPhase)
            {
                case KitchenPhase.ClearStove:
                    kitchenPhase = KitchenPhase.TakePan;
                    ShowNotice("Возьми сковороду справа от плиты");
                    break;
                case KitchenPhase.TakePan:
                    ShowNotice("Сковорода справа от плиты");
                    break;
                case KitchenPhase.PlacePan:
                    kitchenPhase = KitchenPhase.LightStove;
                    ShowNotice("Сковорода на плите. Нажми на ручку конфорки.");
                    break;
                case KitchenPhase.LightStove:
                    view = View.Frying;
                    notice = null;
                    break;
            }
        }

        private void HandleCabinetClick(Vector2 pointer)
        {
            if (!openCabinet.HasValue)
                return;

            if (CabinetBack.Contains(pointer))
            {
                openCabinet = null;
                if (collected.Contains(Item.SourCream))
                    ShowMeal();
                else
                    ShowNotice(NextSearchHint());
                return;
            }

            Spot spot = openCabinet.Value;
            Texture2D cover = CabinetCoverTexture(spot);
            if (cover != null && SpriteContains(CabinetCoverArea(spot), cover, pointer))
            {
                if (spot == Spot.Drawer)
                    drawerCleared = true;
                else
                    fridgeCleared = true;
                ShowNotice("Отодвинуто");
                return;
            }

            foreach (Item item in Contents[spot])
            {
                if (!IsCabinetItemVisible(item) || !SpriteContains(CabinetItemArea(item), ItemTexture(item), pointer))
                    continue;

                collected.Add(item);
                ShowNotice("Взято: " + ItemName(item));
                return;
            }
        }

        private Texture2D CabinetCoverTexture(Spot spot)
        {
            if (spot == Spot.Drawer && !drawerCleared)
                return coverCloth;
            if (spot == Spot.Fridge && !fridgeCleared && !collected.Contains(Item.Egg))
                return coverJar;
            return null;
        }

        private static Rect CabinetCoverArea(Spot spot)
        {
            return spot == Spot.Drawer ? new Rect(656, 372, 362, 215) : new Rect(684, 373, 147, 120);
        }

        private bool IsCabinetItemVisible(Item item)
        {
            if (collected.Contains(item))
                return false;
            if (item == Item.Potato3)
                return drawerCleared || coverCloth == null;
            if (item == Item.Egg)
                return fridgeCleared || coverJar == null;
            return item != Item.SourCream || kitchenPhase == KitchenPhase.Serve;
        }

        private bool HasAllItems()
        {
            foreach (Item item in AllItems)
                if (!collected.Contains(item))
                    return false;
            return true;
        }

        private int PotatoCount()
        {
            int count = 0;
            foreach (Item item in Vegetables)
                if (IsPotato(item) && collected.Contains(item))
                    count++;
            return count;
        }

        private string NextSearchHint()
        {
            if (kitchenPhase == KitchenPhase.Serve)
                return "Бабушка: Теперь сметану из холодильника.";
            if (PotatoCount() < 3 || !collected.Contains(Item.Onion))
                return "Бабушка: Три картофелины и лук в нижнем ящике. Загляни под полотенце.";
            if (!collected.Contains(Item.Bowl) || !collected.Contains(Item.Grater))
                return "Бабушка: Миску и тёрку найдёшь в буфете.";
            if (!collected.Contains(Item.Egg))
                return "Бабушка: Яйцо в холодильнике, за банкой.";
            if (!collected.Contains(Item.Flour) || !collected.Contains(Item.Salt))
                return "Бабушка: Мука и соль в верхнем шкафчике.";
            return "Бабушка: Встань на табурет у стола и выложи продукты.";
        }

        private static Rect CabinetItemArea(Item item)
        {
            switch (item)
            {
                case Item.Bowl: return new Rect(659, 183, 259, 150);
                case Item.Grater: return new Rect(742, 390, 172, 238);
                case Item.Potato: return new Rect(372, 288, 180, 125);
                case Item.Potato2: return new Rect(505, 445, 178, 126);
                case Item.Potato3: return new Rect(732, 392, 156, 117);
                case Item.Onion: return new Rect(1025, 350, 144, 158);
                case Item.Egg: return new Rect(690, 395, 127, 88);
                case Item.Flour: return new Rect(480, 445, 174, 216);
                case Item.SourCream: return new Rect(792, 569, 153, 99);
                default: return new Rect(918, 505, 142, 156);
            }
        }

        private Texture2D ItemTexture(Item item)
        {
            switch (item)
            {
                case Item.Bowl: return bowlArt;
                case Item.Grater: return graterArt;
                case Item.SourCream: return sourCream;
                case Item.Peeler: return peelerArt;
                case Item.Spoon: return spoonArt;
                case Item.Oil: return oilArt;
            }

            int index = IsPotato(item) ? 0 : item == Item.Onion ? 1 : item == Item.Egg ? 2 : item == Item.Flour ? 3 : 4;
            return rawIngredientArt != null && index < rawIngredientArt.Length ? rawIngredientArt[index] : null;
        }

        private Texture2D CurrentIngredientTexture(Item item)
        {
            IngredientState state = StateOf(item);
            if (IsPotato(item) && (state == IngredientState.Washed || state == IngredientState.OnBoard))
                return washedPotatoArt != null ? washedPotatoArt : ItemTexture(item);
            if (state == IngredientState.Peeled)
            {
                Texture2D peeled = IsPotato(item) ? peeledPotatoArt : peeledOnionArt;
                return peeled != null ? peeled : ItemTexture(item);
            }
            return ItemTexture(item);
        }

        private static bool IsPotato(Item item)
        {
            return item == Item.Potato || item == Item.Potato2 || item == Item.Potato3;
        }

        private IngredientState StateOf(Item item)
        {
            return ingredientStates.TryGetValue(item, out IngredientState state) ? state : IngredientState.Raw;
        }

        private static Rect IngredientArea(Item item)
        {
            switch (item)
            {
                case Item.Potato: return new Rect(512, 214, 106, 75);
                case Item.Potato2: return new Rect(631, 216, 103, 73);
                case Item.Potato3: return new Rect(746, 213, 106, 75);
                case Item.Onion: return new Rect(868, 214, 88, 78);
                case Item.Egg: return new Rect(984, 217, 94, 72);
                case Item.Flour: return new Rect(1102, 163, 111, 121);
                default: return new Rect(1231, 180, 99, 102);
            }
        }

        private Rect VegetableArea(Item item)
        {
            IngredientState state = StateOf(item);
            if (state != IngredientState.OnBoard && state != IngredientState.Peeled)
                return IngredientArea(item);
            int i = System.Array.IndexOf(Vegetables, item);
            return new Rect(682 + (i % 2) * 123, 409 + (i / 2) * 67, 110, 61);
        }

        private bool AllPeeled()
        {
            foreach (Item item in Vegetables)
                if (StateOf(item) != IngredientState.Peeled)
                    return false;
            return true;
        }

        private bool ReadyToMix()
        {
            foreach (Item item in Additions)
                if (StateOf(item) != IngredientState.Added)
                    return false;
            return true;
        }

        private string PreparationHint()
        {
            if (mixFinished)
                return "Смесь готова. Теперь к плите.";
            if (gratedCount == Vegetables.Length)
            {
                if (StateOf(Item.Egg) != IngredientState.Added)
                    return "Разбей яйцо в миску.";
                return ReadyToMix() ? "Возьми ложку и перемешай." : "Добавь муку и соль.";
            }
            if (AllPeeled())
                return "Нажми на тёрку.";
            foreach (Item item in Vegetables)
            {
                if (IsPotato(item) && StateOf(item) == IngredientState.Raw)
                    return "Перетащи картошку в раковину.";
            }
            return "Положи овощи на доску. Картошку почисти овощечисткой, лук — руками.";
        }

        private void UpdatePreparation(Vector2 pointer)
        {
            if (mixFinished)
            {
                if (ClickPressed() && KitchenAction.Contains(pointer))
                {
                    view = View.Side;
                    kitchenPhase = KitchenPhase.ClearStove;
                    ShowNotice("Слезь и отодвинь табурет. Потом убери кастрюлю с плиты.");
                }
                return;
            }

            if (ClickPressed())
                StartPreparationDrag(pointer);
            if (draggedIngredient.HasValue && MouseHeld())
                UpdatePreparationDrag(pointer);
            if (draggedIngredient.HasValue && MouseReleased())
            {
                DropPreparationItem(draggedIngredient.Value, pointer);
                draggedIngredient = null;
            }
            lastPointer = pointer;
        }

        private void StartPreparationDrag(Vector2 pointer)
        {
            if (SpriteContains(GraterArea, graterArt, pointer) && gratedCount == 0)
            {
                if (!AllPeeled())
                    ShowNotice("Сначала очисти все три картофелины и луковицу.");
                else
                    view = View.Grating;
                return;
            }

            if (gratedCount == Vegetables.Length)
            {
                foreach (Item item in Additions)
                {
                    if (StateOf(item) != IngredientState.Added && SpriteContains(IngredientArea(item), ItemTexture(item), pointer))
                    {
                        draggedIngredient = item;
                        return;
                    }
                }
                if (SpriteContains(SpoonArea, spoonArt, pointer) && ReadyToMix())
                    draggedIngredient = Item.Spoon;
                return;
            }

            if (SpriteContains(PeelerArea, peelerArt, pointer))
            {
                draggedIngredient = Item.Peeler;
                return;
            }

            foreach (Item item in Vegetables)
            {
                IngredientState state = StateOf(item);
                if (state == IngredientState.Peeled || !SpriteContains(VegetableArea(item), CurrentIngredientTexture(item), pointer))
                    continue;
                if (item == Item.Onion && state == IngredientState.OnBoard)
                {
                    SetIngredient(item, IngredientState.Peeled);
                    return;
                }
                if (state != IngredientState.OnBoard)
                    draggedIngredient = item;
                return;
            }
        }

        private void UpdatePreparationDrag(Vector2 pointer)
        {
            if (ClickPressed())
                return;
            float distance = Vector2.Distance(pointer, lastPointer);
            if (distance > 135)
                return;

            if (draggedIngredient == Item.Peeler)
            {
                foreach (Item item in Vegetables)
                {
                    if (!IsPotato(item) || StateOf(item) != IngredientState.OnBoard || !VegetableArea(item).Contains(pointer))
                        continue;
                    peelProgress.TryGetValue(item, out float value);
                    peelProgress[item] = value + distance;
                    if (peelProgress[item] >= 100)
                        SetIngredient(item, IngredientState.Peeled);
                    return;
                }
            }
            else if (draggedIngredient == Item.Spoon && SpriteContains(BowlArea, BowlTexture(), pointer))
            {
                mixingDistance += distance;
                if (mixingDistance >= 300)
                {
                    draggedIngredient = null;
                    mixFinished = true;
                    ShowNotice("Бабушка: Хорошо перемешала. Пойдём к плите.");
                }
            }
        }

        private void DropPreparationItem(Item item, Vector2 pointer)
        {
            IngredientState state = StateOf(item);
            if (IsPotato(item) && state == IngredientState.Raw && SinkArea.Contains(pointer))
            {
                SetIngredient(item, IngredientState.Washed);
                return;
            }

            if ((item == Item.Onion && state == IngredientState.Raw || IsPotato(item) && state == IngredientState.Washed)
                && BoardArea.Contains(pointer))
            {
                SetIngredient(item, IngredientState.OnBoard);
                return;
            }

            if (SpriteContains(BowlArea, BowlTexture(), pointer) && gratedCount == Vegetables.Length)
            {
                if (item == Item.Egg || ((item == Item.Flour || item == Item.Salt) && StateOf(Item.Egg) == IngredientState.Added))
                    SetIngredient(item, IngredientState.Added);
                else if (item == Item.Flour || item == Item.Salt)
                    ShowNotice("Бабушка: Сначала разбей яйцо.");
            }
        }

        private void SetIngredient(Item item, IngredientState state)
        {
            ingredientStates[item] = state;
            notice = null;
        }

        private void UpdateGrating(Vector2 pointer)
        {
            if (ClickPressed() && GratingZone.Contains(pointer))
            {
                gratingInProgress = true;
                grateAnchor = pointer.y;
                grateDirection = 0;
            }

            if (!MouseHeld())
            {
                gratingInProgress = false;
                return;
            }
            if (!gratingInProgress || !GratingZone.Contains(pointer))
                return;

            float delta = pointer.y - grateAnchor;
            int direction = delta > 0 ? 1 : -1;
            if (Mathf.Abs(delta) < 43 || direction == grateDirection)
                return;

            grateDirection = direction;
            grateAnchor = pointer.y;
            grateStrokes++;
            if (grateStrokes < 6)
                return;

            SetIngredient(Vegetables[gratedCount], IngredientState.Grated);
            gratedCount++;
            grateStrokes = 0;
            if (gratedCount == Vegetables.Length)
            {
                gratingInProgress = false;
                view = View.Preparation;
            }
        }

        private void UpdateFrying(Vector2 pointer)
        {
            if (ClickPressed())
            {
                if (plated == pancakes.Length && KitchenAction.Contains(pointer))
                {
                    kitchenPhase = KitchenPhase.Serve;
                    view = View.Side;
                    ShowNotice("Бабушка: Достань сметану из холодильника.");
                    return;
                }

                if (!oilInPan && SpriteContains(OilArea, oilArt, pointer))
                    draggedIngredient = Item.Oil;
                else if (oilInPan && SpriteContains(FrySpoonArea, spoonArt, pointer))
                    spoonLoaded = true;
                else if (SpriteContains(TurnerArea, turnerArt, pointer))
                    turnerHeld = true;
                else
                    InteractPancake(pointer);
            }

            if (!MouseReleased())
                return;

            if (draggedIngredient == Item.Oil && PanContains(pointer))
            {
                oilInPan = true;
                PlaySound(fryingSound);
            }

            if (spoonLoaded && PanContains(pointer))
                SpoonPancake(pointer);
            if (turnerHeld)
                InteractPancake(pointer);
            if (draggedPancake >= 0 && SpriteContains(PlateArea, plateArt, pointer))
            {
                pancakes[draggedPancake] = PancakeStage.Plated;
                plated++;
            }

            draggedIngredient = null;
            spoonLoaded = false;
            turnerHeld = false;
            draggedPancake = -1;
        }

        private static bool PanContains(Vector2 pointer)
        {
            Vector2 offset = pointer - PanArea.center;
            return new Vector2(offset.x / (PanArea.width / 2), offset.y / (PanArea.height / 2)).sqrMagnitude <= 1;
        }

        private void SpoonPancake(Vector2 pointer)
        {
            int slot = -1;
            float nearest = float.MaxValue;
            for (int i = 0; i < pancakes.Length; i++)
            {
                float distance = Vector2.Distance(pointer, FryPositions[i]);
                if (pancakes[i] == PancakeStage.Empty && distance < nearest)
                {
                    nearest = distance;
                    slot = i;
                }
            }
            if (slot < 0)
                return;

            pancakes[slot] = PancakeStage.FirstSide;
            pancakeChangedAt[slot] = Time.unscaledTime;
            pancakeReadyAt[slot] = Time.unscaledTime + 2.2f;
        }

        private void InteractPancake(Vector2 pointer)
        {
            for (int i = 0; i < pancakes.Length; i++)
            {
                PancakeStage stage = pancakes[i];
                if (stage == PancakeStage.Empty || stage == PancakeStage.Plated)
                    continue;
                Texture2D texture = stage == PancakeStage.FirstSide ? rawPancake : friedPancake;
                if (!SpriteContains(PancakeArea(i), texture, pointer))
                    continue;
                if (Time.unscaledTime < pancakeReadyAt[i])
                {
                    ShowNotice("Ещё немного, пока схватится корочка");
                    return;
                }

                if (pancakes[i] == PancakeStage.FirstSide)
                {
                    pancakes[i] = PancakeStage.SecondSide;
                    pancakeChangedAt[i] = Time.unscaledTime;
                    pancakeReadyAt[i] = Time.unscaledTime + 1.8f;
                }
                else if (!turnerHeld)
                    draggedPancake = i;
                return;
            }
        }

        private static Rect PancakeArea(int index)
        {
            Vector2 center = FryPositions[index];
            return new Rect(center.x - 64, center.y - 51, 128, 102);
        }

        private void ShowMeal()
        {
            view = View.Meal;
            Say(() =>
            {
                kitchenMemoryComplete = true;
                SwitchScene(BedroomScene);
            },
                new DialogueLine("Бабушка", "Запасную кассету я убрала под фотографии, в твою жестянку у зеркала."),
                new DialogueLine("Маленькая Надя", "А можно тут посидеть ещё?"),
                new DialogueLine("Бабушка", "Посидим. Я себе тоже второй положу."));
        }

        private static string ItemName(Item item)
        {
            switch (item)
            {
                case Item.Bowl: return "Миска";
                case Item.Grater: return "Тёрка";
                case Item.Potato:
                case Item.Potato2:
                case Item.Potato3: return "Картошка";
                case Item.Onion: return "Лук";
                case Item.Egg: return "Яйцо";
                case Item.Flour: return "Мука";
                case Item.Salt: return "Соль";
                case Item.SourCream: return "Сметана";
                case Item.Peeler: return "Овощечистка";
                case Item.Spoon: return "Ложка";
                default: return "Масло";
            }
        }
    }
}
