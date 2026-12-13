using System.Collections.Generic;
using UnityEngine;

namespace VseNaSvoihMestah
{
    public sealed partial class NadyaStory
    {
        private enum KitchenPhase { Search, ClearStove, StorePot, PlacePan, LightStove, FetchCream }
        private enum PancakeStage { Empty, FirstSide, SecondSide, Burnt }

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
            { Spot.Fridge, new[] { Item.Egg } }
        };

        private static readonly Rect CreamArea = new Rect(792, 569, 153, 99);
        private static readonly Rect CabinetBack = new Rect(1285, 800, 250, 58);
        private static readonly Rect SinkArea = new Rect(52, 282, 421, 304);
        private static readonly Rect BoardArea = new Rect(646, 346, 319, 220);
        private static readonly Rect GraterArea = new Rect(1000, 306, 172, 245);
        private static readonly Rect BowlArea = new Rect(1208, 310, 280, 241);
        private static readonly Rect PeelerArea = new Rect(654, 329, 125, 80);
        private static readonly Rect SpoonArea = new Rect(1517, 375, 66, 166);
        private static readonly Rect KitchenAction = new Rect(1280, 799, 252, 60);
        private static readonly Rect GratingZone = new Rect(432, 314, 249, 367);
        private static readonly Rect PanArea = new Rect(532, 286, 366, 347);
        private static readonly Rect FryBowlArea = new Rect(1230, 130, 278, 235);
        private static readonly Rect OilArea = new Rect(1051, 154, 121, 177);
        private static readonly Rect FrySpoonArea = new Rect(1069, 384, 67, 175);
        private static readonly Rect PlateArea = new Rect(1168, 460, 315, 315);
        private static readonly Rect TurnerArea = new Rect(1190, 379, 273, 78);
        private static readonly Vector2[] FryPositions =
        {
            new Vector2(648, 393), new Vector2(782, 393),
            new Vector2(648, 521), new Vector2(782, 521)
        };

        private readonly HashSet<Item> collected = new HashSet<Item>();
        private readonly Dictionary<Item, IngredientState> ingredientStates = new Dictionary<Item, IngredientState>();
        private bool kitchenIntroComplete;
        private enum StoolPlace { Sink, Buffet, Table, Window, Stove }
        private static readonly Rect WindowArea = new Rect(0, 100, 177, 456);
        private static readonly Rect HangingPan = new Rect(1130, 330, 77, 124);
        private bool AtWindow => stoolPlace == StoolPlace.Window;
        private float panMove;
        private float waterUntil;
        [SerializeField] private Vector2 buffetStool = new Vector2(350, 785);
        private StoolPlace stoolPlace;
        private bool AtTable => stoolPlace == StoolPlace.Table;
        private bool standingOnStool;
        private bool pullingStool;
        private Vector2 stoolGrab;
        private bool carryingStool;
        private bool settlingStool;
        private float stoolTarget;
        private float childTravel;
        private bool liftingStool;

        private void StepWithStool(float destination)
        {
            float previous = playerX;
            playerX = Mathf.MoveTowards(previous, destination, 460 * Time.unscaledDeltaTime);
            float delta = playerX - previous;
            if (Mathf.Abs(delta) > .001f)
            {
                facingLeft = delta < 0;
                Footstep(delta, 0);
            }
        }

        private void CarryStool(Vector2 pointer)
        {
            if (!settlingStool)
            {
                stoolTarget = Mathf.Clamp(pointer.x, 102, StoveFeet.x);
                if (MouseReleased() || !MouseHeld())
                {
                    settlingStool = true;
                    stoolTarget = FeetAt(PlaceFor(stoolTarget)).x;
                }
            }
            if (liftingStool)
            {
                StepWithStool(StoolFeet.x);
                if (playerX != StoolFeet.x) return;
                liftingStool = false;
                facingLeft = stoolTarget < playerX;
            }
            StepWithStool(stoolTarget);
            if (!settlingStool || playerX != stoolTarget) return;
            moving = pullingStool = carryingStool = settlingStool = false;
            MoveStool(stoolTarget);
            PlaySound(drawerSound);
        }
        private bool tableSet;
        private bool drawerCleared;
        private bool fridgeCleared;
        private Spot? openCabinet;
        private Item? draggedIngredient;
        private const float StirLength = 245;
        private const float StirDuration = 0.62f;
        private float stirFinish;
        private float mixingDistance;
        private Vector2 lastPointer;
        private bool mixFinished;
        private KitchenPhase kitchenPhase;
        private static readonly Vector2 StoveFeet = new Vector2(978, 785);
        private bool AtStove => stoolPlace == StoolPlace.Stove;
        private string StoveHint => standingOnStool ? "Слезь с табурета и подвинь его к плите." :
            AtStove ? "Залезь на табурет у плиты." : "Перетащи табурет к плите.";
        private float clothMovedAt = -1, jarMovedAt = -1;
        private Vector2 StoolFeet => FeetAt(stoolPlace);
        private Vector2 FeetAt(StoolPlace place)
        {
            switch (place)
            {
                case StoolPlace.Window: return new Vector2(102, 785);
                case StoolPlace.Buffet: return buffetStool;
                case StoolPlace.Table: return movedStool;
                case StoolPlace.Stove: return StoveFeet;
                default: return parkedStool;
            }
        }

