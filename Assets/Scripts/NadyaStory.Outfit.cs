using UnityEngine;

namespace SNimiYaDoma
{
    public sealed partial class NadyaStory
    {
        [System.Serializable]
        private sealed class DateOutfit
        {
            public int Top = -1, Bottom = -1, Pin = -1, Place = -1;
            public bool Fastened;
            public bool Ready => Top >= 0 && Bottom >= 0 && Pin >= 0 && Place >= 0 && Fastened;
        }

        private readonly DateOutfit outfit = new DateOutfit();
        private Texture2D outfitArt;
        private Texture2D dateLooks;
        private AudioSource phoneBell;
        private GUIStyle outfitHand;
        private bool closingPin;
        private static readonly Rect MirrorPane = new Rect(158, 102, 440, 704);
        private static readonly Rect Ensemble = new Rect(187, 124, 382, 652);
        private static readonly Rect OutfitDone = new Rect(1190, 738, 272, 64);
        private static readonly Rect PinStart = new Rect(764, 741, 62, 62);
        private static readonly Rect PinEnd = new Rect(1062, 741, 62, 62);
        private static readonly string[] WardrobeNames = {
            "Блузка с вышивкой", "Мягкий кардиган", "Тельняшка",
            "Джинсовая юбка", "Голубые джинсы", "Юбка в цветочек",
            "Ромашка", "Ласточка", "Вишенки"
        };
        // Tight rectangles on the original 1254 px illustration, measured from the top left.
        private static readonly Rect[] Garments = {
            new Rect(43,27,370,366), new Rect(440,26,372,368), new Rect(841,31,386,360),
            new Rect(30,409,390,453), new Rect(509,405,227,458), new Rect(818,406,411,457),
            new Rect(60,879,310,347), new Rect(410,890,398,332), new Rect(838,892,350,326)
        };
        private static Rect WardrobeSlot(int i) => new Rect(736 + 251 * (i % 3), 157 + 186 * (i / 3), 229, 174);
        private static Rect PinSite(Rect area, int place) =>
            MapZone(area, new Rect(.325f + .12f * place, place == 1 ? .275f : .245f, .11f, .064f));

        private void ClickOutfit(Vector2 p)
        {
            for (int i = 0; i < Garments.Length; i++)
            {
                if (!WardrobeSlot(i).Contains(p)) continue;
                if (i == outfit.Top || i == outfit.Bottom || i == outfit.Pin) return;
                if (i < 3) outfit.Top = i;
                else if (i < 6) outfit.Bottom = i;
                else outfit.Pin = i;
                if (i < 3 || i >= 6)
                {
                    outfit.Place = -1;
                    outfit.Fastened = closingPin = false;
                }
                PlaySound(paperSound);
                return;
            }
            if (outfit.Top < 0 || outfit.Bottom < 0 || outfit.Pin < 0) return;
            for (int i = 0; i < 3; i++)
            {
                if (!PinSite(Ensemble, i).Contains(p)) continue;
                outfit.Place = i;
                outfit.Fastened = closingPin = false;
                return;
            }
            if (outfit.Place < 0) return;
            if (!outfit.Fastened)
            {
                if (PinStart.Contains(p)) closingPin = true;
                if (closingPin && PinEnd.Contains(p))
                {
                    outfit.Fastened = true;
                    closingPin = false;
                    PlaySound(makeupTap);
                }
                return;
            }
            if (!OutfitDone.Contains(p)) return;
            progress.Outfit = outfit;
            Say(BeginPhone,
                new DialogueLine("Надя", "Лен, а брошку можно до завтра?"),
                new DialogueLine("Лена", OutfitReaction(outfit.Top, outfit.Bottom, outfit.Pin)));
        }

        private static string OutfitReaction(int top, int bottom, int pin)
        {
            if (pin == 8 && top == 0) return "Забирай! Смотри, на блузке вишенки и на брошке тоже. Целый сад!";
            if (pin == 7 && top == 2) return "Конечно. Тельняшка, ласточка… Тебе бы сейчас на теплоход, а не в кино!";
            if (pin == 6 && bottom == 5) return "Оставь себе. Бабушка обрадуется, когда увидит свою ромашку в таком букете.";
            if (pin == 6) return "Конечно. Помнишь, как мы в детстве спорили, чья очередь носить бабушкину ромашку?";
            if (top == 1) return "Бери! Только кардиган у реки застегни. Я вчера там так замёрзла!";
            if (bottom == 4) return "Носи на здоровье! Хорошо, что ты в джинсах. Вдруг вы опять весь город пешком обойдёте?";
            return pin == 7 ? "Бери. Я эту ласточку полгода в шкатулке держала. На тебе она мне больше нравится."
                : "Да хоть насовсем! С такими вишенками я тебя и в полном кинозале узнаю.";
        }

