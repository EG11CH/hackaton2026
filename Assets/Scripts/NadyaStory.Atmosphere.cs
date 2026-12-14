using System.Collections;
using UnityEngine;

namespace SNimiYaDoma
{
    public sealed partial class NadyaStory
    {
        private AudioClip shutter;
        private readonly AudioClip[] boards = new AudioClip[5];
        private readonly AudioClip[] rug = new AudioClip[5];
        private readonly System.Random footRandom = new System.Random();
        private int lastStep = -1;
        private bool rightFoot;
        private float StepLength => IsBedroom ? 122f : 111f;
        private float WalkPhase => Mathf.PI * (footDistance / StepLength + (rightFoot ? 1f : 0f));
        private AudioSource panSound;
        private float footDistance;
        private Vector2 memoryFocus;
        private float memoryZoom;

        private void LoadFoley()
        {
            soundLevel = StoryMusic.Volume;
            if (paperSound == null) paperSound = Resources.Load<AudioClip>("Foley/Paper");
            if (drawerSound == null) drawerSound = Resources.Load<AudioClip>("Foley/Drawer");
            for (int i = 0; i < boards.Length; i++)
            {
                string suffix = i == 0 ? "" : (i + 1).ToString();
                boards[i] = Resources.Load<AudioClip>("Foley/Floor" + suffix);
                if (IsBedroom) rug[i] = Resources.Load<AudioClip>("Foley/Rug" + suffix);
            }
            if (IsBedroom)
                shutter = Resources.Load<AudioClip>("Foley/Shutter");
            else
            {
                if (fryingSound == null) fryingSound = Resources.Load<AudioClip>("Foley/Sizzle");
                if (panSound == null) panSound = gameObject.AddComponent<AudioSource>();
                panSound.playOnAwake = false;
                panSound.loop = true;
                panSound.clip = fryingSound;
            }
            ApplyVolume();
        }

        private void ApplyVolume()
        {
            StoryMusic.SetLevel(soundLevel);
            if (sounds != null) sounds.volume = soundLevel / 100f;
            if (panSound != null) panSound.volume = soundLevel * .0042f;
        }

        private double walkStarted;
        private int walkFrame;
        private const int WalkFps = 10;

        private void Footstep(float distance, double elapsed)
        {
            moving = Mathf.Abs(distance) > 0.001f;
            if (!moving)
            {
                walkFrame = 0;
                return;
            }
            if (IsBedroom && walkFrames != null)
            {
                // Heel strikes are frames 1 and 3. Count crossings even if rendering skips a pose.
                int previous = walkFrame;
                walkFrame = (int)(elapsed * WalkFps + 1e-8);
                if ((previous + 1) / 2 >= (walkFrame + 1) / 2) return;
            }
            else
            {
                childTravel = Mathf.Repeat(childTravel + Mathf.Abs(distance), StepLength * 2);
                footDistance += Mathf.Abs(distance);
                if (footDistance < StepLength) return;
                footDistance %= StepLength;
            }
            rightFoot = !rightFoot;
            if (sounds == null || soundLevel == 0) return;

            int index = footRandom.Next(boards.Length - 1);
            if (index >= lastStep && lastStep >= 0) index++;
            lastStep = index;
            float gain = (rightFoot ? 0.96f : 1f) * (0.90f + 0.10f * (float)footRandom.NextDouble());
            // The bedroom runner ends just before the floor by the window.
            float fabric = IsBedroom ? 1f - Mathf.SmoothStep(0,1,(playerX - 1150f)/76f) : 0;
            if (rug[index] == null) fabric = 0;
            if (fabric > 0) sounds.PlayOneShot(rug[index], gain * Mathf.Sqrt(fabric));
            if (fabric < 1 && boards[index] != null)
                sounds.PlayOneShot(boards[index], gain * Mathf.Sqrt(1 - fabric));
        }

        private void ChangeMemory(System.Action change)
        {
            if (!Application.isPlaying) change();
            else StartCoroutine(Dissolve(change));
        }

        private IEnumerator Dissolve(System.Action change)
        {
            transitioning = true;
            yield return FadeTo(1, .24f);
            change();
            yield return FadeTo(0, .34f);
            transitioning = false;
        }

        private void VisitMemory(Spot id)
        {
            if (!Application.isPlaying)
                BeginMemory(id);
            else
                StartCoroutine(ZoomIntoMemory(id));
        }

        private void BeginMemory(Spot id)
        {
            OpenMemory(id);
        }

        private IEnumerator ZoomIntoMemory(Spot id)
        {
            transitioning = true;
            memoryFocus = FindArea(id).center;
            float dx = playerX - memoryFocus.x;
            if (Mathf.Abs(dx) < 138)
            {
                float start = playerX;
                float end = memoryFocus.x + (dx > 0 ? 138 : -138);
                facingLeft = end < start;
                for (float t = 0; t < .3f; t += Time.unscaledDeltaTime)
                {
                    playerX = Mathf.SmoothStep(start, end, t / .3f);
                    moving = true;
                    walkFrame = (int)(t * WalkFps);
                    yield return null;
                }
                playerX = end;
                moving = false;
                facingLeft = end > memoryFocus.x;
            }
            const float length = 0.73f;
            for (float t = 0; t < length; t += Time.unscaledDeltaTime)
            {
                memoryZoom = Mathf.SmoothStep(0,1,t/length);
                yield return null;
            }
            memoryZoom = 0;
            fade = 1;
            BeginMemory(id);
            yield return FadeTo(0);
            transitioning = false;
        }

