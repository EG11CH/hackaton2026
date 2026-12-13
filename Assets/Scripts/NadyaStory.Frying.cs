using UnityEngine;

namespace VseNaSvoihMestah
{
    public sealed partial class NadyaStory
    {
        private enum Tool { None, Spoon, Loaded, Turner }
        private const int Goal = 6;
        private const int FullBowl = Goal + 2;
        private int burntCount;
        private int quickFlips;
        private bool warnedEarly;
        private const float BrownAfter = 2.2f;
        private const float FlipWindow = 3.2f;
        private const float SecondSideTime = 1.8f;
        private readonly PancakeStage[] pancakes = new PancakeStage[2];
        private readonly float[] cooking = new float[2];
        private int portions = FullBowl;
        private int plated;
        private int onTurner = -1;
        private Tool tool;
        private bool oilInPan;
        private bool draggingTool;

        private int PanCount => (pancakes[0] == PancakeStage.Empty ? 0 : 1)
                              + (pancakes[1] == PancakeStage.Empty ? 0 : 1);
        private bool CanServe => PanCount < (plated == 0 ? 1 : 2) && plated + PanCount < Goal;

        private void TickPan(float dt)
        {
            if (HasDialogue || transitioning) return;
            for (int i = 0; i < pancakes.Length; i++)
            {
                if (pancakes[i] == PancakeStage.Empty || pancakes[i] == PancakeStage.Burnt) continue;
                cooking[i] += dt;
                if (pancakes[i] == PancakeStage.FirstSide && cooking[i] > BrownAfter + FlipWindow)
                {
                    pancakes[i] = PancakeStage.Burnt;
                    burntCount++;
                    ShowNotice(burntCount == 1 ? "Бабушка: Ничего, сними этот лопаткой. Следующий переверни, когда появится золотая полоска."
                        : "Бабушка: Давай пока по одному. Так за ними проще уследить.");
                }
            }
        }

        private void UpdateFrying(Vector2 pointer)
        {
            TickPan(Time.unscaledDeltaTime);
            if (ClickPressed()) FryClick(pointer);
            if (draggingTool && MouseHeld() && tool == Tool.Spoon && InBowl(pointer))
                Scoop();
            if (MouseReleased())
            {
                if (draggedIngredient == Item.Oil && PanContains(pointer))
                {
                    oilInPan = true;
                    if (panSound != null && panSound.clip != null) panSound.Play();
                }
                else if (onTurner >= 0 && SpriteContains(PlateArea, plateArt, pointer))
                    Plate();
                else if (draggingTool && PanContains(pointer))
                    UsePan(pointer);
                draggedIngredient = null;
                draggingTool = false;
            }
        }

        private bool InBowl(Vector2 p) => SpriteContains(FryBowlArea, bowlTop, p);

        private void FryClick(Vector2 pointer)
        {
            if (plated == Goal)
            {
                if (KitchenAction.Contains(pointer)) ShowMeal();
                return;
            }
            if (!oilInPan)
            {
                if (SpriteContains(OilArea, oilArt, pointer)) draggedIngredient = Item.Oil;
                return;
            }
            if (onTurner >= 0)
            {
                if (SpriteContains(PlateArea, plateArt, pointer)) Plate();
                else ShowNotice("Перенеси драник на тарелку");
                return;
            }
            if (SpriteContains(FrySpoonArea, spoonArt, pointer))
            {
                tool = Tool.Spoon;
                draggingTool = true;
            }
            else if (SpriteContains(TurnerArea, turnerArt, pointer))
            {
                tool = Tool.Turner;
                draggingTool = true;
            }
            else if (InBowl(pointer))
            {
                if (tool == Tool.Spoon) Scoop();
                else if (tool != Tool.Loaded) ShowNotice("Возьми ложку");
            }
            else if (PanContains(pointer)) UsePan(pointer);
            else tool = Tool.None;
        }

        private static bool PanContains(Vector2 pointer)
        {
            Vector2 offset = pointer - PanArea.center;
            return new Vector2(offset.x / (PanArea.width / 2), offset.y / (PanArea.height / 2)).sqrMagnitude <= 1;
        }

