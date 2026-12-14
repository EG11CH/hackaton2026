using UnityEngine;

namespace SNimiYaDoma
{
    public sealed partial class NadyaStory
    {
        private enum Tool { None, Spoon, Loaded, Turner }
        private const int Goal = 16;
        private const int BurnLimit = 6;
        private const int FullBowl = Goal;
        private int burntCount;
        private int quickFlips;
        private bool warnedEarly;
        private const float BrownAfter = 4.5f;
        private const float ReadyWindow = 7f;
        private const float SecondSideTime = 3.6f;
        private readonly PancakeStage[] pancakes = new PancakeStage[FryPositions.Length];
        private readonly float[] cooking = new float[FryPositions.Length];
        private int portions = FullBowl;
        private int plated;
        private int onTurner = -1;
        private Tool tool;
        private bool oilInPan;
        private bool draggingTool;
        private GUIStyle fryingLabel;

        private int PanCount
        {
            get
            {
                int count = 0;
                foreach (var state in pancakes) if (state != PancakeStage.Empty) count++;
                return count;
            }
        }
        private int Capacity => plated == 0 ? 1 : pancakes.Length;
        private bool CanServe => portions > 0 && tool != Tool.Loaded && PanCount < Capacity;
        private bool FryingDone => portions == 0 && tool != Tool.Loaded && PanCount == 0;

        private void TickPan(float dt)
        {
            if (HasDialogue || transitioning || view != View.Frying) return;
            for (int i = 0; i < pancakes.Length; i++)
            {
                if (i == onTurner || pancakes[i] == PancakeStage.Empty || pancakes[i] == PancakeStage.Burnt) continue;
                cooking[i] += dt;
                float readyAt = pancakes[i] == PancakeStage.FirstSide ? BrownAfter : SecondSideTime;
                if (cooking[i] >= readyAt && cooking[i]-dt < readyAt && cooking[i] <= readyAt+ReadyWindow)
                    RingBell(pancakes[i] == PancakeStage.SecondSide);
                if (cooking[i] <= readyAt + ReadyWindow) continue;
                pancakes[i] = PancakeStage.Burnt;
                burntCount++;
                if (burntCount == BurnLimit)
                {
                    draggingTool = false;
                    if (tool == Tool.Loaded) portions++;
                    tool = Tool.None;
                    Say(StartGrandma, new DialogueLine("Бабушка", "Надюш, давай я сама, а ты посмотришь. Следи за обеими сторонами, чтобы драники не подгорели."));
                    return;
                }
                ShowNotice("Бабушка: Ничего, сними подгоревший лопаткой.");
            }
        }

        private void UpdateFrying(Vector2 pointer)
        {
            TickPan(Time.unscaledDeltaTime);
            if (HasDialogue) return;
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
            if (tool != Tool.Loaded && SpriteContains(FrySpoonArea, spoonArt, pointer))
            {
                tool = Tool.Spoon;
                draggingTool = true;
            }
            else if (SpriteContains(TurnerArea, turnerArt, pointer))
            {
                if (tool == Tool.Loaded) portions++;
                tool = Tool.Turner;
                draggingTool = true;
            }
            else if (InBowl(pointer))
            {
                if (tool == Tool.Spoon) Scoop();
                else if (tool != Tool.Loaded) ShowNotice("Возьми ложку");
            }
            else if (PanContains(pointer)) UsePan(pointer);
        }

        private static bool PanContains(Vector2 pointer)
        {
            Vector2 offset = pointer - PanArea.center;
            return new Vector2(offset.x / (PanArea.width / 2), offset.y / (PanArea.height / 2)).sqrMagnitude <= 1;
        }

        private void Scoop()
        {
            if (CanServe)
            {
                portions--;
                tool = Tool.Loaded;
                notice = null;
            }
            else ShowNotice(portions == 0 ? "Миска уже пуста" : "Сначала сними драник со сковороды");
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
                    FinishIfEmpty();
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
            if (tool != Tool.Loaded || PanCount >= Capacity) return;
            int slot = -1;
            float closest = float.PositiveInfinity;
            for (int i = 0; i < pancakes.Length; i++)
            {
                float distance = (FryPositions[i] - p).sqrMagnitude;
                if (pancakes[i] != PancakeStage.Empty || distance >= closest) continue;
                closest = distance;
                slot = i;
            }
            if (slot < 0) return;
            pancakes[slot] = PancakeStage.FirstSide;
            cooking[slot] = 0;
            tool = Tool.Spoon;
            notice = null;
        }

        private void Plate()
        {
            if (onTurner < 0) return;
            pancakes[onTurner] = PancakeStage.Empty;
            onTurner = -1;
            plated++;
            tool = Tool.Turner;
            notice = null;
            if (plated == 1) ShowNotice("Бабушка: Молодец! Теперь можешь жарить до четырёх сразу.");
            FinishIfEmpty();
        }