        private static readonly string[] Replies = {
            "Я уже выхожу. Встретимся у кинотеатра?",
            "Я немного волнуюсь, если честно.",
            "А давай сначала прогуляемся у реки?"
        };
        private static readonly string[] Responses = {
            "У афиши. Я тут с таким огромным букетом, что ты меня точно узнаешь.",
            "Я тоже. Я уже два раза набрал твой номер и положил трубку.",
            "Давай! Подожду тебя у моста. До сеанса ещё целый час."
        };
        private static string DateCaption()
        {
            switch (progress.DateAnswer)
            {
                case 0: return "Из-за букета я сначала даже не увидела Артёма.";
                case 1: return "Оказалось, мы оба боялись этого звонка.";
                case 2: return "Мы так заболтались у реки, что едва успели в кино.";
                default: return "Лена тогда проводила меня до остановки.";
            }
        }

        private static Rect ReplyArea(int i) => new Rect(759, 375 + i * 92, 672, 73);

        private void BeginPhone()
        {
            makeupStep = MakeupStep.Phone;
            if (sounds == null) return;
            phoneBell = gameObject.AddComponent<AudioSource>();
            phoneBell.playOnAwake = false;
            phoneBell.volume = sounds.volume * .55f;
            phoneBell.clip = Resources.Load<AudioClip>("Foley/Phone");
            if (phoneBell.clip != null) phoneBell.Play();
        }

        private void AnswerPhone(Vector2 point)
        {
            if (HasDialogue) return;
            for (int i = 0; i < Replies.Length; i++)
            {
                if (!ReplyArea(i).Contains(point)) continue;
                if (phoneBell != null) phoneBell.Stop();
                progress.DateAnswer = i;
                Say(TakeMakeupPhoto, new DialogueLine("Надя", Replies[i]),
                    new DialogueLine("Артём", Responses[i]),
                    new DialogueLine("Лена", i == 1 ? "Ну вот, вы оба волновались! Улыбнись, я тебя такой запомнить хочу."
                        : i == 2 ? "До моста успеешь. Дай я тебя на память щёлкну!"
                        : "Погоди, пока ты за букетом не спряталась, я тебя сфотографирую!"));
                return;
            }
        }

        private void DrawPhone(Vector2 p)
        {
            DrawQuestPaper(new Rect(703, 79, 799, 746));
            Text(new Rect(745, 153, 708, 58), "Звонит Артём", outfitHand, DeskAccent);
            Text(new Rect(752, 234, 689, 98), "«Надь, привет! Это я. Ты уже готова?»", button, DeskInk);
            if (!HasDialogue)
                for (int i = 0; i < Replies.Length; i++)
                    DrawDeskButton(ReplyArea(i), Replies[i], p);
        }

        private void DrawGarment(Rect box, int i)
        {
            if (i < 0) return;
            if (i >= 6)
            {
                DrawSceneSprite(box, Art("Brooch" + (i - 6)));
                return;
            }
            if (outfitArt == null) outfitArt = Resources.Load<Texture2D>("DateOutfit");
            if (outfitArt == null) return;
            Rect src = Garments[i];
            float scale = Mathf.Min(box.width / src.width, box.height / src.height);
            Vector2 size = src.size * scale;
            GUI.DrawTextureWithTexCoords(new Rect(box.center - size / 2, size), outfitArt,
                new Rect(src.x / 1254, 1 - src.yMax / 1254, src.width / 1254, src.height / 1254));
        }

        private void DrawEnsemble(Rect area, DateOutfit set)
        {
            if (dateLooks == null) dateLooks = Resources.Load<Texture2D>("DateLooks");
            int top = Mathf.Max(0, set.Top);
            int bottom = set.Bottom < 0 ? 1 : set.Bottom - 3;
            // Each sprite has the same head, waist and floor anchors. Only change the chosen layer.
            float Center(int i) => i == 0 ? 389 : i == 1 ? 893 : 1406;
            float scale = Mathf.Min(area.height / 887, area.width / 360);
            Rect figure = area;
            float waist = area.y + 350 * scale;
            void Layer(int index, float start, float end, float y)
            {
                var uv = new Rect((Center(index)-180)/1774, 1-end/887, 360f/1774, (end-start)/887);
                GUI.DrawTextureWithTexCoords(new Rect(area.center.x-180*scale,y,360*scale,(end-start)*scale),dateLooks,uv);
            }
            Layer(bottom,350,887,waist);
            Layer(top,0,352,area.y);
            if (set.Place >= 0)
            {
                Rect pin = PinSite(figure, set.Place);
                DrawGarment(ResizeAtCenter(pin, .74f, .74f), set.Pin);
            }
        }