        private void Scoop()
        {
            if (CanServe && portions > 0) tool = Tool.Loaded;
            else ShowNotice("Сначала сними драник со сковороды");
        }

        private void UsePan(Vector2 p)
        {
            for (int i = 0; i < pancakes.Length; i++)
            {
                if (pancakes[i] == PancakeStage.Empty || !SpriteContains(PancakeArea(i), PancakeTexture(i), p)) continue;
                if (tool != Tool.Turner)
                {
                    ShowNotice("Нужна лопатка");
                    return;
                }
                notice = null;
                if (pancakes[i] == PancakeStage.Burnt)
                {
                    pancakes[i] = PancakeStage.Empty;
                    tool = Tool.None;
                    ShowNotice("Этот подгорел. Попробуй ещё раз.");
                    Refill();
                }
                else if (pancakes[i] == PancakeStage.FirstSide && cooking[i] >= BrownAfter)
                {
                    if (cooking[i] <= BrownAfter + .95f) quickFlips++;
                    pancakes[i] = PancakeStage.SecondSide;
                    cooking[i] = 0;
                }
                else if (pancakes[i] == PancakeStage.SecondSide && cooking[i] >= SecondSideTime)
                    onTurner = i;
                else
                {
                    ShowNotice(warnedEarly ? "Пусть ещё подрумянится" :
                        "Бабушка: Не торопись, Надюш. Видишь полоску? Подожди, пока дойдёт до края.");
                    warnedEarly = true;
                }
                return;
            }
            if (tool != Tool.Loaded || !CanServe || portions == 0) return;
            int slot = pancakes[0] != PancakeStage.Empty || (p.x > PanArea.center.x && pancakes[1] == PancakeStage.Empty) ? 1 : 0;
            pancakes[slot] = PancakeStage.FirstSide;
            cooking[slot] = 0;
            portions--;
            tool = Tool.None;
            notice = null;
            Refill();
        }

        private void Refill()
        {
            if (portions > 0 || !CanServe) return;
            Say(() => portions = FullBowl, new DialogueLine("Бабушка", "Я ещё натёрла. Держи, Надюшка, теперь точно хватит."));
        }

        private void Plate()
        {
            if (onTurner < 0) return;
            pancakes[onTurner] = PancakeStage.Empty;
            onTurner = -1;
            plated++;
            if (plated == Goal && panSound != null) panSound.Stop();
            tool = Tool.None;
            notice = null;
            if (plated == 1) ShowNotice("Бабушка: Первый готов! Теперь попробуй по два.");
            if (plated == 3 && burntCount == 0)
                ShowNotice(quickFlips >= 2 ? "Бабушка: Ну и ловко ты их подхватываешь! Я бы за тобой не поспела."
                    : "Бабушка: Смотри, какая ровная корочка. Вот за это я люблю чугунную сковороду.");
            Refill();
        }

        private Texture2D PancakeTexture(int i)
        {
            return pancakes[i] == PancakeStage.FirstSide && cooking[i] < BrownAfter ? rawPancake : friedPancake;
        }

        private static Rect PancakeArea(int i)
        {
            return new Rect(FryPositions[i] - new Vector2(64, 51), new Vector2(128, 102));
        }

        private string FryHint()
        {
            if (!oilInPan) return "Перетащи масло на сковороду.";
            if (plated == Goal) return "Готово! Все к столу.";
            if (onTurner >= 0) return "Положи драник на тарелку.";
            if (tool == Tool.Loaded) return "Выложи на свободное место.";
            if (tool == Tool.Turner && PanCount == 0) return "Возьми ложку для новой порции.";
            if (tool == Tool.Spoon) return "Зачерпни массу из миски.";
            if (PanCount == 0) return "Выбери ложку, затем миску и сковороду.";
            return "Лопаткой переверни, потом сними и положи на тарелку.";
        }

