using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace VseNaSvoihMestah
{
    [DisallowMultipleComponent]
    public sealed partial class NadyaStory : MonoBehaviour
    {
        private enum Location { Bedroom, Kitchen }
        private enum View { Side, Letter, Preparation, Grating, Frying, Meal, Peeling, Writing, Palette, Snapshot, Ticket, Case, Doll, Dresser, Makeup, DemoEnd, Onion, GrandmaFrying, Prologue, Window }
        private enum Spot { Letter, Drawer, Buffet, Cupboard, Fridge, Stool, Table, Stove, PanStorage, StoveControl, Palette, Case, Doll, Dresser, Window }
        private enum Item { Bowl, Grater, Potato, Onion, Egg, Flour, Salt, Potato2, Potato3, Peeler, Spoon, Oil }
        private enum IngredientState { Raw, Washed, OnBoard, Peeled, Grated, Added }

        [Serializable]
        private struct DialogueLine
        {
            public string Speaker;
            public string Text;
            public DialogueLine(string speaker, string text)
            {
                Speaker = speaker;
                Text = text;
            }
        }

        [Serializable]
        private struct Hotspot
        {
            public Spot Id;
            public Rect Area;
        }

        [Serializable]
        private struct SpriteFrame
        {
            public Texture2D Texture;
            public Rect Uv;
        }

        [Header("Scene")]
        [SerializeField] private Location location;
        [SerializeField] private Texture2D roomBackground;
        [SerializeField] private Texture2D adultNadya;
        [SerializeField] private Texture2D youngNadya;
        [SerializeField] private Texture2D grandmother;
        [SerializeField] private Texture2D letterSprite;
        [SerializeField] private Texture2D letterInHands;
        [SerializeField] private Texture2D preparationBackground;
        [SerializeField] private Texture2D mealIllustration;
        [SerializeField] private Font interfaceFont;
        [Header("Workspace art, indexed potato, onion, egg, flour, salt")]
        [SerializeField] private Texture2D[] rawIngredientArt;
        [Header("Kitchen upgrade")]
        [SerializeField] private Texture2D questPanel;
        [SerializeField] private Texture2D childBack;
        [SerializeField] private Texture2D coverCloth;
        [SerializeField] private Texture2D coverJar;
        [SerializeField] private Texture2D peelerArt;
        [SerializeField] private Texture2D bowlTop;
        [SerializeField] private Texture2D bowlGrated;
        [SerializeField] private Texture2D bowlMixed;
        [SerializeField] private Texture2D eggShell;
        [SerializeField] private Texture2D crackedEgg;
        [SerializeField] private Texture2D gratingBackground;
        [SerializeField] private Texture2D gratingHand;
        [SerializeField] private Texture2D stoveTop;
        [SerializeField] private Texture2D oilArt;
        [SerializeField] private Texture2D rawPancake;
        [SerializeField] private Texture2D friedPancake;
        [SerializeField] private Texture2D sourCream;
        [SerializeField] private Texture2D plateArt;
        [SerializeField] private Texture2D stovePot;
        [SerializeField] private Texture2D panSide;
        [SerializeField] private Texture2D spoonArt;
        [SerializeField] private Texture2D turnerArt;
        [SerializeField] private Texture2D washedPotatoArt;
        [SerializeField] private Texture2D peeledPotatoArt;
        [SerializeField] private Texture2D peeledOnionArt;
        [SerializeField] private Texture2D stoolArt;
        [SerializeField] private Texture2D bowlArt;
        [SerializeField] private Texture2D graterArt;
        [Header("Open kitchen storage")]
        [SerializeField] private Texture2D buffetBackground;
        [SerializeField] private Texture2D lowerDrawerBackground;
        [SerializeField] private Texture2D fridgeBackground;
        [SerializeField] private Texture2D upperCabinetBackground;
        [SerializeField] private SpriteFrame[] spriteFrames;
        [Header("Interaction")]
        [SerializeField] private float walkSpeed = 295f;
        [SerializeField] private float interactionDistance = 150f;
        [SerializeField] private float fadeDuration = 0.44f;
        [SerializeField] private Hotspot[] hotspots;
        [SerializeField] private Vector2 parkedStool = new Vector2(604, 785);
        [SerializeField] private Vector2 movedStool = new Vector2(816, 785);
        [Header("Optional audio")]
        [SerializeField] private AudioClip paperSound;
        [SerializeField] private AudioClip drawerSound;
        [SerializeField] private AudioClip fryingSound;

        private const float Width = 1600;
        private const float Height = 900;
        private const float FloorY = 783;
        private const string BedroomScene = "NadyaRoom";
        private const string KitchenScene = "GrandmaKitchen";

        private static Progress progress = new Progress();
        private View view;
        private float playerX;
        private bool facingLeft;
        private bool moving;
        private float fade = 1;
        private bool transitioning = true;
        private string notice;
        private float noticeUntil;
        private DialogueLine[] dialogue;
        private int dialogueIndex;
        private Action afterDialogue;
        private AudioSource sounds;

        private readonly System.Collections.Generic.Dictionary<string, Texture2D> sceneArt = new System.Collections.Generic.Dictionary<string, Texture2D>();
        private Texture2D Art(string name)
        {
            if (!sceneArt.TryGetValue(name, out var texture))
                sceneArt[name] = texture = Resources.Load<Texture2D>("Story/" + name);
            return texture;
        }

        private void BeginBirthday()
        {
            view = View.Prologue;
            Say(() => ChangeMemory(() => view = View.Side),
                new DialogueLine("Лена", "Надюш, давай сфотографируемся все вместе, пока бабушка не задула свечи!"),
                new DialogueLine("Мама", "Надя, сходишь за фотоаппаратом? Он где-то в твоей комнате. И фотобумагу захвати."),
                new DialogueLine("Надя", "Хорошо, сейчас схожу. Только дождитесь меня!"));
        }

        private bool IsBedroom => location == Location.Bedroom;
        private bool HasDialogue => dialogue != null && dialogueIndex >= 0 && dialogueIndex < dialogue.Length;
        private bool SideControls => page == Page.Closed && view == View.Side && !HasDialogue && !transitioning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetMemory()
        {
            progress = new Progress();
            AdmissionStory.Completed = false;
            AdmissionStory.ChosenArgument = 0;
            AdmissionStory.PickedWork = 2;
        }

        private void Awake()
        {
            var shotek = Resources.Load<Font>("Shotek");
            if (shotek == null && System.Array.IndexOf(Font.GetOSInstalledFontNames(), "Shotek") >= 0)
                shotek = Font.CreateDynamicFontFromOSFont("Shotek", 24);
            if (shotek != null && shotek.HasCharacter('Я')) interfaceFont = shotek;

            playerX = IsBedroom && progress.GrandmaHint ? 980 : 335;
            if (Camera.main == null && GetComponentInChildren<Camera>() == null)
            {
                var stageCamera = new GameObject("Story Camera").AddComponent<Camera>();
                stageCamera.transform.SetParent(transform, false);
                stageCamera.clearFlags = CameraClearFlags.SolidColor;
                stageCamera.backgroundColor = new Color(0.10f, 0.07f, 0.05f);
                stageCamera.cullingMask = 0;
                stageCamera.orthographic = true;
                stageCamera.gameObject.AddComponent<AudioListener>();
            }

            sounds = gameObject.AddComponent<AudioSource>();
            sounds.playOnAwake = false;
            StoryMusic.SetScene(!IsBedroom);
            LoadFoley();
            if (IsBedroom)
            {
                LoadWalkFrames();
                if (instantCameraArt == null) instantCameraArt = Resources.Load<Texture2D>("InstantCamera");
                if (pocketArt == null) pocketArt = Resources.Load<Texture2D>("Pocket");
                if (filmTinArt == null) filmTinArt = Resources.Load<Texture2D>("FilmTin");
            }
        }

        private IEnumerator Start()
        {
            atTitle = IsBedroom && !progress.GrandmaHint && !progress.LenaHint && !AdmissionStory.Completed;
            if (atTitle) page = Page.Home;
            if (IsBedroom && AdmissionStory.Completed) view = View.DemoEnd;
            yield return FadeTo(0);
            transitioning = false;
            if (!IsBedroom)
            {
                Say(() => kitchenIntroComplete = true,
                    new DialogueLine("Бабушка", "Сегодня ты сама замесишь драники. Собери всё на столе, а я подскажу, где искать."),
                    new DialogueLine("Надя", "А если опять развалятся?"),
                    new DialogueLine("Бабушка", "Тогда первую порцию съедим сами. Начни с картошки. Картошка и лук в нижнем ящике."));
            }
        }

        private void Update()
        {
            if (!moving)
            {
                walkStarted = Time.unscaledTimeAsDouble;
                walkFrame = 0;
            }
            moving = false;
            if (transitioning)
                return;

            if (HandlePages(Pointer(), ClickPressed(), EscapePressed(), ConfirmPressed())) return;
            if (HasDialogue)
            {
                if (ConfirmPressed() || (ClickPressed() && ContinueArea.Contains(Pointer())))
                    ContinueDialogue();
                return;
            }

            if (BackPressed() && (openCabinet.HasValue || IsBedroom || view == View.Onion || view == View.Window))
            {
                if (openCabinet.HasValue)
                    CloseStorage();
                else if (view == View.Onion) LeaveOnion();
                else if (view == View.Window) view = View.Side;
                else if (view == View.Makeup && referencePreview)
                    referencePreview = false;
                else if (IsBedroom && view != View.Side && view != View.Makeup && view != View.DemoEnd)
                    CloseMemory();
                return;
            }

            if (openCabinet.HasValue)
            {
                if (ClickPressed() && !KitchenQuestArea.Contains(Pointer()))
                    HandleCabinetClick(Pointer());
                return;
            }

            Vector2 pointer = Pointer();
            if (movingPhotos)
            {
                MovePhotos(pointer, MouseHeld());
                return;
            }
            switch (view)
            {
                case View.Makeup:
                    UpdateMakeup(pointer);
                    break;
                case View.DemoEnd:
                    if (ClickPressed() && ExitPhoto.Contains(pointer))
                    {
                        ResetMemory();
                        SwitchScene(BedroomScene);
                    }
                    break;
                case View.Window:
                    if (ClickPressed() && CabinetBack.Contains(pointer)) view = View.Side;
                    break;
                case View.GrandmaFrying:
                    AdvanceGrandma(Time.unscaledDeltaTime);
                    break;
                case View.Onion:
                    UpdateOnion(pointer);
                    break;
                case View.Peeling:
                    UpdatePeeling(pointer);
                    break;
                case View.Side:
                    UpdateSide(pointer);
                    break;
                case View.Preparation:
                    UpdatePreparation(pointer);
                    break;
                case View.Grating:
                    UpdateGrating(pointer);
                    break;
                case View.Frying:
                    UpdateFrying(pointer);
                    break;
                case View.Writing:
                case View.Meal:
                    break;
                default:
                    if (ClickPressed()) ClickMemory(pointer);
                    break;
            }
        }

        private void UpdateSide(Vector2 pointer)
        {
            if (!IsBedroom && kitchenPhase == KitchenPhase.PlacePan)
            {
                panMove = Mathf.MoveTowards(panMove, 1, Time.unscaledDeltaTime / 1.35f);
                if (panMove >= 1)
                {
                    kitchenPhase = KitchenPhase.LightStove;
                    ShowNotice("Бабушка: Сковорода на месте. Встань на табурет у плиты.");
                }
                return;
            }
            if (!SideControls || (!IsBedroom && UpdateStool(pointer)))
                return;

            int direction = standingOnStool ? 0 : MovementDirection();
            moving = direction != 0;
            if (moving)
            {
                float oldX = playerX;
                facingLeft = direction < 0;
                playerX = Mathf.Clamp(playerX + direction * walkSpeed * Time.unscaledDeltaTime, 78, Width - 78);
                Footstep(playerX - oldX, Time.unscaledTimeAsDouble - walkStarted);
            }

            if (ClickPressed() && TryHotspot(pointer, out Hotspot spot))
                Interact(spot);
        }

        private bool TryHotspot(Vector2 pointer, out Hotspot result)
        {
            result = default;
            if (!IsBedroom && KitchenQuestArea.Contains(pointer))
                return false;
            if (!IsBedroom && WindowArea.Contains(pointer))
            {
                result = new Hotspot { Id = Spot.Window, Area = WindowArea };
                return true;
            }
            if (!IsBedroom && FindFixture(pointer, null, out Fixture f))
            {
                result = new Hotspot { Id = f.Id, Area = f.Area };
                return true;
            }
            if (hotspots != null)
            {
                foreach (Hotspot spot in hotspots)
                {
                    if (Contents.ContainsKey(spot.Id) || (spot.Id == Spot.Doll && !progress.GrandmaHint))
                        continue;
                    if (spot.Id == Spot.Table && kitchenPhase != KitchenPhase.Search)
                        continue;
                    if (spot.Id == Spot.Stool || !HotspotArea(spot).Contains(pointer))
                        continue;
                    if ((spot.Id == Spot.Stove || spot.Id == Spot.PanStorage || spot.Id == Spot.StoveControl)
                        && !IsStoveHotspotActive(spot.Id))
                        continue;
                    Texture2D texture = SideHotspotTexture(spot.Id);
                    if (texture != null && !SpriteContains(HotspotArea(spot), texture, pointer))
                        continue;
                    result = spot;
                    return true;
                }
            }

            result = default;
            return false;
        }

        private Rect HotspotArea(Hotspot spot)
        {
            return spot.Id == Spot.Stool ? StoolArea(StoolFeet) : spot.Area;
        }

        private void Interact(Hotspot spot)
        {
            Rect target = HotspotArea(spot);
            bool atCabinet = standingOnStool && ((AtTable && spot.Id == Spot.Cupboard)
                || (AtStove && (spot.Id == Spot.Stove || spot.Id == Spot.StoveControl)));
            if (!atCabinet && Mathf.Abs(playerX - target.center.x) > interactionDistance + target.width / 2)
            {
                ShowNotice("Подойди ближе");
                return;
            }

            if (IsBedroom && (spot.Id == Spot.Palette || spot.Id == Spot.Letter))
                VisitMemory(spot.Id);
            else if (IsBedroom)
                OpenMemory(spot.Id);
            else
                InteractKitchen(spot.Id);
        }

        private void Say(Action next, params DialogueLine[] lines)
        {
            dialogue = lines;
            dialogueIndex = 0;
            afterDialogue = next;
            notice = null;
        }

        private void ContinueDialogue()
        {
            dialogueIndex++;
            if (dialogueIndex < dialogue.Length)
                return;
            dialogue = null;
            Action next = afterDialogue;
            afterDialogue = null;
            next?.Invoke();
        }

        private void ShowNotice(string message)
        {
            notice = message;
            noticeUntil = Time.unscaledTime + 3.2f;
        }

        private void PlaySound(AudioClip clip)
        {
            if (clip != null && sounds != null && soundLevel > 0)
                sounds.PlayOneShot(clip);
        }

        private void SwitchScene(string sceneName)
        {
            if (!transitioning)
                StartCoroutine(LoadScene(sceneName));
        }

        private IEnumerator LoadScene(string sceneName)
        {
            transitioning = true;
            StoryMusic.SetScene(sceneName != BedroomScene);
            yield return FadeTo(1);
            yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        }

        private IEnumerator FadeTo(float target, float seconds = -1)
        {
            float from = fade;
            float elapsed = 0;
            float duration = quietMotion ? 0.1f : Mathf.Max(0.01f, seconds < 0 ? fadeDuration : seconds);
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                fade = Mathf.SmoothStep(from, target, elapsed / duration);
                yield return null;
            }
            fade = target;
        }

        private static int MovementDirection()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return 0;
            bool left = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
            bool right = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
#else
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
#endif
            return (right ? 1 : 0) - (left ? 1 : 0);
        }

        private static bool ClickPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }

        private static bool MouseHeld()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
            return Input.GetMouseButton(0);
#endif
        }

        private static bool MouseReleased()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
#else
            return Input.GetMouseButtonUp(0);
#endif
        }

        private static bool BackPressed() => EscapePressed() || ReturnPressed();

        private static bool ReturnPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var keyboard = Keyboard.current;
            return keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
        }

        private static bool ConfirmPressed()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || ReturnPressed());
#else
            return Input.GetKeyDown(KeyCode.Space) || ReturnPressed();
#endif
        }

        private static Vector2 Pointer()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            Vector2 point = Mouse.current?.position.ReadValue() ?? Vector2.zero;
#else
            Vector2 point = Input.mousePosition;
#endif
            float scale = ScreenScale();
            Vector2 origin = ScreenOrigin(scale);
            return new Vector2((point.x - origin.x) / scale, (Screen.height - point.y - origin.y) / scale);
        }
    }
}
