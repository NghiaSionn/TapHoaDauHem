// PROTOTYPE - NOT FOR PRODUCTION
// Question: Is walking a shopkeeper around, ordering stock any time, carrying boxes to shelves and serving at the counter, with no day-end break, more engaging than tapping, while staying calm?
// Date: 2026-12-07
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TapHoa.Prototype.Carry
{
    /// <summary>
    /// Decorate mode: time pauses, the camera looks down on the shop, and the player drags owned decor
    /// from the tray onto a floor grid. Drag a placed item to move it, tap it to turn it, drag it back
    /// onto the tray to store it. Decor is only for looks.
    /// </summary>
    public class DecorMode : MonoBehaviour
    {
        public class DecorDef
        {
            public string Name;
            public int Price;
            public Color Icon;
            public Func<Transform> Build;
        }

        public const float Cell = 0.75f;
        static readonly Vector2 GridOrigin = new Vector2(-4f, -3.5f);

        public static readonly DecorDef[] Defs =
        {
            new DecorDef { Name = "Chậu cây", Price = 80, Icon = new Color(0.40f, 0.72f, 0.38f), Build = BuildPlant },
            new DecorDef { Name = "Ghế nhựa", Price = 60, Icon = new Color(0.90f, 0.25f, 0.24f), Build = BuildStool },
            new DecorDef { Name = "Quạt đứng", Price = 120, Icon = new Color(0.75f, 0.85f, 0.95f), Build = BuildFan },
            new DecorDef { Name = "Thảm", Price = 70, Icon = new Color(0.55f, 0.35f, 0.65f), Build = BuildRug },
            new DecorDef { Name = "Đèn lồng", Price = 150, Icon = new Color(0.95f, 0.55f, 0.15f), Build = BuildLantern },
        };

        /// <summary>Owned items not yet placed, per decor type.</summary>
        public readonly int[] Stored = new int[Defs.Length];
        public bool Active { get; private set; }
        public int StoredTotal { get { int n = 0; foreach (int s in Stored) n += s; return n; } }

        class Placed
        {
            public int Def;
            public Vector2Int Cell;
            public int Rot;
            public Transform View;
        }

        // floor areas where decor may go (x0, z0, x1, z1): the shop floor and the street
        static readonly Rect[] Allowed = { Rect.MinMaxRect(-4f, -3.5f, 5f, 3.5f), Rect.MinMaxRect(5f, -1.2f, 8.5f, 0.8f) };

        // kept clear: shelves and their front, counter and the space behind it, computer, drop area, queue line
        static readonly Rect[] Blocked =
        {
            Rect.MinMaxRect(-3.05f, 1.6f, 1.75f, 3.5f),
            Rect.MinMaxRect(2.35f, 1.0f, 3.45f, 2.25f),
            Rect.MinMaxRect(-2.85f, -3.5f, 0.45f, -1.2f),
            Rect.MinMaxRect(-4f, -3.5f, -2.8f, -1.8f),
            Rect.MinMaxRect(2.8f, -3.5f, 4.8f, -1.4f),
            Rect.MinMaxRect(-1.7f, -1.3f, 3.7f, -0.4f),
        };

        CarryGame _game;
        Camera _cam;
        readonly List<Placed> _placed = new List<Placed>();
        Transform _marker;
        Material _ok, _bad;

        // drag state
        int _newDef = -1;
        Transform _ghost;
        Placed _moving;
        Vector2Int _from;
        Vector2Int _cell;
        bool _valid, _dragged;
        Vector2 _pressPos;

        public void Init(CarryGame game, Camera cam)
        {
            _game = game;
            _cam = cam;
            _ok = CarryGame.Mat(new Color(0.55f, 0.90f, 0.55f));
            _bad = CarryGame.Mat(new Color(0.95f, 0.50f, 0.50f));
            var m = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(m.GetComponent<Collider>());
            m.transform.localScale = new Vector3(Cell * 0.95f, 0.02f, Cell * 0.95f);
            _marker = m.transform;
            _marker.gameObject.SetActive(false);
        }

        int _enterFrame;

        public void Enter()
        {
            Active = true;
            _enterFrame = Time.frameCount; // the press that opened the mode must not also act inside it
            Time.timeScale = 0f;
            _game.Sfx.Click();
        }

        public void Exit()
        {
            CancelDrag();
            Active = false;
            Time.timeScale = 1f;
            _game.Sfx.Click();
        }

        void OnDestroy() => Time.timeScale = 1f;

        // ================= grid =================

        static Vector3 CellCenter(Vector2Int c) =>
            new Vector3(GridOrigin.x + (c.x + 0.5f) * Cell, 0f, GridOrigin.y + (c.y + 0.5f) * Cell);

        static Vector2Int ToCell(Vector3 p) =>
            new Vector2Int(Mathf.FloorToInt((p.x - GridOrigin.x) / Cell), Mathf.FloorToInt((p.z - GridOrigin.y) / Cell));

        bool IsFree(Vector2Int c, Placed ignore)
        {
            Vector3 w = CellCenter(c);
            var p = new Vector2(w.x, w.z);
            bool inside = false;
            foreach (var r in Allowed) inside |= r.Contains(p);
            if (!inside) return false;
            foreach (var r in Blocked) if (r.Contains(p)) return false;
            foreach (var pl in _placed) if (pl != ignore && pl.Cell == c) return false;
            return true;
        }

        bool PointerOnFloor(Vector2 screen, out Vector3 world)
        {
            var ray = _cam.ScreenPointToRay(screen);
            if (new Plane(Vector3.up, 0f).Raycast(ray, out float d))
            {
                world = ray.GetPoint(d);
                return true;
            }
            world = default;
            return false;
        }

        // ================= input =================

        void Update()
        {
            if (!Active || Time.frameCount == _enterFrame) return;
            var p = Pointer.current;
            if (p == null) return;
            Vector2 pos = p.position.ReadValue();
            Vector2 gui = ToGui(pos);

            if (p.press.wasPressedThisFrame) OnPress(pos, gui);
            if (p.press.isPressed && (_ghost != null || _moving != null)) OnDrag(pos);
            if (p.press.wasReleasedThisFrame) OnRelease(gui);
        }

        void OnPress(Vector2 pos, Vector2 gui)
        {
            if (DoneRect().Contains(gui))
            {
                Exit();
                return;
            }

            for (int i = 0; i < Defs.Length; i++)
            {
                if (!TrayRect(i).Contains(gui)) continue;
                if (Stored[i] > 0)
                {
                    _newDef = i;
                    _ghost = Defs[i].Build();
                    _ghost.gameObject.SetActive(false);
                    _dragged = true;
                }
                return;
            }

            if (!PointerOnFloor(pos, out var w)) return;
            var c = ToCell(w);
            _moving = _placed.Find(x => x.Cell == c);
            if (_moving != null)
            {
                _from = c;
                _cell = c;
                _dragged = false;
                _pressPos = pos;
            }
        }

        void OnDrag(Vector2 pos)
        {
            if (_moving != null && !_dragged && Vector2.Distance(pos, _pressPos) > 12f) _dragged = true;
            if (!_dragged || !PointerOnFloor(pos, out var w)) return;

            _cell = ToCell(w);
            _valid = IsFree(_cell, _moving);
            Transform t = _ghost != null ? _ghost : _moving.View;
            t.gameObject.SetActive(true);
            t.position = CellCenter(_cell);
            _marker.gameObject.SetActive(true);
            _marker.position = CellCenter(_cell) + Vector3.up * 0.01f;
            _marker.GetComponent<Renderer>().sharedMaterial = _valid ? _ok : _bad;
        }

        void OnRelease(Vector2 gui)
        {
            bool overTray = TrayBarRect().Contains(gui);
            _marker.gameObject.SetActive(false);

            if (_ghost != null)
            {
                if (!overTray && _valid && _ghost.gameObject.activeSelf)
                {
                    Stored[_newDef]--;
                    _placed.Add(new Placed { Def = _newDef, Cell = _cell, View = _ghost });
                    _game.Sfx.Thud();
                }
                else Destroy(_ghost.gameObject);
                _ghost = null;
                _newDef = -1;
            }
            else if (_moving != null)
            {
                if (!_dragged)
                {
                    _moving.Rot = (_moving.Rot + 1) % 4; // a tap turns it
                    _moving.View.rotation = Quaternion.Euler(0f, _moving.Rot * 90f, 0f);
                    _game.Sfx.Click();
                }
                else if (overTray)
                {
                    Stored[_moving.Def]++;
                    Destroy(_moving.View.gameObject);
                    _placed.Remove(_moving);
                    _game.Sfx.Pop();
                }
                else
                {
                    _moving.Cell = _valid ? _cell : _from;
                    _moving.View.position = CellCenter(_moving.Cell);
                    _game.Sfx.Thud();
                }
                _moving = null;
            }
            _valid = false;
        }

        void CancelDrag()
        {
            _marker.gameObject.SetActive(false);
            if (_ghost != null) Destroy(_ghost.gameObject);
            _ghost = null;
            _newDef = -1;
            if (_moving != null) _moving.View.position = CellCenter(_from);
            _moving = null;
        }

        // ================= UI =================

        static float S => Screen.height / 720f;
        static float W => Screen.width / S;
        static Vector2 ToGui(Vector2 screen) => new Vector2(screen.x / S, (Screen.height - screen.y) / S);

        static Rect TrayBarRect() => new Rect(0f, 720f - 150f, W, 150f);

        static Rect TrayRect(int i)
        {
            float size = 84f, gap = 16f;
            float total = Defs.Length * size + (Defs.Length - 1) * gap;
            return new Rect((W - total) / 2f + i * (size + gap), 720f - 132f, size, size);
        }

        static Rect DoneRect() => new Rect(W - 96f, 20f, 76f, 76f);

        void OnGUI()
        {
            if (!Active) return;
            GUI.matrix = Matrix4x4.Scale(new Vector3(S, S, 1f));
            var ui = _game.Ui;

            GUI.DrawTexture(TrayBarRect(), ui.Pill);
            for (int i = 0; i < Defs.Length; i++)
            {
                Rect r = TrayRect(i);
                float a = Stored[i] > 0 ? 1f : 0.3f;
                ui.Circle(r, new Color(1f, 1f, 1f, 0.9f * a));
                ui.Circle(new Rect(r.x + 14, r.y + 14, r.width - 28, r.height - 28), new Color(Defs[i].Icon.r, Defs[i].Icon.g, Defs[i].Icon.b, a));
                if (Stored[i] > 0) ui.Badge(new Vector2(r.xMax - 8, r.y + 8), Stored[i].ToString());
                GUI.Label(new Rect(r.x - 10, r.yMax, r.width + 20, 24), Defs[i].Name, ui.Caption);
            }

            // done: a green round button with a check drawn from two bars
            Rect d = DoneRect();
            ui.Circle(d, new Color(0.30f, 0.72f, 0.40f));
            ui.Check(d);
        }

        // ================= decor builders =================

        static Transform Root(string name) => new GameObject(name).transform;

        static void Part(Transform root, PrimitiveType type, Vector3 pos, Vector3 size, Color c)
        {
            var g = GameObject.CreatePrimitive(type);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(root, false);
            g.transform.localPosition = pos;
            g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = CarryGame.Mat(c);
        }

        static Transform BuildPlant()
        {
            var r = Root("Decor_Plant");
            Part(r, PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(0.42f, 0.18f, 0.42f), new Color(0.80f, 0.45f, 0.30f));
            Part(r, PrimitiveType.Sphere, new Vector3(0f, 0.68f, 0f), new Vector3(0.62f, 0.72f, 0.62f), new Color(0.40f, 0.72f, 0.38f));
            return r;
        }

        static Transform BuildStool()
        {
            var r = Root("Decor_Stool");
            Part(r, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.38f, 0.2f, 0.38f), new Color(0.88f, 0.22f, 0.22f));
            Part(r, PrimitiveType.Cylinder, new Vector3(0f, 0.41f, 0f), new Vector3(0.44f, 0.02f, 0.44f), new Color(0.92f, 0.28f, 0.26f));
            return r;
        }

        static Transform BuildFan()
        {
            var r = Root("Decor_Fan");
            Part(r, PrimitiveType.Cylinder, new Vector3(0f, 0.03f, 0f), new Vector3(0.4f, 0.03f, 0.4f), new Color(0.85f, 0.88f, 0.92f));
            Part(r, PrimitiveType.Cylinder, new Vector3(0f, 0.5f, 0f), new Vector3(0.05f, 0.45f, 0.05f), new Color(0.85f, 0.88f, 0.92f));
            var head = new GameObject("Head").transform;
            head.SetParent(r, false);
            head.localPosition = new Vector3(0f, 1.0f, 0f);
            head.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(head, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.5f, 0.06f, 0.5f), new Color(0.60f, 0.78f, 0.95f));
            return r;
        }

        static Transform BuildRug()
        {
            var r = Root("Decor_Rug");
            Part(r, PrimitiveType.Cube, new Vector3(0f, 0.01f, 0f), new Vector3(0.72f, 0.02f, 0.72f), new Color(0.55f, 0.35f, 0.65f));
            Part(r, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(0.46f, 0.02f, 0.46f), new Color(0.95f, 0.80f, 0.45f));
            return r;
        }

        static Transform BuildLantern()
        {
            var r = Root("Decor_Lantern");
            Part(r, PrimitiveType.Cylinder, new Vector3(0f, 0.03f, 0f), new Vector3(0.3f, 0.03f, 0.3f), new Color(0.25f, 0.22f, 0.22f));
            Part(r, PrimitiveType.Cylinder, new Vector3(0f, 0.6f, 0f), new Vector3(0.04f, 0.6f, 0.04f), new Color(0.25f, 0.22f, 0.22f));
            Part(r, PrimitiveType.Sphere, new Vector3(0f, 1.15f, 0.12f), new Vector3(0.38f, 0.32f, 0.38f), new Color(0.92f, 0.20f, 0.18f));
            Part(r, PrimitiveType.Cylinder, new Vector3(0f, 0.93f, 0.12f), new Vector3(0.04f, 0.06f, 0.04f), new Color(0.98f, 0.80f, 0.25f));
            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(r, false);
            glow.transform.localPosition = new Vector3(0f, 1.1f, 0.12f);
            glow.type = LightType.Point;
            glow.range = 3f;
            glow.intensity = 1.2f;
            glow.color = new Color(1f, 0.45f, 0.30f);
            return r;
        }
    }
}
