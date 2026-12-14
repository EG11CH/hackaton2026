using UnityEngine;

namespace SNimiYaDoma
{
    public sealed partial class NadyaStory
    {
        [Header("Room · keepsakes")]
        [SerializeField] private Texture2D caseClosedArt;
        [SerializeField] private Texture2D caseOpenArt;
        [SerializeField] private Texture2D cameraArt;
        [SerializeField] private Texture2D dollArt;
        [SerializeField] private Texture2D keyArt;
        [SerializeField] private Texture2D paletteArt;
        [SerializeField] private Texture2D photosArt;
        [SerializeField] private Texture2D filmArt;
        [SerializeField] private Texture2D ticketArt;
        [SerializeField] private Texture2D dresserArt;
        [SerializeField] private Texture2D drawerInside;
        [SerializeField] private Texture2D sisters;
        [SerializeField] private Texture2D instantCameraArt;
        [SerializeField] private Texture2D pocketArt;
        [SerializeField] private Texture2D filmTinArt;
        private const string AdmissionScene = "AdmissionMemory";

        [System.Serializable]
        private sealed class Progress
        {
            public bool Completed;
            public int Work, Argument;
            public int[] Look;
            public DateOutfit Outfit;
            public int DateAnswer = -1;
            public bool GrandmaHint;
            public bool LenaHint;
            public bool Ticket;
            public bool Key;
            public bool CaseOpen;
            public bool DrawerOpen;
            public bool Camera;
            public bool Film;
            public bool MotherEntered;
            public int DollStep;
            public bool PhotosMoved;
            public float PhotoDirection = 1;
            public int[] Wheels = new int[3];
        }

        private static readonly Rect TicketOnTable = new Rect(1140, 635, 300, 158);
        private static readonly Rect OpenCase = new Rect(498, 92, 604, 652);
        private static readonly Rect Pocket = new Rect(698, 176, 205, 159);
        private const int DollCount = 6;
        private const float OpeningTime = 0.62f;
        private float openedAt = -1;
        private float OpenFraction => Mathf.Clamp01((Time.unscaledTime - openedAt) / OpeningTime);
        private static readonly Rect KeyOnDesk = new Rect(706, 419, 188, 84);
        private static readonly Rect PhotoPile = new Rect(547, 187, 508, 433);
        private static readonly Rect FilmBox = new Rect(693, 255, 215, 254);
        private static readonly Rect Unlock = new Rect(645, 746, 310, 64);
        private static readonly Rect DrawerLock = new Rect(724, 409, 152, 108);
        private static readonly Rect DrawerKey = new Rect(641, 547, 318, 156);
        private static Rect Wheel(int i) => new Rect(694 + 76 * i, 418, 59, 106);
        private static Rect DollAt(int index)
        {
            float height = 596 - 72 * index;
            return new Rect(800 - height * 0.31f, 675 - height, height * 0.62f, height);
        }

        private Rect DollArea => DollAt(Mathf.Min(progress.DollStep, DollCount - 1));
        private bool movingPhotos;
        private float photoDirection = 1;
        private Vector2 photoGrab;
        private float photoOffset;
        private bool keySelected;
        private float keyStarted = -2;
        private float KeyTime => Mathf.Clamp01((Time.unscaledTime - keyStarted) / .86f);
        [SerializeField] private Texture2D boardDrawing;
        private float snapshotStarted;
        private float caseOpenedAt = -10;
        private Rect RisingCamera
        {
            get
            {
                float t = Mathf.SmoothStep(0, 1, (Time.unscaledTime - caseOpenedAt) / .78f);
                Rect start = new Rect(Pocket.x, 244, Pocket.width, Pocket.height);
                return new Rect(Vector2.Lerp(start.position, Pocket.position, t), Vector2.Lerp(start.size, Pocket.size, t));
            }
        }
        private bool cameraInPocket;
        private float pocketStarted;
        private GUIStyle ticketNumber;
        private GUIStyle dialNumber;