        private void FinishIfEmpty()
        {
            if (!FryingDone) return;
            if (panSound != null) panSound.Stop();
            tool = Tool.None;
            draggingTool = false;
            Say(() => {
                view = View.Side;
                kitchenPhase = KitchenPhase.FetchCream;
            }, new DialogueLine("Бабушка", "Надюшка, достань, пожалуйста, сметану из холодильника. Я пока отнесу драники на стол."));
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
            if (FryingDone) return "Драники готовы.";
            if (onTurner >= 0) return "Положи драник на тарелку.";
            if (System.Array.IndexOf(pancakes, PancakeStage.Burnt) >= 0) return "Сними подгоревший драник лопаткой.";
            if (tool == Tool.Loaded) return "Выложи на свободное место.";
            if (PanCount > 0 && System.Array.IndexOf(pancakes, PancakeStage.FirstSide) < 0)
                return "Сними драник, пока полоска не исчезла.";
            if (PanCount == Capacity || portions == 0) return "Лопаткой переверни, затем сними на тарелку.";
            if (plated == 0 && PanCount == 0) return "Сначала один драник. Зачерпни смесь ложкой.";
            if (tool == Tool.Turner && PanCount == 0) return "Возьми ложку для новой порции.";
            if (tool == Tool.Spoon) return PanCount > 0 ? "Добавь порцию или возьми лопатку." : "Зачерпни массу из миски.";
            if (PanCount == 0) return "Выбери ложку, затем миску и сковороду.";
            return "Лопаткой переверни, потом сними и положи на тарелку.";
        }

        private void DrawFrying()
        {
            DrawWorkspaceBackground(stoveTop);
            if (fryingLabel == null)
            {
                fryingLabel = MakeStyle(19, FontStyle.Normal, TextAnchor.MiddleCenter);
                fryingLabel.wordWrap = false;
            }
            Vector2 p = Pointer();
            bool demo = view == View.GrandmaFrying;
            bool canChoose = oilInPan && !demo && !HasDialogue && onTurner < 0;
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
            if (tool != Tool.Spoon && tool != Tool.Loaded)
                DrawSceneSprite(FrySpoonArea, spoonArt, canChoose && SpriteContains(FrySpoonArea, spoonArt, p));
            if (tool != Tool.Turner && !demo)
                DrawSceneSprite(TurnerArea, turnerArt, canChoose && SpriteContains(TurnerArea, turnerArt, p));
            DrawSceneSprite(PlateArea, plateArt, !demo && !HasDialogue && onTurner >= 0);
            for (int i = 0; i < plated; i++)
            {
                float angle = (i % 5) * Mathf.PI * .4f - Mathf.PI * .5f;
                Vector2 center = PlateArea.center + new Vector2(82 * Mathf.Cos(angle), 74 * Mathf.Sin(angle) - 13 * (i / 5));
                DrawSceneSprite(new Rect(center.x - 56, center.y - 46, 112, 92), friedPancake);
            }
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
                if (demo) continue;
                Rect label = new Rect(area.center.x - 65, area.center.y + (i < 2 ? -92 : 51), 130, 37);
                DrawQuestPaper(label);
                Text(label, burnt ? "Сгорел" : !ready ? "Жарится" : first ? "Переверни" : "Сними", fryingLabel, ready ? StoryPaper.Rust : StoryPaper.Ink);
                float left = ready ? 1 - (cooking[i] - (first ? BrownAfter : SecondSideTime)) / ReadyWindow
                                   : cooking[i] / (first ? BrownAfter : SecondSideTime);
                if (!burnt) Fill(new Rect(label.x, label.yMax, label.width * Mathf.Clamp01(left), 6), ready ? (left < .32f ? StoryPaper.Rust : Honey) : Sage);
            }
            if (demo) return;
            if (draggedIngredient == Item.Oil) DrawSceneSprite(new Rect(p.x - 40, p.y - 64, 80, 128), oilArt);
            if (tool != Tool.None && !HasDialogue)
            {
                if (tool == Tool.Turner)
                    DrawSceneSprite(new Rect(p.x - 33, p.y - 31, 202, 62), turnerArt);
                else
                    DrawSceneSprite(new Rect(p.x - 24, p.y - 20, 57, 134), spoonArt);
                if (tool == Tool.Loaded) GUI.DrawTexture(new Rect(p.x - 16, p.y - 15, 34, 41), batter);
                if (onTurner >= 0) DrawSceneSprite(new Rect(p.x - 57, p.y - 49, 125, 98), friedPancake);
            }
            DrawQuest("Готово " + plated + " · Смеси " + portions, new[] { FryHint() });
            DrawQuestPaper(new Rect(24, 178, 365, 87));
            Text(new Rect(58, 201, 294, 36), "Подгорело " + burntCount + " из " + BurnLimit, small, Ink);
        }

        [SerializeField] private Texture2D batter;
    }
}