        private StoolPlace PlaceFor(float x)
        {
            if (x < 213) return StoolPlace.Window;
            if (x < (buffetStool.x + parkedStool.x) / 2) return StoolPlace.Buffet;
            if (x > (movedStool.x + StoveFeet.x) / 2) return StoolPlace.Stove;
            return x > (movedStool.x + parkedStool.x) / 2 ? StoolPlace.Table : StoolPlace.Sink;
        }

        private static readonly Rect PotInDrawer = new Rect(582, 205, 410, 350);

        private void MoveStool(float x)
        {
            stoolPlace = PlaceFor(x);
            playerX = StoolFeet.x;
            ShowNotice(AtStove ? StoveHint : stoolPlace == StoolPlace.Sink ? "Проход свободен" :
                AtWindow ? "Табурет у окна. Залезь и выгляни во двор." : AtTable ? "Табурет у стола. Нажми, чтобы залезть." : "Табурет у буфета. Нажми, чтобы залезть.");
        }

        private static Rect StoolArea(Vector2 feet)
        {
            return new Rect(feet.x - 56, feet.y - 122, 112, 122);
        }

        private bool IsStoveHotspotActive(Spot spot)
        {
            if (spot == Spot.PanStorage) return false;
            if (spot == Spot.StoveControl)
                return kitchenPhase == KitchenPhase.LightStove;
            return kitchenPhase == KitchenPhase.ClearStove;
        }

        private Texture2D SideHotspotTexture(Spot spot)
        {
            switch (spot)
            {
                case Spot.Letter: return letterSprite;
                case Spot.Doll: return dollArt;
                case Spot.Case: return progress.CaseOpen ? caseOpenArt : caseClosedArt;
                case Spot.Palette: return paletteArt;
                case Spot.Dresser: return dresserArt;
            }
            if (spot == Spot.Stove && kitchenPhase == KitchenPhase.ClearStove)
                return stovePot;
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

            if (carryingStool || (!standingOnStool && !quietMotion && Vector2.Distance(pointer, stoolGrab) > 24))
            {
                if (!carryingStool)
                {
                    carryingStool = liftingStool = true;
                    notice = null;
                }
                CarryStool(pointer);
                return true;
            }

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

                MoveStool(pointer.x);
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
                case Spot.Window:
                    if (!standingOnStool || !AtWindow)
                    {
                        ShowNotice("Пододвинь табурет к окну и встань на него.");
                        return;
                    }
                    notice = null;
                    view = View.Window;
                    return;
                case Spot.Table:
                    InteractTable();
                    return;
                case Spot.Cupboard:
                    if (!standingOnStool || !AtTable)
                    {
                        ShowNotice("Подвинь табурет к столу и залезь на него.");
                        return;
                    }
                    break;
                case Spot.Buffet:
                    if (!standingOnStool || stoolPlace != StoolPlace.Buffet)
                    {
                        ShowNotice("Подвинь табурет к буфету и залезь на него.");
                        return;
                    }
                    break;
                case Spot.Drawer:
                    if (standingOnStool) { ShowNotice("Сначала слезь с табурета."); return; }
                    if (AtTable)
                    {
                        ShowNotice("Табурет мешает открыть нижний ящик. Слезь и отодвинь его влево.");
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
                if (spot == Spot.Drawer && kitchenPhase == KitchenPhase.StorePot)
                    ShowNotice("Нажми на свободное место в ящике, чтобы поставить кастрюлю.");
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

            if (!standingOnStool || !AtTable)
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
            if (!IsStoveHotspotActive(spot)) return;
            if (!standingOnStool || !AtStove)
            {
                ShowNotice(StoveHint);
                return;
            }
            switch (kitchenPhase)
            {
                case KitchenPhase.ClearStove:
                    kitchenPhase = KitchenPhase.StorePot;
                    ShowNotice("Слезь с табурета. Убери кастрюлю в нижний ящик.");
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
                CloseStorage();
                return;
            }

            Spot spot = openCabinet.Value;
            if (spot == Spot.Fridge && kitchenPhase == KitchenPhase.FetchCream && SpriteContains(CreamArea, sourCream, pointer))
            {
                openCabinet = null;
                PlaySound(drawerSound);
                ShowMeal();
                return;
            }
            if (spot == Spot.Drawer && kitchenPhase == KitchenPhase.StorePot && PotInDrawer.Contains(pointer))
            {
                kitchenPhase = KitchenPhase.PlacePan;
                panMove = 0;
                PlaySound(drawerSound);
                CloseStorage();
                return;
            }
            Texture2D cover = CabinetCoverTexture(spot);
            if (cover != null && SpriteContains(CabinetCoverArea(spot), cover, pointer))
            {
                if (spot == Spot.Drawer)
                    { drawerCleared = true; clothMovedAt = Time.unscaledTime; }
                else
                    { fridgeCleared = true; jarMovedAt = Time.unscaledTime; }
                ShowNotice("Отодвинуто");
                return;
            }

            foreach (Item item in Contents[spot])
            {
                if (!IsCabinetItemVisible(item) || !SpriteContains(CabinetItemArea(item), CabinetSprite(item), pointer))
                    continue;

                collected.Add(item);
                ShowNotice("Взято: " + ItemName(item));
                return;
            }
            if (FindFixture(pointer, spot, out _))
                CloseStorage();
        }

        private void CloseStorage()
        {
            openCabinet = null;
            ShowNotice(kitchenPhase == KitchenPhase.Search ? NextSearchHint() : SideKitchenHint());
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
            return spot == Spot.Drawer ? new Rect(656, 372, 362, 215) : new Rect(690, 181, 108, 108);
        }

        private bool IsCabinetItemVisible(Item item)
        {
            if (collected.Contains(item))
                return false;
            if (item == Item.Potato3)
                return drawerCleared || coverCloth == null;
            if (item == Item.Egg)
                return fridgeCleared || coverJar == null;
            return true;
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
            if (PotatoCount() < 3 || !collected.Contains(Item.Onion))
                return "Бабушка: Три картофелины и лук в нижнем ящике. Загляни под полотенце.";
            if (!collected.Contains(Item.Bowl) || !collected.Contains(Item.Grater))
                return "Бабушка: Подвинь табурет к буфету и достань миску с тёркой.";
            if (!collected.Contains(Item.Egg))
                return "Бабушка: Яйцо в холодильнике, за банкой.";
            if (!collected.Contains(Item.Flour) || !collected.Contains(Item.Salt))
                return "Бабушка: Мука и соль наверху. Подвинь табурет к столу.";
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
                case Item.Egg: return new Rect(642, 181, 172, 108);
                case Item.Flour: return new Rect(480, 445, 174, 216);
                default: return new Rect(918, 505, 142, 156);
            }
        }