        private void DrawKeepsakes(bool active, Vector2 pointer)
        {
            foreach (Hotspot spot in hotspots)
            {
                if (spot.Id == Spot.Letter) continue;
                Texture2D art = SideHotspotTexture(spot.Id);
                // The bedroom already has a painted drawer front and lace runner.
                if (spot.Id == Spot.Dresser)
                {
                    if (active && spot.Area.Contains(pointer)) OutlineRectangle(spot.Area);
                    continue;
                }
                bool enabled = spot.Id != Spot.Doll || progress.GrandmaHint;
                DrawSceneSprite(spot.Area, art, enabled && active && SpriteContains(spot.Area, art, pointer));
            }
        }

        private void OpenMemory(Spot id)
        {
            notice = null;
            keySelected = false;
            photoOffset = 0;
            photoDirection = progress.PhotoDirection;
            switch (id)
            {
                case Spot.Letter:
                    view = View.Letter;
                    PlaySound(paperSound);
                    break;
                case Spot.Palette: view = View.Palette; break;
                case Spot.Case: view = View.Case; caseOpenedAt = Time.unscaledTime; break;
                case Spot.Doll:
                    if (progress.GrandmaHint) view = View.Doll;
                    break;
                case Spot.Dresser: view = View.Dresser; break;
            }
        }

        private void CloseMemory()
        {
            if (view == View.Snapshot && !progress.Ticket)
            {
                ShowNotice("Надя: Сначала посмотрю номер на билете.");
                return;
            }
            if (view == View.Snapshot || view == View.Letter || view == View.Palette)
                ChangeMemory(ReturnFromMemory);
            else ReturnFromMemory();
        }

        private void ReturnFromMemory()
        {
            notice = null;
            movingPhotos = false;
            if (view == View.Ticket)
            {
                view = View.Snapshot;
                return;
            }
            if (view == View.Snapshot)
            {
                StoryMusic.SetScene(false);
                progress.LenaHint = progress.Ticket;
            }
            view = View.Side;
            SaveCheckpoint();
            if (progress.MotherEntered || !progress.Camera || !progress.Film) return;
            progress.MotherEntered = true;
            Say(() => SwitchScene(AdmissionScene),
                new DialogueLine("Мама", "Надь, ты идёшь? Все тебя ждут."),
                new DialogueLine("Надя", "Нашла и камеру, и фотобумагу! А на доске до сих пор моя работа из портфолио…"));
        }

        private void StartSnapshot()
        {
            StoryMusic.SetScene(true);
            view = View.Snapshot;
            snapshotStarted = Time.unscaledTime;
            cameraInPocket = false;
            if (progress.LenaHint) RememberCamera();
            else Say(RememberCamera, new DialogueLine("Лена", "Вот так! Посмотри на меня… Готово. Уберу полароид во внутренний карман чемодана."));
        }

        private void RememberCamera()
        {
            cameraInPocket = true;
            pocketStarted = Time.unscaledTime;
            Say(null, new DialogueLine("Лена", "Код чемодана — номер твоего билета в кино. Билет на столике."));
        }

        private void ClickMemory(Vector2 p)
        {
            if (CabinetBack.Contains(p))
            {
                CloseMemory();
                return;
            }
            switch (view)
            {
                case View.Letter:
                    if (!Remember.Contains(p)) return;
                    if (progress.GrandmaHint) Say(null, new DialogueLine("Бабушка", GrandmaClue));
                    else SwitchScene(KitchenScene);
                    break;
                case View.Palette:
                    if (!Remember.Contains(p)) return;
                    if (progress.LenaHint) ChangeMemory(StartSnapshot);
                    else ChangeMemory(EnterMakeup);
                    break;
                case View.Snapshot:
                    if (SpriteContains(TicketOnTable, ticketArt, p))
                    {
                        progress.Ticket = true;
                        notice = null;
                        view = View.Ticket;
                        PlaySound(paperSound);
                    }
                    break;
                case View.Case:
                    if (progress.LenaHint && ReplayFromPocket.Contains(p))
                    {
                        replayFromPocket = true;
                        view = View.Makeup;
                        TakeMakeupPhoto();
                        return;
                    }
                    ClickCase(p);
                    break;
                case View.Doll:
                    if (OpenFraction < 1) return;
                    if (progress.DollStep < DollCount && SpriteContains(DollArea, DollFace(progress.DollStep), p))
                    {
                        progress.DollStep++;
                        openedAt = Time.unscaledTime;
                        PlaySound(drawerSound);
                    }
                    else if (progress.DollStep == DollCount && !progress.Key && SpriteContains(KeyOnDesk, keyArt, p))
                    {
                        progress.Key = true;
                        ShowNotice("Ключ от комода у меня");
                    }
                    break;
                case View.Dresser:
                    ClickDrawer(p);
                    break;
            }
        }

