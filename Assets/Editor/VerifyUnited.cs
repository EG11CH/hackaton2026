using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SNimiYaDoma;

public static class VerifyUnited
{
    const BindingFlags Flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic;
    static Type StoryType => typeof(NadyaStory);
    static object Call(NadyaStory story, string name, params object[] args) =>
        StoryType.GetMethod(name, Flags).Invoke(story, args);
    static object Get(NadyaStory story, string name) => StoryType.GetField(name, Flags).GetValue(story);
    static Rect Area(string name) => (Rect)Get(null, name);
    static void Check(bool result, string title)
    {
        if (!result) throw new Exception(title);
        Debug.Log("NADYA PASS " + title);
    }

    static NadyaStory Open(string scene)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity");
        return UnityEngine.Object.FindAnyObjectByType<NadyaStory>();
    }

    static void Click(NadyaStory story, Vector2 point) => Call(story, "HandleMakeupClick", point);
    static void Dialogue(NadyaStory story, int count)
    {
        for (int i = 0; i < count; i++) Call(story, "ContinueDialogue");
    }
    static Rect RectCall(string name, int order) => (Rect)Call(null, name, order);
    static bool Held(NadyaStory story) => (bool)Get(story, "holdingTool");

    static bool OriginalPose(Texture2D pose)
    {
        if (pose == null) return false;
        var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(pose));
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        Debug.Log($"{pose.name} source {width}x{height}, imported {pose.width}x{pose.height}");
        return width == 2560 && height == 1440 && pose.width * 9 == pose.height * 16;
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run the scene checks in batch mode.");
        Check(PlayerSettings.productName == "С ними я дома", "game title");
        foreach(string scene in new[]{"NadyaRoom","GrandmaKitchen",(string)Get(null,"AdmissionScene")})
            Check(Array.Exists(EditorBuildSettings.scenes, entry => entry.enabled && entry.path=="Assets/Scenes/"+scene+".unity"),"build scene "+scene);
        Call(null, "ResetMemory");
        var story = Open("NadyaRoom");
        Rect track = Area("VolumeTrack");
        Check((int)Call(null,"VolumeAt",track.x-24)==0 && (int)Call(null,"VolumeAt",track.xMax+24)==100 &&
              (int)Call(null,"VolumeAt",track.x+.37f*track.width)==37, "volume slider clamps and accepts intermediate values");
        Call(story, "LoadWalkFrames");
        var frames = (Texture2D[])Get(story, "walkFrames");
        Check(frames != null && frames.Length == 4 && Array.TrueForAll(frames,
            OriginalPose), "walk canvases imported");
        for (int i = 0; i <= 4; i++)
        {
            Call(story, "Footstep", i < 2 ? 1f : -1f, i / 10.0);
            Call(story, "Footstep", i < 2 ? 1f : -1f, i / 10.0 + 0.099);
            Check(frames[(int)Get(story, "walkFrame") % frames.Length].name == "Walk0" + (i % 4 * 3)
                && (bool)Get(story, "rightFoot") == (i == 1 || i == 2), "10 fps walk and heel strike " + i);
        }
        Call(story, "Footstep", 0f, 0.5);
        Check(!(bool)Get(story, "moving") && (int)Get(story, "walkFrame") == 0, "idle at room boundary");
        Check(story != null && Get(story, "mirrorIllustration") is Texture2D desk &&
              Mathf.Abs(desk.width / (float)desk.height - 16f / 9) < 0.06f &&
              Get(story, "makeupNadyaArt") is Texture2D face && face.width >= 342 &&
              Get(story, "makeupReferenceArt") is Texture2D references && references.width >= 1026 &&
              Get(story, "makeupToolArt") is Texture2D tools && tools.width >= 640,
              "desk, mirror portrait, separate models and tool atlas imported");
        var glass = (Texture2D)Call(null, "CreateMirrorGlass");
        Check(glass.GetPixel(0, 0).a == 0 &&
            glass.GetPixel(72, 229).a > glass.GetPixel(128, 138).a + 0.07f,
            "mirror glass clips to rounded pane and has a visible reflected streak");
        UnityEngine.Object.DestroyImmediate(glass);
        var tap = (AudioClip)Call(null, "CreateMakeupTap");
        Check(Mathf.Abs(tap.length - 0.065f) < 0.002f && tap.channels == 1, "short quiet application tap clip");
        UnityEngine.Object.DestroyImmediate(tap);
        UnityEngine.Object.DestroyImmediate(glass);
        string makeupSource = System.IO.File.ReadAllText("Assets/Scripts/NadyaStory.Makeup.cs");
        var scaleMatch = System.Text.RegularExpressions.Regex.Match(makeupSource, @"const float fillScale = (\d+)f / (\d+);");
        Check(scaleMatch.Success && makeupSource.Contains("ResizeAtCenter(swatch, fillScale, fillScale)"),
            "reference swatch passes scale factors to centered resize");
        float scale = float.Parse(scaleMatch.Groups[1].Value) / float.Parse(scaleMatch.Groups[2].Value);
        for (int i = 0; i < 3; i++)
        {
            var border = new Rect(958, 225 + 100 * i, 34, 34);
            var center = (Rect)Call(null, "ResizeAtCenter", border, scale, scale);
            Check(Mathf.Approximately(center.width, 29) && Mathf.Approximately(center.height, 29) &&
                border.Contains(center.min) && border.Contains(center.max) && center.center == border.center,
                "reference swatch " + i + " stays inside its 34 pixel frame");
        }
        Call(story,"OpenMemory",Kind("Spot","Palette"));
        Call(story,"ClickMemory",Area("Remember").center);
        Dialogue(story, 7);
        Click(story, RectCall("ReferenceCard", 0).center);
        Dialogue(story, 1);
        Click(story, Area("ReferenceThumbnail").center);
        Check((bool)Get(story, "referencePreview"), "paper portrait opens larger reference");
        Click(story, Area("ExitPhoto").center);

        var pencil = RectCall("CosmeticButton", 5);
        var pencilTip = pencil.center + (Vector2)(Quaternion.Euler(0, 0, -19) * new Vector3(65, -12, 0));
        Check((int)Call(null, "ToolAt", pencilTip) == 5 && (int)Call(null, "ToolAt", new Vector2(740, 670)) == -1,
            "angled pencil and empty space have matching click regions");
        var look = (int[])Get(story, "appliedLook");
        var looks = (int[][])Get(null, "ReferenceLooks");
        var zones = (Rect[])Get(null, "FaceZones");
        Rect mirror = Area("MirrorFace");
        Click(story, RectCall("CosmeticButton", 4).center);
        Check(!Held(story), "foundation before lipstick");
        Click(story, mirror.center);
        Check(!Held(story) && (int)Call(null, "CountApplied", look) == 0, "bare click cannot apply without holding a tool");
        Click(story, RectCall("CosmeticButton", 0).center);
        Check(Held(story), "clicking bottle picks it up");
        Click(story, Area("MirrorFrame").position + new Vector2(30, 35));
        Check((bool)Get(story, "gaveZoneHint") && Held(story) && Get(story, "dialogue") == null,
            "missed click displays a hint without blocking the held tool");
        Click(story, RectCall("CosmeticButton", 0).center);
        Check(!Held(story) && look[0] == -1, "clicking empty slot puts tool down");
        foreach (string name in new[] {"Concealer", "Blush"})
        {
            var mask = (Texture2D)Call(null, "CreateCheekLayer", Kind("Cosmetic", name));
            Check(mask.GetPixelBilinear(.315f, name == "Blush" ? .385f : .455f).a > .4f &&
                mask.GetPixelBilinear(.49f, .43f).a == 0 && mask.GetPixelBilinear(.31f, .525f).a == 0, name + " avoids nose and eyes");
            UnityEngine.Object.DestroyImmediate(mask);
        }
        foreach (int i in new[] {0, 1, 2, 5, 3, 4, 6})
        {
            if (i < 3)
            {
                Click(story, RectCall("CosmeticButton", i + 1).center);
                Check(!Held(story), "base order " + i);
            }
            if (i == 2)
            {
                Click(story, Area("UndoMakeup").center);
                Click(story, RectCall("CosmeticButton", 2).center);
                Check(!Held(story), "undo restores concealer requirement");
                Click(story, RectCall("CosmeticButton", 1).center);
                Click(story, ((Rect)Call(null, "MapZone", mirror, zones[1])).center);
            }
            Click(story, RectCall("CosmeticButton", i).center);
            Check(Held(story) && (int)Get(story, "activeCosmetic") == i, "picked up tool " + i);
            var zone = (Rect)Call(null, "MapZone", mirror, zones[i]);
            Click(story, zone.center);
            Check(!Held(story) && look[i] == 0 && (int)Get(story, "lastAppliedCosmetic") == i &&
                ((float[])Get(story, "revealUntil"))[i] >= (float)Get(story, "lastApplicationTime") + 0.23f,
                "applied with feedback, faded in and returned tool " + i);
        }
        Check((int)Call(null, "CountApplied", look) == 7 &&
              (int)Call(null, "MatchPercent", look, looks[0]) == 100, "100 percent matching");
        Check((bool)Get(story, "gaveProgressAside") && Get(story, "dialogue") == null,
            "Lena reacts to progress without a modal dialogue");
        for (int lipstick = 1; lipstick <= 3; lipstick++)
        {
            Click(story, RectCall("CosmeticButton", 4).center);
            Check(!Held(story) && look[4] == lipstick - 1, "cannot overwrite lipstick");
            Click(story, RectCall("CosmeticButton", 7).center);
            Check(look[4] == -1, "wipe lipstick before changing");
            Click(story, RectCall("CosmeticButton", 4).center);
            Click(story, RectCall("OptionButton", lipstick % 3).center);
            Click(story, ((Rect)Call(null, "MapZone", mirror, zones[4])).center);
            if (lipstick == 2) Check(((string)Get(story, "lenaAside"))?.Contains("помаду") == true, "Lena suggests lipstick");
        }
        Check((int)Get(story, "lipstickRevisions") == 3 && look[4] == 0 &&
            Get(story, "dialogue") == null,
            "Lena reacts to lipstick experimentation without stopping play");
        Click(story, RectCall("CosmeticButton", 6).center);
        Click(story, RectCall("CosmeticButton", 7).center);
        Click(story, RectCall("CosmeticButton", 6).center);
        Click(story, RectCall("OptionButton", 1).center);
        Click(story, ((Rect)Call(null, "MapZone", mirror, zones[6])).center);
        Check((int)Call(null, "MatchPercent", look, looks[0]) == 86, "replacement updates 86 percent");
        Click(story, RectCall("CosmeticButton", 7).center);
        Check((int)Call(null, "CountApplied", look) == 6, "napkin removes active layer");
        Click(story, Area("FinishMakeup").center);
        Check(Get(story, "makeupStep").ToString() == "Apply", "finish gated at six layers");
        Vector2 exposedCard = Area("ReferenceBack").center;
        Check((bool)Call(null, "ReferenceStackContains", exposedCard) &&
            !(bool)Call(null, "TurnedRectContains", Area("ReferenceThumbnail"), -5f, exposedCard),
            "exposed back card is distinct from the top card");
        Click(story, exposedCard);
        Check(Get(story, "makeupStep").ToString() == "Reference", "tapping the stack opens image selection");
        Click(story, RectCall("ReferenceCard", 2).center);
        Check((int)Get(story, "referenceLook") == 2 && (int)Call(null, "CountApplied", look) == 6,
            "changing model preserves applied makeup");
        Click(story, RectCall("CosmeticButton", 6).center);
        Click(story, ((Rect)Call(null, "MapZone", mirror, zones[6])).center);
        Click(story, Area("FinishMakeup").center);
        Check(Get(story, "makeupStep").ToString() == "Reveal" &&
              (int)Call(null, "MatchPercent", look, looks[2]) < 60, "finish accepts low match");
        Check((bool)Get(story, "gaveReferenceAside"), "Lena reacts to selecting another reference after applying makeup");
        Dialogue(story, 4);
        Check(Get(story, "makeupStep").ToString() == "Outfit" && Resources.Load<Texture2D>("DateOutfit") != null, "date wardrobe after mirror");
        foreach (int i in new[] {1, 3, 8}) Click(story, RectCall("WardrobeSlot", i).center);
        Click(story, ((Rect)Call(null,"PinSite",Area("Ensemble"),0)).center);
        Click(story, Area("PinEnd").center);
        Click(story, Area("OutfitDone").center);
        Check(Get(story,"dialogue") == null, "cannot photograph loose pin");
        Click(story, Area("PinStart").center);
        Click(story, Area("PinEnd").center);
        Click(story, RectCall("WardrobeSlot", 2).center);
        Click(story, Area("OutfitDone").center);
        Check(Get(story,"dialogue") == null, "changing shirt unfastens pin");
        Click(story, ((Rect)Call(null,"PinSite",Area("Ensemble"),2)).center);
        Click(story, Area("PinStart").center);
        Click(story, Area("PinEnd").center);
        Click(story, Area("OutfitDone").center);
        Dialogue(story, 2);
        Check(Get(story, "makeupStep").ToString() == "Phone", "call follows wardrobe");
        var reactions = new System.Collections.Generic.HashSet<string>();
        for (int top=0;top<3;top++)
            for (int bottom=3;bottom<6;bottom++)
                for (int pin=6;pin<9;pin++)
                    reactions.Add((string)Call(null,"OutfitReaction",top,bottom,pin));
        Check(reactions.Count == 8 && !reactions.Contains(null), "eight wardrobe reactions across 27 combinations");
        Click(story, RectCall("ReplyArea", 1).center);
        Check(((string)Call(null, "DateCaption")).Contains("боялись"), "phone choice in album");
        Dialogue(story, 3);
        var snapshot = (int[])look.Clone();
        Call(story,"AdvancePhoto",1,10f);
        Call(story,"AdvancePhoto",1,10f);
        Check((float)Get(story,"photoElapsed")==0f,"first repaint and duplicate do not advance");
        Call(story,"AdvancePhoto",2,10f);
        Check((float)Get(story,"photoElapsed")<=0.08f,"long frame cannot skip camera");
        Check(Get(story, "makeupStep").ToString() == "DevelopingPhoto" &&
            Get(story, "dialogue") == null, "print development precedes suitcase dialogue");
        var start = (Vector2)Call(null, "PhotoProgress", 0f);
        var feed = (Vector2)Call(null, "PhotoProgress", 0.6f);
        var develop = (Vector2)Call(null, "PhotoProgress", 1.65f);
        var complete = (Vector2)Call(null, "PhotoProgress", 3.25f);
        Check(start == Vector2.zero && feed.x > 0 && feed.x < 1 && feed.y == 0 &&
             develop.x == 1 && develop.y > 0 && develop.y < 1 && complete == Vector2.one,
             "print feeds out, then progressively develops");
        Click(story, Area("ExitPhoto").center);
        Check(!Flag("LenaHint") &&
            Get(story, "makeupStep").ToString() == "DevelopingPhoto", "development cannot exit early");
        for(int f=3; f<=90; f++) Call(story,"AdvancePhoto",f,0.05f);
        Check(Get(story,"makeupStep").ToString()=="PhotoReview","reaches photo review");
        Click(story, Area("ReplayPhoto").center);
        Check(Get(story,"makeupStep").ToString()=="DevelopingPhoto" && (float)Get(story,"photoElapsed")==0f,"replay");
        for(int f=91; f<=180; f++) Call(story,"AdvancePhoto",f,0.05f);
        Check(Get(story, "makeupStep").ToString() == "PhotoReview" &&
            Get(story, "dialogue") == null && Array.TrueForAll(snapshot, option => option >= 0),
            "developed print waits in a separate review state");
        Click(story, new Vector2(90, 90));
        Check(Get(story, "makeupStep").ToString() == "PhotoReview", "click outside leaves the photo on screen");
        Click(story, Area("ReviewedPrint").center);
        Check(Get(story,"view").ToString()=="Snapshot","Polaroid into sisters scene");
        Dialogue(story,2);
        Call(story,"ClickMemory",Hit(story,"TicketOnTable","ticketArt"));
        Check(Flag("Ticket"),"ticket");
        Call(story,"CloseMemory");
        Call(story,"CloseMemory");
        Check(Flag("LenaHint"),"suitcase clue");
        CameraPuzzle(story);
        story=Open("GrandmaKitchen");
        Check(((Array)Get(story,"fixtures")).Length>10,"kitchen fixtures");
        foreach (var name in new[]{"Child00","Child03","Child06","Child09","ChildIdle"})
        {
            var pose=Resources.Load<Texture2D>("NadyaWalk/"+name);
            Check(OriginalPose(pose),name+" original animation canvas");
        }
        foreach(var pair in new[]{(100f,"Window"),(350f,"Buffet"),(605f,"Sink"),(820f,"Table"),(1020f,"Stove")})
            Check(Call(story,"PlaceFor",pair.Item1).ToString()==pair.Item2,"stool destination "+pair.Item2);
        var fridge = Kind("Spot","Fridge");
        var egg = Kind("Item","Egg");
        Set(story,"openCabinet",fridge);
        Check(!(bool)Call(story,"IsCabinetItemVisible",egg),"egg behind jam");
        Call(story,"HandleCabinetClick",((Rect)Call(null,"CabinetCoverArea",fridge)).center);
        Check((bool)Call(story,"IsCabinetItemVisible",egg),"moving jar reveals tray");
        Call(story,"HandleCabinetClick",((Rect)Call(null,"CabinetItemArea",egg)).center);
        Check(!(bool)Call(story,"IsCabinetItemVisible",egg) && (bool)Get(story,"fridgeCleared")
            && Resources.Load<Texture2D>("Story/EggTrayFive")!=null,"one egg taken from tray");
        Set(story,"openCabinet",null);
        Call(story,"Grate",new Vector2(510,330),true,.016f);
        Call(story,"Grate",new Vector2(510,670),true,.016f);
        Call(story,"Grate",new Vector2(510,330),true,.016f);
        for(int i=0;i<20 && (float)Get(story,"resting")==0;i++)
            Call(story,"Grate",new Vector2(510,i%2==0?670:330),true,.06f);
        Check((float)Get(story,"resting")>0 && (int)Get(story,"gratedCount")<4,"rapid strokes need rest");
        Call(story,"Grate",Vector2.zero,false,2f);
        for(int i=0;i<30 && (int)Get(story,"gratedCount")<4;i++)
            Call(story,"Grate",new Vector2(510,i%2==0?330:670),true,.55f);
        Check((int)Get(story,"gratedCount")==4,"steady strokes finish");
        Set(story,"view",Kind("View","Side"));
        Set(story,"kitchenPhase",Kind("KitchenPhase","ClearStove"));
        Call(story,"InteractStove",Kind("Spot","Stove"));
        Check(Get(story,"kitchenPhase").ToString()=="ClearStove","cannot reach pot from floor");
        Set(story,"standingOnStool",true);
        Set(story,"stoolPlace",Kind("StoolPlace","Table"));
        Call(story,"InteractStove",Kind("Spot","Stove"));
        Check(Get(story,"kitchenPhase").ToString()=="ClearStove","table cannot reach pot");
        Set(story,"standingOnStool",false);
        Call(story,"MoveStool",1040f);
        Check(Get(story,"stoolPlace").ToString()=="Stove","snap to stove");
        Set(story,"standingOnStool",true);
        Call(story,"InteractStove",Kind("Spot","Stove"));
        Check(Get(story,"kitchenPhase").ToString()=="StorePot","pot reachable from stool");
        Set(story,"standingOnStool",false);
        Set(story,"stoolPlace",Kind("StoolPlace","Sink"));
        Set(story,"kitchenPhase",Kind("KitchenPhase","LightStove"));
        Call(story,"InteractStove",Kind("Spot","Stove"));
        Check(Get(story,"view").ToString()=="Side","pan not a switch");
        Call(story,"InteractStove",Kind("Spot","StoveControl"));
        Check(Get(story,"view").ToString()=="Side","knob out of reach from floor");
        Call(story,"MoveStool",1030f);
        Set(story,"standingOnStool",true);
        Call(story,"InteractStove",Kind("Spot","StoveControl"));
        Check(Get(story,"view").ToString()=="Frying","knob");
        Check(Get(story,"potatoShader") is Shader,"peeling shader");
        Set(story,"oilInPan",true);
        Set(story,"transitioning",false);
        Check((int)Get(null,"Goal")==16 && (int)Get(story,"portions")==16,"sixteen portions");
        int served = 0;
        foreach (int batchSize in new[] {1,4,4,4,3})
        {
            for (int slot = 0; slot < batchSize; slot++)
            {
                Call(story,"Scoop");
                Check((int)Get(story,"portions") == 16-served-slot-1, "scoop consumes one portion");
                Call(story,"UsePan",RectCall("PancakeArea",slot).center);
            }
            Call(story,"Scoop");
            Check((int)Get(story,"portions")==16-served-batchSize, "capacity or empty bowl");
            Set(story,"tool",Kind("Tool","Turner"));
            Call(story,"UsePan",RectCall("PancakeArea",0).center);
            Check((bool)Get(story,"warnedEarly"),"grandma notices early flip");
            Call(story,"TickPan",4.7f);
            for (int slot = 0; slot < batchSize; slot++)
            {
                Call(story,"UsePan",RectCall("PancakeArea",slot).center);
                Check(Get(story,"tool").ToString()=="Turner","turner stays in hand");
            }
            Call(story,"TickPan",3.8f);
            for (int slot = 0; slot < batchSize; slot++)
            {
                Call(story,"UsePan",RectCall("PancakeArea",slot).center);
                Call(story,"Plate");
                served++;
                Check((int)Get(story,"plated")==served,"plate "+served);
            }
        }
        Check((int)Get(story,"quickFlips")==16 && (int)Get(story,"portions")==0,"no refill");
        Dialogue(story,1);
        Check(Get(story,"kitchenPhase").ToString()=="FetchCream","sent for sour cream");
        Set(story,"kitchenIntroComplete",true);
        Call(story,"InteractKitchen",Kind("Spot","Fridge"));
        Call(story,"HandleCabinetClick",Hit(story,"CreamArea","sourCream"));
        Check(Get(story,"view").ToString()=="Meal","sour cream before meal");
        for (int errors = 1; errors <= 6; errors++)
        {
            story=Open("GrandmaKitchen");
            Set(story,"transitioning",false);
            Set(story,"view",Kind("View","Frying"));
            Set(story,"oilInPan",true);
            Vector2 point=RectCall("PancakeArea",0).center;
            for (int i=0;i<16;i++)
            {
                Call(story,"Scoop");
                Call(story,"UsePan",point);
                Set(story,"tool",Kind("Tool","Turner"));
                if (i<errors)
                {

                    if ((i & 1) == 0)
                    {
                        Call(story,"TickPan",4.7f);
                        Call(story,"UsePan",point);
                        Call(story,"TickPan",10.5f);
                        Check((int)Get(story,"burntCount")==i,"second side within serving window");
                        Call(story,"TickPan",.2f);
                    }
                    else Call(story,"TickPan",12f);
                    Call(story,"TickPan",1f);
                    Check((int)Get(story,"burntCount")==i+1, "burn counted once");
                    if (i==5) break;
                    Call(story,"UsePan",point);
                }
                else
                {
                    Call(story,"TickPan",4.7f);
                    Call(story,"UsePan",point);
                    Call(story,"TickPan",4f);
                    Check((int)Get(story,"burntCount")==errors,"second side ready");
                    Call(story,"UsePan",point);
                    Call(story,"TickPan",12f);
                    Check((int)Get(story,"burntCount")==errors,"safe on turner");
                    Call(story,"Plate");
                }
            }
            if (errors==6)
            {
                Dialogue(story,1);
                Check(Get(story,"view").ToString()=="GrandmaFrying","grandma takes over");
                for (int f=0;f<170 && Get(story,"dialogue")==null;f++) Call(story,"AdvanceGrandma",.1f);
            }
            Check((int)Get(story,"plated")==16-errors && (int)Get(story,"portions")==0,"finite batter "+errors);
            Dialogue(story,1);
            Check(Get(story,"kitchenPhase").ToString()=="FetchCream","cream after losses "+errors);
        }
        ((IEnumerator)Call(story,"WriteRecipe")).MoveNext();
        story=Open("NadyaRoom");
        Check(Flag("Camera")&&Flag("GrandmaHint"),"kitchen preserves camera");
        DrawerPuzzle(story);
        Check(Flag("MotherEntered") && Get(story,"afterDialogue")!=null,"camera first starts mother");
        EditorSceneManager.OpenScene("Assets/Scenes/AdmissionMemory.unity");
        var mom=UnityEngine.Object.FindAnyObjectByType<AdmissionStory>();
        var mt=typeof(AdmissionStory);
        Check(mom!=null && (string)mt.GetField("returnSceneName",Flags).GetValue(mom)=="NadyaRoom","admission returns");
        foreach(string name in new[]{"desk","momRoom","momArt","nadyaArt","houseColor","houseSketch","streetColor","streetSketch","stillColor","stillSketch","folderClosedArt","paletteArt","brushJarArt"})
           Check(mt.GetField(name,Flags).GetValue(mom) is Texture2D,name);
        foreach (string key in new[]{"StillStudy","StreetStudy","HouseStudy"})
            Check(Resources.Load<Texture2D>(key) != null, "reverse sketch " + key);
        VerifyBrush(mom);
        for (int i=0;i<6;i++)
            foreach (string part in new[]{"Cup","Lid","Doll"})
                Check(Resources.Load<Texture2D>("Story/"+part+i) != null,"nesting doll "+part+i);
        foreach (string key in new[]{"Groceries","Brooch0","Brooch1","Brooch2","MotherPortrait","DaughterPortrait"})
            Check(Resources.Load<Texture2D>("Story/"+key)!=null,"illustration "+key);
        foreach (string key in new[] {"Nervous", "AtMirror", "Birthday", "Doorway", "MirrorRim", "PanHook", "EggTray", "DatePortraits"})
            Check(Resources.Load<Texture2D>("Story/" + key) != null, "story texture " + key);
        mt.GetMethod("ConfigurePhase",Flags).Invoke(mom,new object[]{Enum.Parse(mt.GetNestedType("Phase",Flags),"MomRoom")});
        foreach (string activity in new[] {"Phone","Calculator","Brochures"})
            Check(!(bool)mt.GetField("momRoom"+activity+"Done",Flags).GetValue(mom), "fresh mom room " + activity);
        mt.GetField("dialogueVisible",Flags).SetValue(mom,false);
        mt.GetField("momRoomCalculatorOpen",Flags).SetValue(mom,true);
        for(int column=0;column<2;column++)
            for(int index=0;index<(column==0?4:7);index++)
            {
                Rect price=(Rect)mt.GetMethod("GetMomRoomPriceTagRect",Flags).Invoke(mom,new object[]{column,index});
                for(int repeat=0;repeat<2;repeat++)
                    mt.GetMethod("UpdateMomRoomCalculator",Flags).Invoke(mom,new object[]{price.center,true});
            }
        Check((int)mt.GetField("momRoomEconomyTotal",Flags).GetValue(mom)==315 &&
              (int)mt.GetField("momRoomDesignTotal",Flags).GetValue(mom)==3300 &&
              (bool)mt.GetField("momRoomDesignDormUnknown",Flags).GetValue(mom),"each expense counted once, housing unknown");
        Check(Resources.Load<Texture2D>("FamilyPrint") != null && Resources.Load<Texture2D>("DateLooks") != null,
            "family and full-length outfits imported");
        foreach (var clip in new[] { "HomeAir", "MemoryAir", "Phone" })
            Check(Resources.Load<AudioClip>("Foley/" + clip) is AudioClip audio &&
                Mathf.Abs(audio.length - (clip == "Phone" ? 3f : 16f)) < .01f, "audio " + clip);
        mt.GetMethod("ConfigurePhase",Flags).Invoke(mom,new object[]{Enum.Parse(mt.GetNestedType("Phase",Flags),"End")});
        story=Open("NadyaRoom");
        ((IEnumerator)Call(story,"Start")).MoveNext();
        Check(Get(story,"view").ToString()=="DemoEnd" && Flag("Camera") && Flag("Film"),"final scene");
        Call(null,"ResetMemory");
        Check(!AdmissionStory.Completed && !Flag("Film") && !Flag("Camera"),"reset");
        story=Open("GrandmaKitchen");
        ((IEnumerator)Call(story,"WriteRecipe")).MoveNext();
        story=Open("NadyaRoom");
        DrawerPuzzle(story);
        Check(!Flag("MotherEntered"),"film alone does not end game");
        Call(story,"StartSnapshot");
        Dialogue(story,2);
        Call(story,"CloseMemory");
        Check(!Flag("LenaHint") && Get(story,"view").ToString()=="Snapshot","cannot skip ticket");
        Call(story,"ClickMemory",Hit(story,"TicketOnTable","ticketArt"));
        Call(story,"CloseMemory");
        Call(story,"CloseMemory");
        CameraPuzzle(story);
        Check(Flag("MotherEntered") && Get(story,"afterDialogue")!=null,"film first starts mother");
        Debug.Log("UNITED COMPLETE");
    }

    static void VerifyBrush(AdmissionStory mom)
    {
        var type = typeof(AdmissionStory);
        int Covered() => (int)type.GetField("covered",Flags).GetValue(mom);
        bool Ready() => (bool)type.GetProperty("WorkReady",Flags).GetValue(mom);
        var canvas = (Rect)type.GetField("canvas",Flags).GetValue(mom);
        void Stroke(float x, float y, bool first) =>
            type.GetMethod("UpdatePaint",Flags).Invoke(mom, new object[]{canvas.position + new Vector2(x,y), first, true, false});
        type.GetField("brushTaken",Flags).SetValue(mom,true);
        type.GetField("paintLoaded",Flags).SetValue(mom,true);
        for(int work=0; work<3; work++)
        {
            type.GetField("workIndex",Flags).SetValue(mom,work);
            type.GetMethod("ResetCurrentWork",Flags).Invoke(mom,null);
            Check(Covered()==0, "fresh paper " + work);
            Stroke(12, 237, true);
            int dab = Covered();
            Stroke(12, 237, true);
            Check(dab > 0 && dab == Covered() && !Ready(), "overlap cannot double count " + work);
            Stroke(canvas.width - 12, 237, false);
            Check(Covered() > dab * 4 && !Ready(), "fast brush interpolates " + work);
            for (int y=24; y<canvas.height && !Ready(); y+=54)
            {
                Stroke(12,y,true);
                Stroke(canvas.width - 12,y,false);
            }
            Check(Ready(), "freehand completes work " + work);
        }
    }

    static object Kind(string key,string id)=>Enum.Parse(StoryType.GetNestedType(key,Flags),id);
    static void Set(NadyaStory s,string key,object val)=>StoryType.GetField(key,Flags).SetValue(s,val);
    static bool Flag(string key){
        var progress=Get(null,"progress");
        return (bool)progress.GetType().GetField(key).GetValue(progress);
    }
    static Vector2 Hit(NadyaStory s,string rect,string art){
        var r=rect=="DollArea" ? (Rect)StoryType.GetProperty(rect,Flags).GetValue(s) : Area(rect);
        for(float y=r.y+3;y<r.yMax;y+=6)
        for(float x=r.x+3;x<r.xMax;x+=6){
            var point=new Vector2(x,y);
            if((bool)Call(s,"SpriteContains",r,Get(s,art),point)) return point;
        }
        throw new Exception(art);
    }
    static void CameraPuzzle(NadyaStory s){
        Call(s,"OpenMemory",Kind("Spot","Case"));
        for(int i=0;i<3;i++)for(int j=0;j<new[]{3,1,7}[i];j++)
            Call(s,"ClickMemory",RectCall("Wheel",i).center-Vector2.up*20);
        Call(s,"ClickMemory",Area("Unlock").center);
        Check(Flag("CaseOpen"),"combination");
        Call(s,"ClickMemory",Area("ReplayFromPocket").center);
        for(int i=1;i<=90;i++)Call(s,"AdvancePhoto",i,0.06f);
        Click(s,Area("ExitPhoto").center);
        Check(Get(s,"view").ToString()=="Case" && !Flag("Camera"),"replay returns to case");
        Set(s,"caseOpenedAt",Time.unscaledTime-1);
        Call(s,"ClickMemory",Hit(s,"Pocket","cameraArt"));
        Check(Flag("Camera"),"camera");
        Call(s,"CloseMemory");
    }
    static void DrawerPuzzle(NadyaStory s){
        Call(s,"OpenMemory",Kind("Spot","Doll"));
        for(int i=0;i<6;i++){
            Set(s,"openedAt",Time.unscaledTime-2f);
            Check(Resources.Load<Texture2D>("Story/Doll"+i)!=null,"nesting doll "+i);
            Call(s,"ClickMemory",((Rect)StoryType.GetProperty("DollArea",Flags).GetValue(s)).center);
        }
        Set(s,"openedAt",Time.unscaledTime-2f);
        Call(s,"ClickMemory",Hit(s,"KeyOnDesk","keyArt"));
        Check(Flag("Key"),"doll key");
        Call(s,"CloseMemory");
        Call(s,"OpenMemory",Kind("Spot","Dresser"));
        Call(s,"ClickMemory",Hit(s,"DrawerKey","keyArt"));
        Call(s,"ClickMemory",Area("DrawerLock").center);
        Check(Flag("DrawerOpen"),"unlock drawer");
        Call(s,"ClickMemory",Hit(s,"PhotoPile","photosArt"));
        Check(!(bool)Get(s,"movingPhotos"),"cannot grab photos during key turn");
        Set(s,"keyStarted",Time.unscaledTime-1);
        var pt=Hit(s,"PhotoPile","photosArt");
        Call(s,"ClickMemory",pt);
        Call(s,"MovePhotos",pt+Vector2.right*200,true);
        Call(s,"ClickMemory",Hit(s,"FilmBox","filmArt"));
        Check(Flag("Film"),"film");
        Call(s,"CloseMemory");
    }
}
