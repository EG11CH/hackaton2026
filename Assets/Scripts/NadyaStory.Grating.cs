using UnityEngine;

namespace VseNaSvoihMestah
{
    public sealed partial class NadyaStory
    {
        [Header("Grating · virtual pixels per second")]
        [SerializeField, Min(1)] private float comfortableSpeed = 560;
        [SerializeField, Min(1)] private float tiringSpeed = 1050;
        [SerializeField, Min(0.1f)] private float restSeconds = 1.65f;
        [SerializeField, Min(1)] private float distancePerVegetable = 1480;
        private int gratedCount;
        private float gratedDistance;
        private float fatigue;
        private float resting;
        private bool gratingInProgress;

        private void UpdateGrating(Vector2 pointer)
        {
            Grate(pointer, MouseHeld(), Time.unscaledDeltaTime);
        }

        private void Grate(Vector2 pointer, bool held, float seconds)
        {
            if (resting > 0)
            {
                resting = Mathf.Max(0, resting - seconds);
                fatigue = resting / restSeconds;
                return;
            }
            bool inside = held && GratingZone.Contains(pointer);
            float distance = inside && gratingInProgress ? Mathf.Abs(pointer.y - lastPointer.y) : 0;
            lastPointer = pointer;
            gratingInProgress = inside;
            if (seconds <= 0) return;

            float speed = distance / seconds;
            float strain = Mathf.InverseLerp(comfortableSpeed, Mathf.Max(comfortableSpeed + 1, tiringSpeed), speed);
            float rate = strain > 0 ? strain * 1.45f : (speed < 40 ? -0.62f : -0.18f);
            float active = rate > 0 ? Mathf.Min(seconds, (1 - fatigue) / rate) : seconds;
            float next = Mathf.Clamp01(fatigue + active * rate);
            gratedDistance += Mathf.Min(speed, comfortableSpeed) * active * (1 - 0.36f * (fatigue + next));
            fatigue = next;
            if (fatigue >= 0.99999f)
            {
                resting = restSeconds;
                ShowNotice("Бабушка: Устала? Давай помедленнее, тёрка у нас острая.");
                gratingInProgress = false;
            }
            if (gratedDistance < distancePerVegetable) return;
            gratedDistance -= distancePerVegetable;
            SetIngredient(Vegetables[gratedCount++], IngredientState.Grated);
            if (gratedCount == Vegetables.Length)
            {
                view = View.Preparation;
                gratingInProgress = false;
            }
        }

        private void DrawGrating()
        {
            DrawWorkspaceBackground(gratingBackground);
            float portion = gratedDistance / distancePerVegetable;
            float level = (gratedCount + portion) / Vegetables.Length;
            for (int i = 0; i < (int)(level * 125); i++)
            {
                float x = 592 + Mathf.Sin(i * 3.84f) * (174 - i * 0.68f);
                float y = 763 - i * 0.6f + Mathf.Cos(i * 2.4f) * 9;
                var old = GUI.matrix;
                GUIUtility.RotateAroundPivot(Mathf.Sin(i) * 28, new Vector2(x, y));
                Ellipse(new Rect(x - 30, y, 60, 9), i % 3 == 0 ? Honey : Cream);
                GUI.matrix = old;
            }
            Texture2D vegetable = gratedCount == 3 ? peeledOnionArt : peeledPotatoArt;
            if (resting > 0)
                DrawSceneSprite(new Rect(888, 158, 150, 106), vegetable);
            else
            {
                float y = gratingInProgress ? lastPointer.y : 479;
                float x = gratingInProgress ? lastPointer.x : 557;
                x += Mathf.Sin(Time.unscaledTime * 49) * 16 * fatigue;
                float size = Mathf.Lerp(149, 77, portion);
                DrawSceneSprite(new Rect(x - size / 2, y - size / 2, size, size), vegetable);
                DrawSceneSprite(new Rect(x - 118, y - 143, 1320, 420), gratingHand);
            }
            DrawQuest("Натёрто " + gratedCount + "/4", new[] { resting > 0 ? "Дай руке отдохнуть…" : "Зажми ЛКМ на тёрке и веди овощ вверх-вниз." });
            Fill(new Rect(1150, 35, 401, 111), Panel);
            Text(new Rect(1174, 48, 350, 36), "Усталость", body, Cream);
            Fill(new Rect(1174, 88, 350, 10), Ink);
            Fill(new Rect(1174, 88, 350 * fatigue, 10), Honey);
            Fill(new Rect(1174, 113, 350 * portion, 8), Sage);
        }
    }
}