        private void DrawFrying()
        {
            DrawWorkspaceBackground(stoveTop);
            Vector2 p = Pointer();
            bool canChoose = oilInPan && plated < Goal && !HasDialogue && onTurner < 0;
            if (oilInPan)
                Ellipse(new Rect(562, 312, 305, 286), new Color(0.81f, 0.55f, 0.13f, 0.23f));
            else if (draggedIngredient != Item.Oil)
                DrawSceneSprite(OilArea, oilArt, !HasDialogue && SpriteContains(OilArea, oilArt, p));
            DrawSceneSprite(FryBowlArea, bowlTop, canChoose && tool == Tool.Spoon && InBowl(p));
            if (portions > 0)
            {
                float size = 191 * Mathf.Sqrt(portions / (float)FullBowl);
                var rect = new Rect(FryBowlArea.center - Vector2.one * size / 2, Vector2.one * size);
                GUI.DrawTextureWithTexCoords(rect, batter, new Rect(0, 0, 1, 1));
            }
            Text(new Rect(1215, 65, 310, 52), "В миске " + portions + " из " + FullBowl, button, Ink);
            DrawSceneSprite(FrySpoonArea, spoonArt, canChoose &&
                (tool == Tool.Spoon || tool == Tool.Loaded || SpriteContains(FrySpoonArea, spoonArt, p)));
            DrawSceneSprite(TurnerArea, turnerArt, canChoose && (tool == Tool.Turner || SpriteContains(TurnerArea, turnerArt, p)));
            DrawSceneSprite(PlateArea, plateArt, !HasDialogue && onTurner >= 0);
            for (int i = 0; i < plated; i++)
                DrawSceneSprite(new Rect(1217 + i % 2 * 87, 534 + (i / 2) * 28, 121, 94), friedPancake);
            for (int i = 0; i < pancakes.Length; i++)
            {
                if (pancakes[i] == PancakeStage.Empty || i == onTurner) continue;
                Rect area = PancakeArea(i);
                bool first = pancakes[i] == PancakeStage.FirstSide;
                bool burnt = pancakes[i] == PancakeStage.Burnt;
                bool ready = cooking[i] >= (first ? BrownAfter : SecondSideTime);
                Color old = GUI.color;
                if (burnt) GUI.color = new Color(0.24f, 0.14f, 0.09f);
                if (!first && !burnt && cooking[i] < 0.32f)
                    area = ResizeAtCenter(area, Mathf.Max(0.08f, Mathf.Abs(Mathf.Cos(cooking[i] * Mathf.PI / 0.32f))), 1);
                DrawSceneSprite(area, PancakeTexture(i), canChoose && (ready || SpriteContains(area, PancakeTexture(i), p)));
                GUI.color = old;
                Rect label = new Rect(area.center.x - 75, 527, 150, 43);
                Fill(label, Panel);
                Text(label, burnt ? "Сгорел" : !ready ? "Жарится" : first ? "Переверни" : "Сними", button, ready ? Honey : Cream);
                float left = first && ready ? (BrownAfter + FlipWindow - cooking[i]) / FlipWindow : cooking[i] / (first ? BrownAfter : SecondSideTime);
                if (!burnt) Fill(new Rect(label.x, label.yMax, 150 * Mathf.Clamp01(left), 7), ready ? Honey : Sage);
            }
            if (draggedIngredient == Item.Oil) DrawSceneSprite(new Rect(p.x - 40, p.y - 64, 80, 128), oilArt);
            if (tool != Tool.None && !HasDialogue)
            {
                if (tool == Tool.Turner)
                    DrawSceneSprite(new Rect(p.x - 33, p.y - 31, 202, 62), turnerArt);
                else
                    DrawSceneSprite(new Rect(p.x - 24, p.y - 20, 57, 134), spoonArt);
                if (tool == Tool.Loaded) Ellipse(new Rect(p.x - 16, p.y - 8, 41, 32), Cream);
                if (onTurner >= 0) DrawSceneSprite(new Rect(p.x - 57, p.y - 49, 125, 98), friedPancake);
            }
            DrawQuest("На тарелке " + plated + "/" + Goal, new[] { FryHint() });
            if (plated == Goal) DrawButton(KitchenAction, "К столу");
        }

        [SerializeField] private Texture2D batter;
    }
}
