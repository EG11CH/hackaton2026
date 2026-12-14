using System.Collections.Generic;
using UnityEngine;

namespace SNimiYaDoma
{
    public sealed partial class NadyaStory
    {
        [SerializeField] private Shader potatoShader;
        private static readonly Rect PotatoView = new Rect(449, 88, 702, 702);
        private static readonly Rect PeelBack = new Rect(60,765,240,70);
        private static readonly Rect PeelFinish = new Rect(1190, 765, 350, 70);
        private readonly Dictionary<Item, PeelSurface> skins = new Dictionary<Item, PeelSurface>();
        private Item peeling;
        private Camera potatoCamera;
        private MeshFilter potatoMesh;
        private Material potatoMaterial;
        private RenderTexture potatoTarget;
        private bool rotating;
        private bool scraping;

        private sealed class PeelSurface
        {
            // Each vertex owns one patch. Triangle areas weight the narrow patches at the poles.
            private const int Columns = 160;
            private const int Rows = 96;
            private readonly Vector3[] points = new Vector3[Columns * (Rows + 1)];
            private readonly Vector3[] normals;
            private readonly Color32[] colors;
            private readonly float[] areas;
            private readonly bool[] clean;
            private double totalArea;
            private double cleanArea;
            public readonly Mesh Mesh = new Mesh { name = "Картофелина" };
            public Quaternion Rotation = Quaternion.identity;
            public int Percent => Mathf.Min(100, (int)(100 * cleanArea / totalArea + 0.000001));

            public PeelSurface(int seed)
            {
                colors = new Color32[points.Length];
                clean = new bool[points.Length];
                areas = new float[points.Length];
                var triangles = new int[Columns * Rows * 6];
                int index = 0;
                for (int row = 0; row <= Rows; row++)
                {
                    float latitude = Mathf.PI * (row / (float)Rows - 0.5f);
                    for (int col = 0; col < Columns; col++)
                    {
                        float angle = 2 * Mathf.PI * col / Columns;
                        float r = Mathf.Cos(latitude);
                        var p = new Vector3(r * Mathf.Cos(angle), Mathf.Sin(latitude), r * Mathf.Sin(angle));
                        float noise = Mathf.PerlinNoise(3 + seed + p.x * 2 + p.z, 7 + p.y * 2);
                        float fleck = Mathf.PerlinNoise(70 + 32 * p.x + 14 * p.z, 40 + 34 * p.y);
                        int i = row * Columns + col;
                        points[i] = Vector3.Scale(p, new Vector3(0.82f, 0.61f, 0.55f)) * (0.93f + 0.13f * noise);
                        colors[i] = Color.Lerp(new Color(0.39f, 0.20f, 0.08f), new Color(0.97f, 0.72f, 0.40f),
                            0.5f * noise + 0.58f * fleck - (fleck < 0.21f ? 0.35f : 0));
                        if (row == Rows) continue;
                        int next = row * Columns + (col + 1) % Columns;
                        triangles[index++] = i;
                        triangles[index++] = i + Columns;
                        triangles[index++] = next;
                        triangles[index++] = next;
                        triangles[index++] = i + Columns;
                        triangles[index++] = next + Columns;
                    }
                }
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 a = points[triangles[i]];
                    float area = Vector3.Cross(points[triangles[i + 1]] - a, points[triangles[i + 2]] - a).magnitude / 6;
                    for (int j = 0; j < 3; j++) areas[triangles[i + j]] += area;
                    totalArea += 3.0 * area;
                }
                Mesh.vertices = points;
                Mesh.triangles = triangles;
                Mesh.colors32 = colors;
                Mesh.RecalculateNormals();
                normals = Mesh.normals;
            }

            public void Scrape(Vector2 start, Vector2 end)
            {
                Vector2 line = end - start;
                float lengthSquared = Mathf.Max(0.000001f, line.sqrMagnitude);
                bool changed = false;
                for (int i = 0; i < points.Length; i++)
                {
                    if (clean[i] || (Rotation * normals[i]).z >= -0.035f) continue;
                    Vector2 p = Rotation * points[i];
                    float t = Mathf.Clamp01(Vector2.Dot(p - start, line) / lengthSquared);
                    if ((p - start - t * line).sqrMagnitude > 0.0036f) continue;
                    clean[i] = true;
                    cleanArea += areas[i];
                    colors[i] = new Color32(255, (byte)(223 + colors[i].r / 14), 161, 255);
                    changed = true;
                }
                if (changed) Mesh.colors32 = colors;
            }
        }

