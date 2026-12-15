using UnityEngine;

namespace VseNaSvoihMestah
{
    public sealed partial class NadyaStory
    {
        private const float GrandmaIntro = 2.6f;
        private const float BatchTime = 3.8f;
        private float grandmaTime;
        private int grandmaSlot;
        private int grandmaBatchSize;
        private bool grandmaBatch;

        private void StartGrandma()
        {
            view = View.GrandmaFrying;
            grandmaTime = -GrandmaIntro;
            grandmaBatch = false;
            if (onTurner >= 0)
            {
                pancakes[onTurner] = PancakeStage.Empty;
                plated++;
                onTurner = -1;
            }
            int kept = 0;
            for (int i = 0; i < pancakes.Length; i++)
                if (pancakes[i] != PancakeStage.Burnt && pancakes[i] != PancakeStage.Empty)
                    pancakes[kept++] = pancakes[i];
            while (kept < pancakes.Length) pancakes[kept++] = PancakeStage.Empty;
        }

        private void AdvanceGrandma(float dt)
        {
            grandmaTime += dt;
            if (grandmaTime < 0) return;
            if (!grandmaBatch)
            {
                if (FryingDone)
                {
                    FinishIfEmpty();
                    return;
                }
                grandmaBatch = true;
                grandmaBatchSize = Mathf.Min(pancakes.Length, portions + PanCount);
                for (int i = 0; i < pancakes.Length; i++)
                {
                    if (pancakes[i] == PancakeStage.Empty && portions > 0)
                    {
                        pancakes[i] = PancakeStage.FirstSide;
                        portions--;
                    }
                    cooking[i] = 0;
                }
            }

            // Turn each potato pancake in order, then carry them across to the plate.
            float beat = BatchTime / (grandmaBatchSize * 2);
            grandmaSlot = Mathf.Min(grandmaBatchSize - 1, (int)(Mathf.Repeat(grandmaTime, BatchTime / 2) / beat));
            for (int i = 0; i < pancakes.Length; i++)
            {
                if (pancakes[i] == PancakeStage.Empty) continue;
                float flip = (i + .5f) * beat;
                if (grandmaTime >= flip + BatchTime / 2)
                {
                    pancakes[i] = PancakeStage.Empty;
                    plated++;
                }
                else if (grandmaTime >= flip)
                {
                    pancakes[i] = PancakeStage.SecondSide;
                    cooking[i] = grandmaTime - flip;
                }
            }
            if (grandmaTime < BatchTime) return;
            grandmaTime = 0;
            grandmaBatch = false;
            FinishIfEmpty();
        }

        private void DrawGrandmaFrying()
        {
            if (grandmaTime < 0)
            {
                DrawWorkspaceBackground(roomBackground);
                DrawPanOnStove();
                DrawSceneSprite(new Rect(1001, 438, 45, 28), friedPancake);
                DrawPerson(youngNadya, 820, FloorY + 9, 304, false, false, Honey);
                DrawPerson(grandmother, 1170, FloorY - 5, 394, true, false, Cream);
                float t = Mathf.Sin(grandmaTime * 5);
                var pivot = new Vector2(1155, 494);
                Matrix4x4 old = TurnDrawingAt(pivot, 14 + 10 * t);
                DrawSceneSprite(new Rect(1013, 475, 148, 39), turnerArt);
                GUI.matrix = old;
                DrawQuest("У плиты", new[] { "Бабушка показывает, как жарить драники." });
                return;
            }
            DrawFrying();
            bool plating = grandmaTime >= BatchTime / 2;
            float tSlot = Mathf.Repeat(grandmaTime * grandmaBatchSize * 2 / BatchTime, 1);
            Vector2 point = FryPositions[grandmaSlot];
            if (plating)
            {
                float move = Mathf.SmoothStep(0, 1, (tSlot - .5f) * 2);
                point = Vector2.Lerp(point, PlateArea.center, move);
                point.y -= Mathf.Sin(move * Mathf.PI) * 78;
            }
            DrawQuest("Бабушка у плиты", new[] { plating ? "Теперь можно снимать." : "Когда края золотистые, переворачиваем." });
            if (!grandmaBatch) return;
            Matrix4x4 before = TurnDrawingAt(point, -12 - 15 * Mathf.Sin(tSlot * Mathf.PI));
            DrawSceneSprite(new Rect(point.x - 39, point.y - 20, 253, 71), turnerArt);
            GUI.matrix = before;
            if (plating && tSlot >= .5f && tSlot < .98f)
                DrawSceneSprite(new Rect(point.x - 57, point.y - 51, 114, 102), friedPancake);
        }
    }
}