        private void ClickCase(Vector2 p)
        {
            if (progress.CaseOpen)
            {
                if (!progress.Camera && p.y < PocketEdge && SpriteContains(RisingCamera, cameraArt, p))
                {
                    progress.Camera = true;
                    ShowNotice("Взяла Polaroid");
                }
                return;
            }
            if (!progress.LenaHint || !progress.Ticket)
            {
                ShowNotice("Кажется, код придумала Лена. Где её палетка?");
                return;
            }
            int[] digits = progress.Wheels;
            for (int i = 0; i < digits.Length; i++)
            {
                if (!Wheel(i).Contains(p)) continue;
                digits[i] = (digits[i] + (p.y < Wheel(i).center.y ? 1 : 9)) % 10;
                notice = null;
                return;
            }
            if (!Unlock.Contains(p)) return;
            if (digits[0] == 3 && digits[1] == 1 && digits[2] == 7)
            {
                progress.CaseOpen = true;
                caseOpenedAt = Time.unscaledTime;
                PlaySound(drawerSound);
                notice = null;
            }
            else ShowNotice("Не подходит. Попробую ещё раз.");
        }

        private void ClickDrawer(Vector2 p)
        {
            if (KeyTime < 1) return;
            if (!progress.DrawerOpen)
            {
                if (progress.Key && SpriteContains(DrawerKey, keyArt, p)) keySelected = true;
                else if (DrawerLock.Contains(p) && keySelected)
                {
                    progress.DrawerOpen = true;
                    keyStarted = Time.unscaledTime;
                    keySelected = false;
                    PlaySound(drawerSound);
                }
                return;
            }
            if (!progress.PhotosMoved && SpriteContains(PhotoPile, photosArt, p))
            {
                movingPhotos = true;
                photoGrab = p;
            }
            else if (progress.PhotosMoved && !progress.Film && SpriteContains(FilmBox, filmArt, p))
            {
                progress.Film = true;
                ShowNotice("Взяла фотобумагу");
            }
        }

        private void MovePhotos(Vector2 p, bool held)
        {
            photoOffset = Mathf.Clamp(p.x - photoGrab.x, -390, 390);
            if (Mathf.Abs(photoOffset) >= 140)
            {
                progress.PhotosMoved = true;
                progress.PhotoDirection = photoDirection = Mathf.Sign(photoOffset);
                photoOffset = photoDirection * 390;
                movingPhotos = false;
            }
            else if (!held)
            {
                movingPhotos = false;
                photoOffset = 0;
            }
        }

        private void DrawCinemaTicket(Rect area)
        {
            ticketNumber ??= MakeStyle(83, FontStyle.Bold, TextAnchor.MiddleCenter);
            Rect ticket = FittedSprite(area, ticketArt);
            DrawSceneSprite(ticket, ticketArt);
            Rect print = ResizeAtCenter(ticket, .68f, .52f);
            Text(new Rect(print.x, print.y, print.width, print.height * .34f), "КИНОТЕАТР   •   БИЛЕТ", button, StoryPaper.Rust);
            Text(new Rect(print.x, print.y + print.height * .34f, print.width, print.height * .66f), "№ 317", ticketNumber, StoryPaper.Ink);
        }