        private void DrawOutfit(Vector2 p)
        {
            DrawWorkspaceBackground(roomBackground);
            Fill(Stage, new Color(.13f,.08f,.06f,.65f));
            Rect rim = new Rect(78, 30, 610, 840);
            GUI.DrawTextureWithTexCoords(MirrorPane, roomBackground, new Rect(.79f, .06f, -.31f, .88f));
            Fill(MirrorPane, new Color(.86f,.86f,.74f,.57f));
            Ellipse(new Rect(263,738,230,39), new Color(.18f,.12f,.09f,.32f));
            GUI.DrawTexture(rim, Art("MirrorRim"));
            DrawQuestPaper(new Rect(703, 79, 799, 746));
            if (outfitHand == null)
            {
                outfitHand = MakeStyle(32, FontStyle.Normal, TextAnchor.MiddleCenter);
                if (writingFont != null) outfitHand.font = writingFont;
            }
            DrawEnsemble(Ensemble, outfit);
            if (makeupStep == MakeupStep.Phone) return;
            string hint = outfit.Top < 0 ? "Лена: Давай выберем верх. Что тебе нравится?"
                : outfit.Bottom < 0 ? "Надя: Юбка или джинсы? Мы идём к реке."
                : outfit.Pin < 0 ? "Лена: Выбери брошку. Ромашка от бабушки."
                : outfit.Place < 0 ? "Лена: Куда приколем? Нажми на плюс."
                : !outfit.Fastened ? "Лена: Потяни золотую бусинку вправо до замочка."
                : "Надя: Вот так мне нравится!";
            Text(new Rect(746, 100, 713, 48), hint, outfitHand, DeskInk);
            for (int i = 0; i < 9; i++)
            {
                Rect slot = WardrobeSlot(i);
                bool chosen = i == outfit.Top || i == outfit.Bottom || i == outfit.Pin;
                Fill(slot, chosen ? new Color(.78f,.81f,.68f) : Cream);
                if (chosen || slot.Contains(p)) Border(slot, chosen ? DeskAccent : DeskPaperShade, 3);
                DrawGarment(new Rect(slot.x + 12, slot.y + 7, slot.width - 24, 126), i);
                Text(new Rect(slot.x + 7, slot.y + 130, slot.width - 14, 38), WardrobeNames[i], button, DeskInk);
            }
            if (outfit.Top >= 0 && outfit.Bottom >= 0 && outfit.Pin >= 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    var site = PinSite(Ensemble, i);
                    if (site.Contains(p) || outfit.Place < 0)
                    {
                        Ellipse(site, new Color(1,.96f,.82f,.75f));
                        if (site.Contains(p)) DrawGarment(site, outfit.Pin);
                        else Text(site, "+", button, DeskAccent);
                    }
                }
            }
            if (outfit.Place >= 0 && !outfit.Fastened)
            {
                Text(new Rect(725, 698, 440, 42), closingPin ? "Отпусти у замочка" : "Зажми бусинку и веди вправо", button, DeskInk);
                float pinX = closingPin ? Mathf.Clamp(p.x, PinStart.center.x, PinEnd.center.x) : PinStart.center.x;
                Fill(new Rect(793, 767, 300, 10), new Color(.53f,.31f,.10f));
                Fill(new Rect(793, 768, 300, 3), Honey);
                Ellipse(PinStart, DeskInk);
                Ellipse(ResizeAtCenter(PinStart,.7f,.7f), DeskPaper);
                for (int i = 0; i < 3; i++)
                    Text(new Rect(855 + 60 * i, 729, 56, 35), "→", button, DeskInk);
                Ellipse(PinEnd, DeskInk);
                Ellipse(ResizeAtCenter(PinEnd,.78f,.78f), Honey);
                Fill(new Rect(1077,765,31,14), DeskInk);
                Rect bead = new Rect(pinX - 23, 749, 46, 46);
                Ellipse(bead, new Color(.49f,.23f,.06f));
                Ellipse(ResizeAtCenter(bead,.85f,.85f), new Color(.99f,.64f,.16f));
                Ellipse(new Rect(pinX - 12, 757, 14, 11), Cream);
            }
            else
                Text(new Rect(726,738,456,64), outfit.Ready ? "Брошка застёгнута" : "Нажми на вещь для примерки", button, DeskInk);
            DrawDeskButton(OutfitDone, "Я готова", p, outfit.Ready);
        }
    }
}
