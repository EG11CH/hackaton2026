using UnityEngine;

namespace SNimiYaDoma
{
    public sealed partial class NadyaStory
    {
        [Header("Grating · virtual pixels per second")]
        [SerializeField, Min(1)] private float comfortableSpeed = 1350;
        [SerializeField, Min(1)] private float tiringSpeed = 3000;
        [SerializeField, Min(0.1f)] private float restSeconds = 0.45f;
        [SerializeField, Min(1)] private float distancePerVegetable = 300;
        private int gratedCount;
        private float gratedDistance;
        private const float FatigueLimit = .52f;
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
                fatigue = FatigueLimit * resting / restSeconds;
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
            fatigue = Mathf.Clamp01(fatigue + seconds * (strain > 0 ? strain * 1.2f : -1.5f));
            if (fatigue >= FatigueLimit)
            {
                resting = restSeconds;
                gratedDistance = Mathf.Max(0,gratedDistance-60);
                ShowNotice("Надя: Ой, рука устала. Буду тереть помедленнее.");
                lastPointer = pointer;
                speedAverage = 0;
                gratingInProgress = false;
                return;
            }
            gratedDistance += Mathf.Min(travel, seconds * 680f) * (1 - .9f * strain);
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
            float size = Mathf.Lerp(224, 172, portion);
            DrawSceneSprite(new Rect(x - size / 2, handY + 9 - size / 2, size, size), vegetable);
            DrawSceneSprite(new Rect(x - 90, handY - 134, 1190, 381), gratingHand);
            DrawQuest("Натёрто " + gratedCount + "/4", new[] { resting > 0 ? "Небольшая передышка…" : "Зажми ЛКМ и плавно веди вверх-вниз." });
            DrawQuestPaper(new Rect(1130, 20, 433, 144));
            Text(new Rect(1174, 48, 350, 36), "Усталость", body, StoryPaper.Ink);
            Fill(new Rect(1174, 88, 350, 14), new Color(.98f, .91f, .75f));
            Fill(new Rect(1174, 88, 350 * Mathf.Clamp01(fatigue / FatigueLimit), 14), new Color(.05f, .28f, .41f));
            Fill(new Rect(1174, 113, 350 * portion, 8), Sage);
        }
    }
}