        private void StartPeeling(Item item)
        {
            draggedIngredient = null;
            notice = null;
            scraping = rotating = false;
            peeling = item;
            if (!skins.ContainsKey(item)) skins[item] = new PeelSurface((int)item);
            if (potatoCamera == null)
            {
                potatoTarget = new RenderTexture(768, 768, 24, RenderTextureFormat.ARGB32);
                potatoCamera = new GameObject("Peeling camera").AddComponent<Camera>();
                potatoCamera.transform.SetParent(transform, false);
                potatoCamera.orthographic = true;
                potatoCamera.orthographicSize = 1;
                potatoCamera.aspect = 1;
                potatoCamera.clearFlags = CameraClearFlags.SolidColor;
                potatoCamera.backgroundColor = Color.clear;
                potatoCamera.cullingMask = 1 << 30;
                potatoCamera.targetTexture = potatoTarget;
                potatoMesh = new GameObject("Potato", typeof(MeshRenderer)).AddComponent<MeshFilter>();
                potatoMesh.transform.SetParent(potatoCamera.transform, false);
                potatoMesh.transform.localPosition = Vector3.forward * 3;
                potatoMesh.gameObject.layer = 30;
                potatoMaterial = new Material(potatoShader);
                potatoMesh.GetComponent<MeshRenderer>().sharedMaterial = potatoMaterial;
            }
            potatoCamera.enabled = true;
            potatoMesh.sharedMesh = skins[item].Mesh;
            potatoMesh.transform.localRotation = skins[item].Rotation;
            view = View.Peeling;
        }

        private static Vector2 ModelPoint(Vector2 p)
        {
            Vector2 offset = (p - PotatoView.center) * (2 / PotatoView.width);
            return new Vector2(offset.x, -offset.y);
        }

        private void UpdatePeeling(Vector2 pointer)
        {
            if (BackPressed() || ClickPressed() && PeelBack.Contains(pointer))
            {
                scraping = rotating = false;
                potatoCamera.enabled = false;
                view = View.Preparation;
                return;
            }
            if (ClickPressed() && PeelFinish.Contains(pointer))
            {
                FinishPeeling();
                return;
            }
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var mouse = UnityEngine.InputSystem.Mouse.current;
            bool right = mouse?.rightButton.isPressed == true;
            Vector2 scroll = mouse == null ? Vector2.zero : mouse.scroll.ReadValue() / 120f;
#else
            bool right = Input.GetMouseButton(1);
            Vector2 scroll = Input.mouseScrollDelta;
#endif
            TurnPotato(pointer, right, scroll);
        }

        private void TurnPotato(Vector2 pointer, bool right, Vector2 scroll)
        {
            PeelSurface skin = skins[peeling];
            Vector2 drag = right && rotating ? (pointer - lastPointer) * 0.45f : Vector2.zero;
            // macOS sends two-finger gestures as horizontal and vertical scroll deltas.
            Vector2 turn = drag + Vector2.ClampMagnitude(scroll * 9f, 36f);
            if (turn.sqrMagnitude > 0)
            {
                skin.Rotation = Quaternion.Euler(-turn.y, -turn.x, 0) * skin.Rotation;
                potatoMesh.transform.localRotation = skin.Rotation;
            }
            rotating = right;
            bool down = !right && scroll == Vector2.zero && MouseHeld() && PotatoView.Contains(pointer);
            if (down && scraping) skin.Scrape(ModelPoint(lastPointer), ModelPoint(pointer));
            scraping = down;
            lastPointer = pointer;
        }

        private void FinishPeeling()
        {
            scraping = rotating = false;
            if (skins[peeling].Percent < 90)
            {
                Say(null, new DialogueLine("Бабушка", "Глянь с обратной стороны, там ещё осталось"));
                return;
            }
            SetIngredient(peeling, IngredientState.Peeled);
            potatoCamera.enabled = false;
            view = View.Preparation;
        }

        private void DrawPeeling()
        {
            GUI.DrawTextureWithTexCoords(Stage, preparationBackground, new Rect(.35f, .34f, .31f, .31f));
            Fill(Stage, new Color(0.12f, 0.07f, 0.03f, 0.55f));
            GUI.DrawTexture(PotatoView, potatoTarget);
            DrawQuest("Картошка " + (System.Array.IndexOf(Vegetables, peeling) + 1) + " · " + skins[peeling].Percent + "%",
                new[] { "Чисти левой кнопкой. Вращай правой или двумя пальцами на трекпаде." });
            DrawButton(PeelBack,"Назад");
            if (skins[peeling].Percent >= 90) DrawButton(PeelFinish, "Положить на доску");
            Vector2 mouse = Pointer();
            if (!HasDialogue && PotatoView.Contains(mouse) && !rotating)
                DrawSceneSprite(new Rect(mouse.x - 115, mouse.y - 32, 155, 110), peelerArt);
        }

        private void ReleasePotato()
        {
            foreach (PeelSurface surface in skins.Values) Destroy(surface.Mesh);
            if (potatoCamera != null) potatoCamera.targetTexture = null;
            if (potatoTarget != null) Destroy(potatoTarget);
            if (potatoMaterial != null) Destroy(potatoMaterial);
        }
    }
}