        private Texture2D CabinetSprite(Item item) => item == Item.Egg ? Art("EggTray") : ItemTexture(item);

        private Texture2D ItemTexture(Item item)
        {
            switch (item)
            {
                case Item.Bowl: return bowlArt;
                case Item.Grater: return graterArt;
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
                return ReadyToMix() ? "Проведи ложкой по миске пару раз." : "Добавь муку и соль.";
            }
            if (AllPeeled())
                return "Нажми на тёрку.";
            foreach (Item item in Vegetables)
            {
                if (IsPotato(item) && StateOf(item) == IngredientState.Raw)
                    return "Перетащи картошку в раковину.";
            }
            if (StateOf(Item.Onion) == IngredientState.OnBoard) return "Нажми на луковицу и сними шелуху руками.";
            return "Перенеси овощ на доску и нажми на него.";
        }

        private void UpdatePreparation(Vector2 pointer)
        {
            if (stirFinish > 0)
            {
                stirFinish = Mathf.Max(0, stirFinish - Time.unscaledDeltaTime);
                if (stirFinish == 0)
                {
                    mixFinished = true;
                    ShowNotice("Бабушка: Хорошо перемешала. Пойдём к плите.");
                }
                return;
            }
            if (mixFinished)
            {
                if (ClickPressed() && KitchenAction.Contains(pointer))
                {
                    view = View.Side;
                    kitchenPhase = KitchenPhase.ClearStove;
                    ShowNotice("Слезь и подвинь табурет к плите.");
                }
                return;
            }

            if (ClickPressed())
                StartPreparationDrag(pointer);
            if (draggedIngredient.HasValue && IsPotato(draggedIngredient.Value) && SinkArea.Contains(pointer)
                && StateOf(draggedIngredient.Value) == IngredientState.Raw)
                waterUntil = Time.unscaledTime + .55f;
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
                {
                    notice = null;
                    view = View.Grating;
                }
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
                if (IsPotato(item) && state == IngredientState.OnBoard)
                {
                    StartPeeling(item);
                    return;
                }
                if (item == Item.Onion && state == IngredientState.OnBoard)
                {
                    view = View.Onion;
                    notice = null;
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
            if (distance > 135 && draggedIngredient != Item.Spoon)
                return;

            if (draggedIngredient == Item.Peeler)
            {
                foreach (Item item in Vegetables)
                {
                    if (!IsPotato(item) || StateOf(item) != IngredientState.OnBoard || !VegetableArea(item).Contains(pointer))
                        continue;
                    StartPeeling(item);
                    return;
                }
            }
            else if (draggedIngredient == Item.Spoon && BowlArea.Contains(lastPointer) && SpriteContains(BowlArea, BowlTexture(), pointer))
            {
                mixingDistance += Mathf.Min(110, distance);
                if (mixingDistance >= StirLength)
                {
                    draggedIngredient = null;
                    stirFinish = StirDuration;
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
                case Item.Peeler: return "Овощечистка";
                case Item.Spoon: return "Ложка";
                default: return "Масло";
            }
        }
    }
}