        private void DrawMemory()
        {
            Vector2 p = Pointer();
            dialNumber ??= MakeStyle(46, FontStyle.Bold, TextAnchor.MiddleCenter);
            GUI.DrawTexture(Stage, roomBackground, ScaleMode.StretchToFill);
            Fill(Stage, new Color(0.13f, 0.08f, 0.04f, 0.72f));
            switch (view)
            {
                case View.Palette:
                    DrawSceneSprite(new Rect(480, 128, 640, 578), paletteArt);
                    DrawButton(Remember, progress.LenaHint ? "Вспомнить, как Лена убрала камеру" : "Вспомнить первое свидание");
                    break;
                case View.Ticket:
                    DrawCinemaTicket(new Rect(360, 165, 880, 524));
                    break;
                case View.Snapshot:
                    GUI.DrawTexture(Stage, sisters);
                    if (cameraInPocket)
                    {
                        Fill(Stage, new Color(0.13f, 0.08f, 0.04f, 0.48f));
                        float progressTime = Mathf.SmoothStep(0, 1, (Time.unscaledTime - pocketStarted) / 0.72f);
                        Rect camera = Pocket;
                        camera.y = Mathf.Lerp(Pocket.y, 244, progressTime);
                        DrawPocket(camera);
                    }
                    DrawSceneSprite(TicketOnTable, ticketArt, !HasDialogue && SpriteContains(TicketOnTable, ticketArt, p));
                    if (!HasDialogue) DrawQuest("У зеркала", new[] { progress.Ticket ? "Рассмотреть билет ещё раз" : "Возьми билет со столика" });
                    Fill(Stage, new Color(1, 0.96f, 0.85f, Mathf.Clamp01(1 - (Time.unscaledTime - snapshotStarted) * 2.8f)));
                    break;
                case View.Case:
                    DrawCase(p);
                    if (progress.LenaHint) DrawDeskButton(ReplayFromPocket, "Вспомнить съёмку", p);
                    break;
                case View.Doll: DrawDoll(p); break;
                case View.Dresser: DrawDrawer(p); break;
            }
            if (!HasDialogue) DrawButton(CabinetBack, view == View.Ticket ? "К зеркалу" : "В комнату");
        }

        private float PocketEdge
        {
            get
            {
                Rect frame = FittedSprite(OpenCase, caseOpenArt);
                return frame.y + frame.height * .33f;
            }
        }

        private void DrawPocket(Rect camera)
        {
            DrawSceneSprite(OpenCase, caseOpenArt);
            if (view == View.Case && progress.Camera) return;
            DrawSceneSprite(camera, cameraArt, view == View.Case && Pointer().y < PocketEdge && SpriteContains(camera, cameraArt, Pointer()));
            // Both directions use the same pocket edge in the lid.
            Rect suitcase = FittedSprite(OpenCase, caseOpenArt);
            Rect flap = new Rect(.20f, .49f, .60f, .18f);
            Rect target = new Rect(suitcase.x + flap.x * suitcase.width, suitcase.y + (1 - flap.yMax) * suitcase.height,
                flap.width * suitcase.width, flap.height * suitcase.height);
            GUI.DrawTextureWithTexCoords(target, caseOpenArt, flap);
        }

        private void DrawCase(Vector2 p)
        {
            if (progress.CaseOpen)
            {
                DrawPocket(RisingCamera);
                DrawQuest("Чемодан", new[] { progress.Camera ? "Камера у меня" : "Возьми Polaroid из чемодана" });
                return;
            }
            DrawSceneSprite(new Rect(360, 65, 880, 680), caseClosedArt);

            for (int i = 0; i < 3; i++)
            {
                Rect rect = Wheel(i);
                if (progress.LenaHint && rect.Contains(p)) Fill(rect, new Color(1,.82f,.42f,.32f));
                Text(rect, progress.Wheels[i].ToString(), dialNumber, Ink);
                Text(new Rect(rect.x, rect.y, rect.width, 32), "+", button, Ink);
                Text(new Rect(rect.x, rect.yMax - 34, rect.width, 32), "−", button, Ink);
            }
            if (progress.LenaHint) DrawButton(Unlock, "Открыть");
            DrawQuest("Кодовый замок", new[] { progress.LenaHint ? "Выставь номер билета" : "Лена знала код. Взгляни на палетку." });
        }

        private static Rect RestingShell(int i)
        {
            float height = 345 - 22 * i;
            float x = i < 3 ? 32 + 215 * i : 1040 + 190 * (i - 3);
            return new Rect(x, 708 - height, height * 0.62f, height);
        }

        private Texture2D DollFace(int i) => Art("Doll" + i);

        private void DrawShell(int i, Rect shell, float lift, bool top)
        {
            Rect body = FittedSprite(shell, DollFace(i));
            Texture2D half = Art((top ? "Lid" : "Cup") + i);
            float h = body.width * half.height / half.width;
            float y = top ? Mathf.Max(25,body.y - lift - body.height * .11f) : body.yMax - h;
            var target = new Rect(body.x,y,body.width,h);
            var matrix = TurnDrawingAt(target.center,top ? -Mathf.Min(11, lift*.21f) : 0);
            DrawSceneSprite(target, half);
            GUI.matrix = matrix;
        }

