using UnityEngine;

namespace VseNaSvoihMestah
{
    public sealed partial class NadyaStory
    {
        [Header("Grating · virtual pixels per second")]
        [SerializeField, Min(1)] private float comfortableSpeed = 800;
        [SerializeField, Min(1)] private float tiringSpeed = 1650;
        [SerializeField, Min(0.1f)] private float restSeconds = 1.1f;
        [SerializeField, Min(1)] private float distancePerVegetable = 520;
        private int gratedCount;
        private float gratedDistance;
        private float fatigue;
        private float resting;
        private bool gratingInProgress;

        private void UpdateGrating(Vector2 pointer)
        {
            Grate(pointer, MouseHeld(), Time.unscaledDeltaTime);
        }

        private float handY = 479;
        private float speedAverage;

        private void Grate(Vector2 pointer, bool held, float seconds)
        {
            if (seconds <= 0) return;
            if (resting > 0)
            {
                resting = Mathf.Max(0, resting - seconds);
                fatigue = resting / restSeconds;
                return;
            }

            // Follow one vertical rail, keeping the last position on release.
            bool active = held && (gratingInProgress || GratingZone.Contains(pointer));
            float y = Mathf.Clamp(pointer.y, GratingZone.yMin, GratingZone.yMax);
            float travel = active && gratingInProgress ? Mathf.Abs(y - lastPointer.y) : 0;
            if (active) handY = Mathf.Lerp(handY, y, 1 - Mathf.Exp(-21 * seconds));
            lastPointer = new Vector2(pointer.x, y);
            gratingInProgress = active;

            // Average over several input samples so a single trackpad event cannot exhaust the hand.
            speedAverage = Mathf.Lerp(speedAverage, travel / seconds, 1 - Mathf.Exp(-12 * seconds));
            float strain = Mathf.InverseLerp(comfortableSpeed, tiringSpeed, speedAverage);
            fatigue = Mathf.Clamp01(fatigue + seconds * (strain > 0 ? strain * 3.8f : -0.85f));
            if (fatigue >= 1)
            {
                resting = restSeconds;
                Say(null, new DialogueLine("Надя", "Ой, рука устала. Я чуть-чуть отдохну и попробую помедленнее."));
                speedAverage = 0;
                gratingInProgress = false;
                return;
            }
            gratedDistance += Mathf.Min(travel, comfortableSpeed * seconds) * (1 - strain);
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
            Texture2D vegetable = gratedCount == 3 ? peeledOnionArt : peeledPotatoArt;
            const float x = 550;
            float size = Mathf.Lerp(149, 98, portion);
            DrawSceneSprite(new Rect(x - size / 2, handY - size / 2, size, size), vegetable);
            DrawSceneSprite(new Rect(x - 118, handY - 143, 1320, 420), gratingHand);
            DrawQuest("Натёрто " + gratedCount + "/4", new[] { resting > 0 ? "Небольшая передышка…" : "Зажми ЛКМ и плавно веди вверх-вниз." });
            Fill(new Rect(1150, 35, 401, 111), Panel);
            Text(new Rect(1174, 48, 350, 36), "Усталость", body, Cream);
            Fill(new Rect(1174, 88, 350, 10), Ink);
            Fill(new Rect(1174, 88, 350 * fatigue, 10), Honey);
            Fill(new Rect(1174, 113, 350 * portion, 8), Sage);
        }
    }
}
