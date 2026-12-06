// PROTOTYPE - NOT FOR PRODUCTION
// Question: Is walking a shopkeeper around, ordering stock any time, carrying boxes to shelves and serving at the counter, with no day-end break, more engaging than tapping, while staying calm?
// Date: 2026-12-07
using UnityEngine;

namespace TapHoa.Prototype.Carry
{
    /// <summary>Tiny IMGUI drawing helpers shared by the game and decorate mode. Placeholder look only.</summary>
    public class UiKit
    {
        public readonly Texture2D CircleTex, Pill, White;
        public readonly GUIStyle Number, Small, Caption, Popup, Tab;

        public UiKit()
        {
            CircleTex = MakeCircle(128);
            Pill = Solid(new Color(0.12f, 0.10f, 0.10f, 0.45f));
            White = Solid(Color.white);

            Number = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            Number.normal.textColor = Color.white;
            Small = new GUIStyle(Number) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            Caption = new GUIStyle(Small) { fontSize = 16, fontStyle = FontStyle.Normal };
            Popup = new GUIStyle(Number) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
            Tab = new GUIStyle(Small) { fontSize = 18 };
        }

        static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        static Texture2D MakeCircle(int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            float r = n / 2f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d)));
            }
            tex.Apply();
            return tex;
        }

        public void Circle(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, CircleTex);
            GUI.color = old;
        }

        public void Box(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, White);
            GUI.color = old;
        }

        public void Coin(float x, float y, float size)
        {
            Circle(new Rect(x, y, size, size), new Color(0.85f, 0.62f, 0.12f));
            Circle(new Rect(x + size * 0.12f, y + size * 0.12f, size * 0.76f, size * 0.76f), new Color(1f, 0.82f, 0.25f));
        }

        /// <summary>A small red count bubble centred on a point.</summary>
        public void Badge(Vector2 center, string text)
        {
            Circle(new Rect(center.x - 14, center.y - 14, 28, 28), new Color(0.90f, 0.30f, 0.28f));
            GUI.Label(new Rect(center.x - 14, center.y - 14, 28, 28), text, Caption);
        }

        /// <summary>A white tick drawn from two rotated bars, so no font glyph is needed.</summary>
        public void Check(Rect r)
        {
            var m = GUI.matrix;
            Vector2 c = r.center;
            GUIUtility.RotateAroundPivot(45f, c + new Vector2(-6, 8));
            Box(new Rect(c.x - 16, c.y + 4, 22, 8), Color.white);
            GUI.matrix = m;
            GUIUtility.RotateAroundPivot(-50f, c + new Vector2(-2, 10));
            Box(new Rect(c.x - 4, c.y + 6, 32, 8), Color.white);
            GUI.matrix = m;
        }

        /// <summary>A little potted plant icon for the decorate button.</summary>
        public void PlantIcon(Rect r)
        {
            float cx = r.center.x, cy = r.center.y;
            Box(new Rect(cx - 12, cy + 4, 24, 16), new Color(0.80f, 0.45f, 0.30f));
            Circle(new Rect(cx - 18, cy - 22, 36, 32), new Color(0.40f, 0.72f, 0.38f));
        }
    }
}