        private void DrawDoll(Vector2 p)
        {
            int step = progress.DollStep;
            bool last = step == DollCount;
            float t = OpenFraction;
            DrawQuest("Матрёшка", new[] { progress.Key ? "Ключ у меня" : last ? "Забери ключ" : "Раскрой матрёшку" });
            for (int i = 0; i < step - 1; i++)
            {
                Rect shell = RestingShell(i);
                DrawShell(i, shell, 42, true);
                DrawShell(i, shell, 0, false);
            }

            Rect outer = default;
            if (step > 0)
            {
                Rect start = DollAt(step - 1);
                Rect end = RestingShell(step - 1);
                float slide = last ? 0 : Mathf.SmoothStep(0, 1, (t - 0.48f) / 0.52f);
                outer = new Rect(Vector2.Lerp(start.position, end.position, slide), Vector2.Lerp(start.size, end.size, slide));
                float lift = Mathf.Lerp(Mathf.Min(186, start.y - 20 - start.height * .11f), 42, slide);
                DrawShell(step - 1, outer, Mathf.SmoothStep(0, lift, t / 0.45f), true);
            }
            if (!last)
            {
                Rect current = DollArea;
                if (step > 0)
                {
                    current.y -= 90 * Mathf.Sin(Mathf.PI * t);
                    current = ResizeAtCenter(current, Mathf.Lerp(0.83f, 1, t), Mathf.Lerp(0.83f, 1, t));
                }
                DrawSceneSprite(current, DollFace(step), t >= 1 && SpriteContains(current, DollFace(step), p));
            }
            else if (!progress.Key)
            {
                Rect key = KeyOnDesk;
                key.y += (1 - Mathf.SmoothStep(0, 1, (t - 0.25f) / 0.75f)) * 144;
                DrawSceneSprite(key, keyArt, t >= 1 && SpriteContains(key, keyArt, p));
            }
            if (step > 0) DrawShell(step - 1, outer, 0, false);
        }

        private void DrawDrawer(Vector2 p)
        {
            if (KeyTime < 1)
            {
                DrawSceneSprite(new Rect(158, 196, 1284, 436), dresserArt);
                Vector2 hole = new Vector2(796, 456);
                float approach = Mathf.SmoothStep(0, 1, KeyTime / .5f);
                float push = Mathf.SmoothStep(0, 1, (KeyTime - .5f) / .22f);
                Rect key = DrawerKey;
                key.position = Vector2.Lerp(key.position, hole - new Vector2(key.width - 9, key.height / 2), approach);
                key.x += push * 115;
                Matrix4x4 old = TurnDrawingAt(hole, -72 * Mathf.SmoothStep(0, 1, (KeyTime - .72f) / .28f));
                GUI.BeginGroup(new Rect(0, 0, Mathf.Lerp(Width, hole.x, approach), Height));
                DrawSceneSprite(key, keyArt);
                GUI.EndGroup();
                GUI.matrix = old;
                return;
            }
            if (!progress.DrawerOpen)
            {
                DrawSceneSprite(new Rect(158, 196, 1284, 436), dresserArt);
                if (progress.Key)
                    DrawSceneSprite(DrawerKey, keyArt, keySelected || SpriteContains(DrawerKey, keyArt, p));

                DrawQuest("Верхний ящик", new[] { !progress.Key ? "Заперто. Нужен ключ." : keySelected ? "Нажми на замочную скважину" : "Выбери ключ" });
                return;
            }
            GUI.DrawTexture(Stage, drawerInside);
            if (!progress.Film && (movingPhotos || progress.PhotosMoved)) DrawSceneSprite(FilmBox, filmArt, progress.PhotosMoved && SpriteContains(FilmBox, filmArt, p));
            Rect pile = PhotoPile;
            pile.x += progress.PhotosMoved && photoOffset == 0 ? photoDirection * 390 : photoOffset;
            DrawSceneSprite(pile, photosArt, !progress.PhotosMoved && SpriteContains(pile, photosArt, p));
            DrawQuest("Старые снимки", new[] { progress.Film ? "Фотобумага у меня" : progress.PhotosMoved ? "Забери фотобумагу" : "Сдвинь стопку в сторону" });
        }
    }
}
