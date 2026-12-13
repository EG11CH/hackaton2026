using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace VseNaSvoihMestah
{
    public sealed partial class NadyaStory
    {
        private enum Page { Closed, Home, Settings, Credits, Album }
        private Page page;
        private bool atTitle;
        private bool itemPage;
        private static bool quietMotion;
        private static int soundLevel;
        private GUIStyle coverTitle, menuText, menuSmall;
        private Texture2D coverShade;
        private static readonly Rect MenuTab = new Rect(34, 815, 170, 52);
        private static readonly Rect AlbumTab = new Rect(218, 815, 204, 52);
        private static readonly Rect BackTab = new Rect(98, 732, 299, 64);
        private static readonly Rect AlbumBack = new Rect(189, 783, 272, 60);
        private static readonly Rect AlbumNext = new Rect(1032, 783, 380, 60);
        private static Rect HomeRow(int index) => new Rect(103, 467 + 82 * index, 423, 67);
        private static Rect Level(int index) => new Rect(110 + index * 106, 411, 96, 59);
        private static readonly Rect MotionRow = new Rect(110, 547, 435, 62);

        private static bool EscapePressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        private bool CanBrowse => (view == View.Side || view == View.DemoEnd) &&
            !HasDialogue && !openCabinet.HasValue && !pullingStool && !transitioning;

        private void OpenPage(Page next)
        {
            page = next;
            itemPage = false;
            PlaySound(paperSound);
        }

        private void BackFromPage()
        {
            if (page == Page.Settings || page == Page.Credits) OpenPage(Page.Home);
            else if (!atTitle) OpenPage(Page.Closed);
        }

        private bool HandlePages(Vector2 point, bool click, bool escape, bool confirm)
        {
            if (page == Page.Closed)
            {
                if (!CanBrowse) return false;
                if (IsBedroom && click && AlbumTab.Contains(point)) OpenPage(Page.Album);
                else if (view == View.Side && (escape || (click && MenuTab.Contains(point)))) OpenPage(Page.Home);
                else return false;
                return true;
            }
            if (escape) BackFromPage();
            else if (page == Page.Home)
            {
                if (confirm || (click && HomeRow(0).Contains(point)))
                {
                    atTitle = false;
                    OpenPage(Page.Closed);
                }
                else if (click && HomeRow(1).Contains(point)) OpenPage(Page.Settings);
                else if (click && HomeRow(2).Contains(point)) OpenPage(Page.Credits);
            }
            else if (click && page == Page.Album)
            {
                if (AlbumBack.Contains(point)) BackFromPage();
                else if (AlbumNext.Contains(point))
                {
                    itemPage = !itemPage;
                    PlaySound(paperSound);
                }
            }
            else if (click && BackTab.Contains(point)) BackFromPage();
            else if (click && page == Page.Settings)
            {
                for (int i = 0; i < 5; i++)
                    if (Level(i).Contains(point))
                    {
                        soundLevel = i;
                        PlayerPrefs.SetInt("Nadya.Sound", i);
                        ApplyVolume();
                        PlaySound(paperSound);
                    }
                if (MotionRow.Contains(point))
                {
                    quietMotion = !quietMotion;
                    PlayerPrefs.SetInt("Nadya.ReducedMotion", quietMotion ? 1 : 0);
                    PlaySound(paperSound);
                }
            }
            return true;
        }

        private void DrawPageTabs()
        {
            if (!CanBrowse) return;
            Vector2 point = Pointer();
            if (view == View.Side) DrawDeskButton(MenuTab, "Меню", point);
            if (IsBedroom) DrawDeskButton(AlbumTab, "Альбом", point);
        }

        private void DrawPage()
        {
            if (coverTitle == null)
            {
                coverTitle = MakeStyle(76, FontStyle.Bold, TextAnchor.MiddleLeft);
                menuText = MakeStyle(33, FontStyle.Normal, TextAnchor.MiddleLeft);
                menuSmall = MakeStyle(21, FontStyle.Normal, TextAnchor.MiddleLeft);
            }
            if (page == Page.Album)
            {
                DrawAlbum();
                return;
            }
            DrawWorkspaceBackground(roomBackground);
            DrawWindowLight();
            if (coverShade == null)
            {
                var pixels = new Color32[256];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color(0.13f, 0.065f, 0.051f, Mathf.SmoothStep(0.87f, 0.05f, (i-35)/162f));
                coverShade = CreateFaceLayer(new Rect(0,0,256,1), pixels);
            }
            GUI.DrawTexture(Stage,coverShade);
            Text(new Rect(110, 96, 620, 47), "С Е М Е Й Н Ы Й   А Л Ь Б О М", menuSmall, Honey);
            Fill(new Rect(110, 155, 286, 2), Honey);
            if (page == Page.Home)
            {
                Text(new Rect(101, 171, 794, 224), "Всё на своих\nместах", coverTitle, Cream);
                MenuLink(HomeRow(0), atTitle ? "Играть" : "Продолжить", true);
                MenuLink(HomeRow(1), "Настройки");
                MenuLink(HomeRow(2), "Авторы");
                Text(new Rect(110, 782, 680, 48), "A / D  —  ходить      ·      Мышь  —  взаимодействовать", menuSmall, Cream);
                return;
            }
            if (page == Page.Settings)
            {
                Text(new Rect(101, 177, 670, 126), "Настройки", coverTitle, Cream);
                Text(new Rect(110, 336, 490, 60), "Громкость звуков", menuText, Cream);
                for (int i = 0; i < 5; i++)
                {
                    Rect r = Level(i);
                    Fill(r, soundLevel == i ? Honey : DeskAccent);
                    if (r.Contains(Pointer())) Border(r,Cream,2);
                    Text(r, i == 0 ? "Выкл." : (i * 25) + "%", button, soundLevel == i ? Ink : Cream);
                }
                DrawDeskButton(MotionRow, quietMotion ? "Движение уменьшено" : "Обычное движение", Pointer());
            }
            else
            {
                Text(new Rect(101, 177, 670, 126), "Авторы", coverTitle, Cream);
                Text(new Rect(110, 342, 654, 99), "Команда «Всё на своих местах»", menuText, Cream);
            }
            MenuLink(BackTab, "Назад");
        }

        private void MenuLink(Rect r, string label, bool primary = false)
        {
            bool hover = r.Contains(Pointer());
            if (primary || hover)
            {
                Fill(r, hover ? Honey : Cream);
                Fill(new Rect(r.x + 7, r.y + 7, 4, r.height - 14), DeskAccent);
            }
            else Fill(new Rect(r.x, r.yMax-1, r.width, 1), new Color(1,0.87f,0.68f,0.36f));
            Text(new Rect(r.x + 27, r.y, r.width - 35, r.height), label, menuText, primary || hover ? DeskInk : Cream);
        }

        private void DrawAlbum()
        {
            DrawWorkspaceBackground(roomBackground);
            Fill(Stage,new Color(0.1f,0.05f,0.04f,0.72f));
            DrawFrame(new Rect(154,72,1292,681));
            DrawPaper(new Rect(165,82,631,660));
            DrawPaper(new Rect(804,82,631,660));
            for (int i = 0; i < 7; i++)
            {
                float y = 144 + i*88;
                Ellipse(new Rect(777,y,14,14),DeskInk);
                Ellipse(new Rect(810,y,14,14),DeskInk);
                Fill(new Rect(783,y+3,34,6),Honey);
            }
            AlbumEntry(0,itemPage ? "Кассета с фотобумагой" : "Бабушкины драники",
                itemPage ? progress.Film : progress.GrandmaHint,
                itemPage ? "Бабушка спрятала её под старыми фотографиями." : "Первый драник мы всегда делили пополам.",
                itemPage ? "Найти ключ и открыть комод" : "Прочитать письмо на столе",
                itemPage ? filmTinArt : mealIllustration);
            AlbumEntry(1,itemPage ? "Polaroid" : "Перед свиданием",
                itemPage ? progress.Camera : progress.LenaHint,
                itemPage ? "Лена помнила, в каком кармане он лежит." : "Лена тогда проводила меня до остановки.",
                itemPage ? "Проверить чемодан у шкафа" : "Взять палетку у зеркала",
                itemPage ? pocketArt : null);
            DrawDeskButton(AlbumBack, view == View.DemoEnd ? "К финалу" : "В комнату", Pointer());
            DrawDeskButton(AlbumNext, itemPage ? "К воспоминаниям" : "К находкам", Pointer());
        }

        private void AlbumEntry(int side, string label, bool found, string caption, string clue, Texture2D art)
        {
            float x = 209 + side*639;
            Text(new Rect(x,127,550,54), label, title, DeskInk);
            var card = new Rect(x+8,236,520,316);
            Matrix4x4 old = TurnDrawingAt(card.center,side == 0 ? -3 : 3);
            if (!found)
            {
                Border(card,DeskPaperShade,3);
                Text(card,"Здесь будет снимок",button,DeskAccent);
            }
            else if (side == 1 && !itemPage)
                DrawInstantPrint(new Rect(x+110,191,313,391),1,progress.Look);
            else
            {
                DrawPaper(card);
                var image = new Rect(card.x+10,card.y+10,500,284);
                if (art != null) GUI.DrawTexture(image,art,ScaleMode.ScaleAndCrop);
                else if (letterInHands != null) GUI.DrawTexture(image,letterInHands,ScaleMode.ScaleAndCrop);
                Fill(new Rect(card.center.x-56,card.y-10,112,26),new Color(0.83f,0.67f,0.40f,0.66f));
            }
            GUI.matrix = old;
            Text(new Rect(x,617,540,95),found ? caption : clue,body,found ? DeskInk : DeskAccent);
        }
    }
}