        private void DrawMemoryZoom()
        {
            Matrix4x4 old = GUI.matrix;
            float scale = 1 + .82f * memoryZoom;
            Vector2 origin = (Stage.center - memoryFocus * 1.82f) * memoryZoom;
            origin.x = Mathf.Clamp(origin.x, Width * (1 - scale), 0);
            origin.y = Mathf.Clamp(origin.y, Height * (1 - scale), 0);
            GUI.matrix = old * Matrix4x4.TRS(origin,Quaternion.identity,new Vector3(scale,scale,1));
            DrawSideView();
            GUI.matrix = old;
            Fill(Stage,new Color(0.08f,0.052f,0.034f,Mathf.SmoothStep(0,1,(memoryZoom-.65f)/.35f)));
        }

        private void SoftenBackground()
        {
            if (roomBackground != null)
            {
                Color saved = GUI.color;
                GUI.color = new Color(1,1,1,0.12f * memoryZoom);
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 4;
                    float radius = memoryZoom * (2 + i%3);
                    GUI.DrawTexture(new Rect(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius,Width,Height),roomBackground);
                }
                GUI.color = saved;
            }

        }

        private Texture2D windowGlow;

        private static Texture2D CreateWindowGlow()
        {
            var glow = new Texture2D(128, 128, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float v = y / 127f;
                float u = (x / 127f - .28f - .46f * v) / (.47f - .24f * v);
                float soft = Mathf.SmoothStep(1, 0, Mathf.Abs(u));
                float panes = .56f + .44f * Mathf.SmoothStep(0, 1, Mathf.Abs(Mathf.Sin(6 * u)));
                glow.SetPixel(x, y, new Color(1, 1, 1, soft * panes * Mathf.Sin(v * Mathf.PI)));
            }
            glow.Apply(false, true);
            return glow;
        }

        private void DrawWindowLight()
        {
            if (roomBackground == null) return;
            float time = Time.unscaledTime;
            // Shift narrow bands of the curtain. Keep the rod and the sill fixed.
            float x = IsBedroom ? 1438 : 102;
            float top = IsBedroom ? 48 : 146;
            float width = IsBedroom ? 69 : 80;
            float height = IsBedroom ? 426 : 391;
            const int bands = 32;
            for (int i = 0; i < bands; i++)
            {
                float f = i/(float)bands;
                float y = top + height*f;
                float h = height/bands+0.65f;
                float breeze = Mathf.Sin(time * 1.26f - 2 * f) + .43f * Mathf.Sin(.64f * time + 5 * f);
                float sway = Mathf.Sin(f * Mathf.PI) * breeze * (IsBedroom ? 5.5f : 3.2f);
                GUI.DrawTextureWithTexCoords(new Rect(x,y,width,h),roomBackground,
                    new Rect((x-sway)/Width,1-(y+h)/Height,width/Width,h/Height));
            }
            if (IsBedroom)
            {
                if (windowGlow == null) windowGlow = CreateWindowGlow();
                float moonlight = .045f + .009f * Mathf.Sin(time * .57f);
                DrawTintedLayer(new Rect(869 + 11 * Mathf.Sin(time * .42f), 55, 775, 838),
                    windowGlow, new Color(.47f, .59f, 1f, moonlight));
            }
            for (int i = 0; i < 28; i++)
            {
                float phase = time * (0.020f + (i%5)*0.004f);
                float t = Mathf.Repeat(i*0.618f+phase,1);
                float px = 75 + (i*61)%208 + t*203 + Mathf.Sin(time*0.56f + i)*16;
                float py = 225 + t*570 + 13 * Mathf.Sin(time * .38f + i * 1.9f);
                float r = 2.1f + (i%3)*0.95f;
                float alpha = Mathf.Sin(Mathf.PI*t)*(0.36f+0.20f*Mathf.Sin(time*1.2f+i));
                Ellipse(new Rect(IsBedroom ? Width-px : px,py,r,r),new Color(1,0.90f,0.62f,alpha));
            }
        }

        private void DrawMirrorGlint()
        {
            float t = Mathf.Repeat(Time.unscaledTime,8f)/3f;
            if (t >= 1) return;
            float alpha = 0.16f*Mathf.Sin(t*Mathf.PI);
            var position = new Vector2(MirrorFrame.x+56+t*63,MirrorFrame.y+145);
            Matrix4x4 old = TurnDrawingAt(position,24);
            Ellipse(new Rect(position.x-6,position.y-91,12,182),new Color(1,0.94f,0.76f,alpha));
            Ellipse(new Rect(position.x+14,position.y-65,4,130),new Color(1,0.96f,0.81f,alpha));
            GUI.matrix = old;
        }
    }
}
