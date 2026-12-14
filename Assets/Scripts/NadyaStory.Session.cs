using UnityEngine;

namespace SNimiYaDoma
{
    public sealed partial class NadyaStory
    {
        private const string SaveKey = "Nadya.Checkpoint.v1";
        private static readonly Rect ResumeGame = new Rect(103,377,423,67);
        [SerializeField] private Texture2D[] albumWorks;
        private bool snapped, paused;
        private float idle;
        private AudioClip readyBell;

        internal static void SaveCheckpoint()
        {
            if (!Application.isPlaying) return;
            progress.Completed = AdmissionStory.Completed;
            progress.Work = AdmissionStory.PickedWork;
            progress.Argument = AdmissionStory.ChosenArgument;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(progress));
            PlayerPrefs.Save();
        }

        private void RestoreCheckpoint()
        {
            Progress saved;
            try { saved = JsonUtility.FromJson<Progress>(PlayerPrefs.GetString(SaveKey)); }
            catch (System.ArgumentException) { saved = null; }
            if (saved == null || saved.Wheels == null || saved.Wheels.Length != 3)
            {
                PlayerPrefs.DeleteKey(SaveKey);
                Debug.LogWarning("Не удалось прочитать сохранение.");
                return;
            }
            progress = saved;
            AdmissionStory.Completed = saved.Completed;
            AdmissionStory.PickedWork = saved.Work;
            AdmissionStory.ChosenArgument = saved.Argument;
            atTitle = false;
            page = Page.Closed;
            playerX = 980;
            if (saved.Completed) view = View.DemoEnd;
            else if (saved.Camera && saved.Film)
            {
                progress.MotherEntered = true;
                SwitchScene(AdmissionScene);
            }
            else view = View.Side;
        }

        private bool HandlePause()
        {
            if (page != Page.Closed || HasDialogue || openCabinet.HasValue) return false;
            bool canPause = view == View.Frying || view == View.GrandmaFrying || view == View.Grating ||
                view == View.Preparation || (view == View.Makeup && !referencePreview);
            if (!canPause) return false;
            if (EscapePressed() || paused && (ConfirmPressed() || ClickPressed() && StoryPaper.Resume.Contains(Pointer())))
            {
                paused = !paused;
                if (paused)
                {
                    if (panSound != null) panSound.Pause();
                    if (phoneBell != null) phoneBell.Pause();
                    gratingInProgress = false;
                    closingPin = false;
                    draggingTool = false;
                    draggedIngredient = null;
                }
                else
                {
                    if (panSound != null) panSound.UnPause();
                    if (phoneBell != null) phoneBell.UnPause();
                }
                return true;
            }
            return paused;
        }

        private void DrawPause()
        {
            StoryPaper.Pause(questPanel,button,Pointer());
        }

        private void IdleHint()
        {
            if (HasDialogue || ClickPressed() || MouseHeld() || MovementDirection()!=0 || page!=Page.Closed)
            { idle=0; return; }
            idle += Time.unscaledDeltaTime;
            if (idle < 22) return;
            idle=0;
            string hint=null;
            switch(view)
            {
                case View.Side:
                    if (openCabinet.HasValue)
                    {
                        Spot cabinet = openCabinet.Value;
                        if (kitchenPhase == KitchenPhase.StorePot) hint = SideKitchenHint();
                        else if (kitchenPhase == KitchenPhase.FetchCream) hint = "Возьму сметану с нижней полки.";
                        else if (CabinetCoverTexture(cabinet) != null)
                            hint = cabinet == Spot.Drawer ? "Загляну под полотенце." : "Отодвину банку.";
                        else if (System.Array.Exists(Contents[cabinet], IsCabinetItemVisible))
                            hint = "Проверю, что ещё осталось на полке.";
                        else hint = "Здесь я всё взяла. Можно закрыть.";
                    }
                    else if (!IsBedroom) hint=kitchenPhase==KitchenPhase.Search ? NextSearchHint() : SideKitchenHint();
                    else hint=!progress.LenaHint ? "Палетка Лены на комоде справа, у зеркала." :
                        !progress.Camera ? "Чемодан у шкафа слева. Номер билета есть в альбоме." :
                        !progress.GrandmaHint ? "На столе лежит бабушкин рецепт." :
                        !progress.Key ? "Матрёшка на полке над кроватью." : "Проверю верхний ящик комода.";
                    break;
                case View.Preparation: hint=PreparationHint(); break;
                case View.Peeling: hint="Поверну картошку двумя пальцами или правой кнопкой."; break;
                case View.Grating: hint="Попробую вести плавно вверх и вниз."; break;
                case View.Frying: hint=FryHint(); break;
                case View.Snapshot: hint="На столе справа остался билет."; break;
                case View.Dresser: if(progress.DrawerOpen&&!progress.PhotosMoved) hint="Сдвину снимки в сторону."; break;
                case View.Case: if(progress.Ticket&&!progress.CaseOpen) hint="На билете был номер 317."; break;
                case View.Makeup:
                    if(makeupStep==MakeupStep.Apply) hint="Чтобы сменить оттенок, сначала возьму салфетку.";
                    if(makeupStep==MakeupStep.Outfit) hint="Выберу место на кофте и протяну бусину вправо.";
                    break;
            }
            if (!string.IsNullOrEmpty(hint)) ShowNotice(hint.StartsWith("Бабушка:") ? hint : "Надя: " + hint);
        }

        private void RingBell(bool done)
        {
            if (sounds==null || !Application.isPlaying || soundLevel==0) return;
            if (readyBell==null)
            {
                const int rate=24000;
                var data=new float[6000];
                for(int i=0;i<data.Length;i++)
                {
                    float t=i/(float)rate;
                    data[i]=.24f*Mathf.Min(1,t*200)*Mathf.Exp(-19*t)*Mathf.Sin(2*Mathf.PI*880*t);
                }
                readyBell=AudioClip.Create("Таймер", data.Length,1,rate,false);
                readyBell.SetData(data,0);
            }
            sounds.PlayOneShot(readyBell,done?1f:.7f);
        }
    }
}
