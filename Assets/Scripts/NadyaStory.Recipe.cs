using UnityEngine;

namespace SNimiYaDoma
{
    public sealed partial class NadyaStory
    {
        [SerializeField] private Font writingFont;
        [SerializeField, TextArea(8, 18)] private string recipe =
            "3 картофелины, 1 луковица, 1 яйцо, мука, соль,\n" +
            "растительное масло и сметана к подаче.\n\n" +
            "1. Вымой картошку. Очисти её и лук.\n" +
            "2. Натри картошку и лук.\n" +
            "3. Добавь яйцо, муку и соль. Перемешай.\n" +
            "4. Разогрей сковороду с маслом. Выкладывай\n" +
            "массу ложкой, а переворачивай драники лопаткой,\n" +
            "когда края подрумянятся.\n" +
            "5. Подавай со сметаной.";
        private const string GrandmaClue = "Принеси листок из верхнего ящика комода. Ключ в матрёшке, в самой маленькой. Фотобумага для полароида лежит под старыми снимками. Листок сверху возьми";
        private static readonly Rect Remember = new Rect(430, 805, 740, 62);
        [SerializeField] private Texture2D grandmaWriting;
        private GUIStyle handwriting;
        private GUIStyle heading;

        private void ShowMeal()
        {
            view = View.Meal;
            Say(() => StartCoroutine(WriteRecipe()),
                new DialogueLine("Бабушка", burntCount >= BurnLimit ? "Вот так, вместе и справились. Попробуй со сметаной!"
                    : quickFlips >= 4 ? "Как ловко ты их переворачиваешь! Садись ко мне, пока горячие."
                    : "Спасибо за сметану, Надюшка. Садись ко мне, пока горячие."),
                new DialogueLine("Надя", "Бабуль, запишешь мне рецепт? Я хочу потом сама приготовить."),
                new DialogueLine("Бабушка", GrandmaClue));
        }

        private System.Collections.IEnumerator WriteRecipe()
        {
            progress.GrandmaHint = true;
            SaveCheckpoint();
            view = View.Writing;
            PlaySound(paperSound);
            yield return new WaitForSecondsRealtime(2.8f);
            SwitchScene(BedroomScene);
        }

        private void DrawRecipe()
        {
            if (view == View.Writing)
            {
                GUI.DrawTexture(Stage, grandmaWriting, ScaleMode.StretchToFill);
                return;
            }
            GUI.DrawTexture(Stage, letterInHands, ScaleMode.StretchToFill);
            if (handwriting == null)
            {
                handwriting = MakeStyle(34, FontStyle.Normal, TextAnchor.UpperLeft);
                heading = MakeStyle(48, FontStyle.Bold, TextAnchor.MiddleCenter);
                handwriting.font = heading.font = writingFont;
                handwriting.wordWrap = false;
                string[] lines = recipe.Split('\n');
                while (handwriting.fontSize > 20 && System.Array.Exists(lines,
                    line => handwriting.CalcSize(new GUIContent(line)).x > 666))
                    handwriting.fontSize--;
            }
            Color ink = new Color(0.23f, 0.13f, 0.09f);
            Text(new Rect(423, 129, 700, 66), "Бабушкины драники", heading, ink);
            float y = 206;
            foreach (string line in recipe.Split('\n'))
            {
                Text(new Rect(458, y, 667, 55), line, handwriting, ink);
                y += 43;
            }
            Text(new Rect(725, 658, 405, 70), "Надюшке от бабушки", handwriting, ink);
            DrawButton(Remember, progress.GrandmaHint ? "Вспомнить, где лежит фотобумага" : "Вспомнить бабушкину кухню");
            DrawButton(CabinetBack, "В комнату");
        }
    }
}
