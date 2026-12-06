// PROTOTYPE - NOT FOR PRODUCTION
// Question: Is walking a shopkeeper around, ordering stock any time, carrying boxes to shelves and serving at the counter, with no day-end break, more engaging than tapping, while staying calm?
// Date: 2026-12-07
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace TapHoa.Prototype.Carry
{
    /// <summary>
    /// Prototype 2. Builds the stall, runs a looping day and night with no break, spawns customers,
    /// and owns the floor zones: computer (order goods, buy decor), drop area and cashier spot.
    /// UI: money pill, floating joystick, the computer panel while standing at it, and the decorate button.
    /// </summary>
    public class CarryGame : MonoBehaviour
    {
        // ---- tuning (hardcoded on purpose, it's a prototype) ----
        public float cycleSeconds = 240f;
        public float walkSpeed = 1.6f;
        public float pickSeconds = 0.8f;
        public Vector2 spawnGap = new Vector2(5f, 9f);
        public int startMoney = 60;
        public int boxSize = 6;
        public float deliverySeconds = 3.5f;
        public float checkoutSeconds = 0.45f;

        // goods: 0 mì gói, 1 nước ngọt, 2 snack, 3 kẹo (prices in nghìn đồng)
        public static readonly string[] GoodNames = { "Mì gói", "Nước ngọt", "Snack", "Kẹo" };
        public static readonly int[] GoodPrices = { 5, 10, 6, 2 };
        public static readonly int[] GoodCosts = { 3, 6, 4, 1 };
        public static readonly Color[] GoodColors =
        {
            new Color(0.98f, 0.82f, 0.30f),
            new Color(0.90f, 0.30f, 0.30f),
            new Color(0.35f, 0.65f, 0.95f),
            new Color(0.95f, 0.55f, 0.80f),
        };

        static readonly Color[] BlobColors =
        {
            new Color(0.62f, 0.86f, 0.62f), new Color(0.98f, 0.75f, 0.55f), new Color(0.85f, 0.72f, 0.95f),
            new Color(0.98f, 0.70f, 0.72f), new Color(0.98f, 0.90f, 0.55f), new Color(0.65f, 0.85f, 0.85f),
        };

        public SoftSfx Sfx { get; private set; }
        public Vector3 DoorPos => new Vector3(4.6f, 0f, -0.2f);
        public Vector3 ExitPos => new Vector3(8.0f, 0f, -0.2f);
        public readonly List<Shelf> Shelves = new List<Shelf>();
        public readonly List<Box> GroundBoxes = new List<Box>();

        /// <summary>Shared drawing helpers. Only touch this from OnGUI.</summary>
        public UiKit Ui => _ui ??= new UiKit();

        int _money;
        float _clock;
        float _nextSpawn;
        float _checkoutTimer;
        float _moneyPunch;
        float _decorPunch;
        int _tab; // computer panel: 0 goods, 1 decor

        Camera _cam;
        Light _sun, _lamp;
        Player _player;
        DecorMode _decor;
        UiKit _ui;
        Zone _cashier, _computer, _drop;
        Transform _guide;
        int _guideStep;
        readonly List<Customer> _customers = new List<Customer>();
        readonly List<Customer> _queue = new List<Customer>();
        readonly List<Popup> _popups = new List<Popup>();
        readonly List<(float at, int good)> _deliveries = new List<(float, int)>();

        static readonly Dictionary<Color, Material> MatCache = new Dictionary<Color, Material>();

        class Popup
        {
            public Vector3 World;
            public string Text;
            public float Age;
            public Color Color;
        }

        // ================= setup =================

        void Awake()
        {
            MatCache.Clear();
            Time.timeScale = 1f;
            _money = startMoney;
            Sfx = new SoftSfx(gameObject, 0.06f);
            BuildCameraAndLight();
            BuildStall();
            BuildZones();

            _player = new GameObject("Player").AddComponent<Player>();
            _player.transform.position = new Vector3(-1.2f, 0f, -2.7f);
            _player.Init(this, new Color(1f, 0.86f, 0.70f));

            _decor = gameObject.AddComponent<DecorMode>();
            _decor.Init(this, _cam);

            // one box already waiting at the door: the first thing to walk to, no tutorial text
            SpawnBox(0, 0);

            _guide = Piece(PrimitiveType.Cube, Vector3.zero, Vector3.one * 0.22f, new Color(1f, 0.85f, 0.25f)).transform;
            _guide.rotation = Quaternion.Euler(45f, 0f, 45f);

            _clock = cycleSeconds * 0.04f;
            _nextSpawn = _clock + 4f;
            CameraFollow(1f);
        }

        void BuildCameraAndLight()
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                _cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            _cam.fieldOfView = 40f;
            _cam.clearFlags = CameraClearFlags.SolidColor;

            foreach (var l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional) l.enabled = false;
            _sun = new GameObject("Sun").AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.45f;

            // a warm ceiling lamp that matters at night
            _lamp = new GameObject("Lamp").AddComponent<Light>();
            _lamp.type = LightType.Point;
            _lamp.transform.position = new Vector3(0.3f, 2.6f, 0.2f);
            _lamp.range = 10f;
            _lamp.color = new Color(1f, 0.78f, 0.50f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        }

        void BuildStall()
        {
            // floor and street are solid so gravity keeps the shopkeeper down
            Piece(PrimitiveType.Cube, new Vector3(0.5f, -0.05f, 0f), new Vector3(9f, 0.1f, 7f), new Color(0.93f, 0.87f, 0.76f), true);
            Piece(PrimitiveType.Cube, new Vector3(6.75f, -0.06f, -0.2f), new Vector3(3.5f, 0.1f, 2f), new Color(0.72f, 0.72f, 0.74f), true);
            Piece(PrimitiveType.Cube, new Vector3(0.5f, 1.4f, 3.55f), new Vector3(9f, 2.8f, 0.1f), new Color(0.97f, 0.93f, 0.84f), true);
            // the side wall is cut low so it never hides the shop from the camera
            Piece(PrimitiveType.Cube, new Vector3(-4.05f, 0.3f, 0f), new Vector3(0.1f, 0.6f, 7f), new Color(0.95f, 0.90f, 0.80f), true);
            Piece(PrimitiveType.Cube, new Vector3(5.0f, 2.5f, -0.2f), new Vector3(0.6f, 0.12f, 2f), new Color(0.35f, 0.70f, 0.55f));

            // invisible walls keep the shopkeeper on the floor and the street
            Wall(new Vector3(0.5f, 1f, -3.55f), new Vector3(9f, 2f, 0.1f));
            Wall(new Vector3(-4.05f, 1f, 0f), new Vector3(0.1f, 2f, 7f));
            Wall(new Vector3(5.05f, 1f, -2.35f), new Vector3(0.1f, 2f, 2.3f));
            Wall(new Vector3(5.05f, 1f, 2.15f), new Vector3(0.1f, 2f, 2.7f));
            Wall(new Vector3(6.75f, 1f, -1.25f), new Vector3(3.5f, 2f, 0.1f));
            Wall(new Vector3(6.75f, 1f, 0.85f), new Vector3(3.5f, 2f, 0.1f));
            Wall(new Vector3(8.5f, 1f, -0.2f), new Vector3(0.1f, 2f, 2.2f));

            Color wood = new Color(0.78f, 0.60f, 0.42f);
            for (int g = 0; g < 3; g++)
                MakeShelf(g, new Vector3(-2.4f + g * 1.75f, 0f, 2.9f), 1f, wood, 3);
            MakeShelf(3, new Vector3(2.9f, 0f, 1.8f), 0.75f, new Color(0.86f, 0.70f, 0.55f), 3);

            // counter with the register; the shopkeeper serves from behind it
            Piece(PrimitiveType.Cube, new Vector3(-1.2f, 0.45f, -1.6f), new Vector3(3.2f, 0.9f, 0.7f), new Color(0.62f, 0.45f, 0.32f), true);
            Piece(PrimitiveType.Cube, new Vector3(-1.2f, 0.92f, -1.6f), new Vector3(3.3f, 0.06f, 0.8f), new Color(0.86f, 0.74f, 0.58f));
            Piece(PrimitiveType.Cube, new Vector3(-1.2f, 1.1f, -1.6f), new Vector3(0.5f, 0.3f, 0.4f), new Color(0.45f, 0.50f, 0.55f));

            // the computer desk: order goods and buy decor here
            Piece(PrimitiveType.Cube, new Vector3(-3.45f, 0.35f, -3.15f), new Vector3(0.9f, 0.7f, 0.55f), new Color(0.62f, 0.45f, 0.32f), true);
            Piece(PrimitiveType.Cube, new Vector3(-3.45f, 0.74f, -3.25f), new Vector3(0.18f, 0.08f, 0.14f), new Color(0.25f, 0.25f, 0.28f));
            Piece(PrimitiveType.Cube, new Vector3(-3.45f, 1.0f, -3.28f), new Vector3(0.6f, 0.4f, 0.05f), new Color(0.25f, 0.25f, 0.28f));
            Piece(PrimitiveType.Cube, new Vector3(-3.45f, 1.0f, -3.25f), new Vector3(0.52f, 0.32f, 0.02f), new Color(0.55f, 0.80f, 0.95f));
            Piece(PrimitiveType.Cube, new Vector3(-3.45f, 0.71f, -3.0f), new Vector3(0.45f, 0.02f, 0.15f), new Color(0.85f, 0.85f, 0.85f));
        }

        void BuildZones()
        {
            _cashier = MakeZone("Cashier", new Vector3(-1.2f, 0f, -2.6f), 0.6f, new Color(0.85f, 0.95f, 0.85f), new Color(0.45f, 0.78f, 0.45f));
            _computer = MakeZone("Computer", new Vector3(-3.4f, 0f, -2.4f), 0.55f, new Color(0.85f, 0.90f, 1f), new Color(0.45f, 0.60f, 0.95f));
            _drop = MakeZone("Drop", new Vector3(3.8f, 0f, -2.4f), 0.95f, new Color(0.90f, 0.84f, 0.74f), new Color(0.90f, 0.84f, 0.74f));
        }

        Zone MakeZone(string name, Vector3 pos, float radius, Color ring, Color fill)
        {
            var z = new GameObject(name).AddComponent<Zone>();
            z.transform.position = pos;
            z.Init(radius, ring, fill);
            return z;
        }

        void MakeShelf(int good, Vector3 pos, float scale, Color body, int startItems)
        {
            var go = new GameObject("Shelf_" + good);
            go.transform.position = pos;
            var s = go.AddComponent<Shelf>();
            s.Init(good, 6, body);
            go.transform.localScale = Vector3.one * scale;
            for (int i = 0; i < startItems; i++) s.AddItem();
            Shelves.Add(s);
        }

        static GameObject Piece(PrimitiveType type, Vector3 pos, Vector3 size, Color c, bool solid = false)
        {
            var b = GameObject.CreatePrimitive(type);
            if (!solid) Destroy(b.GetComponent<Collider>());
            b.transform.position = pos;
            b.transform.localScale = size;
            b.GetComponent<Renderer>().sharedMaterial = Mat(c);
            return b;
        }

        static void Wall(Vector3 pos, Vector3 size)
        {
            var w = new GameObject("InvisibleWall").AddComponent<BoxCollider>();
            w.transform.position = pos;
            w.size = size;
        }

        // ================= shared helpers =================

        /// <summary>One cached URP Lit material per colour.</summary>
        public static Material Mat(Color c)
        {
            if (MatCache.TryGetValue(c, out var m)) return m;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(shader);
            m.SetColor("_BaseColor", c);
            m.color = c;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            MatCache[c] = m;
            return m;
        }

        /// <summary>A coloured block standing in for one item of a good.</summary>
        public static Transform MakeGoodView(int good, float scale)
        {
            GameObject g;
            switch (good)
            {
                case 0:
                    g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    g.transform.localScale = new Vector3(0.26f, 0.12f, 0.26f) * scale;
                    break;
                case 1:
                    g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    g.transform.localScale = new Vector3(0.17f, 0.16f, 0.17f) * scale;
                    break;
                case 2:
                    g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    g.transform.localScale = new Vector3(0.26f, 0.3f, 0.1f) * scale;
                    break;
                default:
                    g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    g.transform.localScale = Vector3.one * 0.17f * scale;
                    break;
            }
            Destroy(g.GetComponent<Collider>());
            g.GetComponent<Renderer>().sharedMaterial = Mat(GoodColors[good]);
            return g.transform;
        }

        public static float GoodHalfHeightFactor(int good) => good <= 1 ? 1f : 0.5f;

        public static float Flat(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        public Shelf RandomShelf() => Shelves[Random.Range(0, Shelves.Count)];

        public Shelf RandomStockedShelf()
        {
            var stocked = Shelves.FindAll(s => s.Count > 0);
            return stocked.Count == 0 ? null : stocked[Random.Range(0, stocked.Count)];
        }

        public void JoinQueue(Customer c)
        {
            _queue.Add(c);
            c.SetQueueSpot(QueueSpot(_queue.Count - 1));
        }

        public void RemoveCustomer(Customer c)
        {
            _customers.Remove(c);
            _queue.Remove(c);
        }

        Vector3 QueueSpot(int i) => new Vector3(-1.2f + i * 0.85f, 0f, -0.85f);

        public void OnBoxPicked()
        {
            if (_guideStep == 0) _guideStep = 1;
        }

        public void OnBoxEmptied()
        {
            if (_guideStep == 1) _guideStep = 2;
        }

        // ================= loop =================

        void Update()
        {
            if (_decor.Active)
            {
                _player.MoveInput = Vector2.zero;
                return; // time is paused while decorating
            }

            _clock += Time.deltaTime;
            float t = (_clock % cycleSeconds) / cycleSeconds;
            float night = ApplyDaylight(t);

            if (_clock >= _nextSpawn)
            {
                SpawnCustomer();
                float gap = Random.Range(spawnGap.x, spawnGap.y) * (night > 0.5f ? 1.7f : 1f);
                _nextSpawn = _clock + gap;
            }

            UpdatePointer();
            UpdateDeliveries();
            UpdateCashier();
            _computer.Highlight(AtComputer);
            UpdateGuide();

            _moneyPunch = Mathf.Max(0f, _moneyPunch - Time.deltaTime * 4f);
            _decorPunch = Mathf.Max(0f, _decorPunch - Time.deltaTime * 3f);
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                _popups[i].Age += Time.deltaTime;
                if (_popups[i].Age > 1.1f) _popups.RemoveAt(i);
            }
        }

        void LateUpdate() => CameraFollow(5f * Time.unscaledDeltaTime);

        /// <summary>Play: a close 3/4 view that follows the shopkeeper. Decorate: a high view of the whole shop.</summary>
        void CameraFollow(float k)
        {
            Vector3 pos;
            Quaternion rot;
            if (_decor != null && _decor.Active)
            {
                pos = new Vector3(1.6f, 12.5f, -5.6f);
                rot = Quaternion.Euler(64f, 0f, 0f);
            }
            else
            {
                Vector3 p = _player.transform.position;
                pos = new Vector3(Mathf.Clamp(p.x, -2f, 5f), 6.6f, Mathf.Clamp(p.z, -2.8f, 1.8f) - 5.4f);
                rot = Quaternion.Euler(50f, 0f, 0f);
            }
            _cam.transform.position = Vector3.Lerp(_cam.transform.position, pos, k);
            _cam.transform.rotation = Quaternion.Slerp(_cam.transform.rotation, rot, k);
        }

        void SpawnCustomer()
        {
            var go = new GameObject("Customer");
            go.transform.position = ExitPos + new Vector3(0f, 0f, Random.Range(-0.3f, 0.3f));
            var c = go.AddComponent<Customer>();
            c.Init(this, BlobColors[Random.Range(0, BlobColors.Length)], Random.Range(1, 4));
            _customers.Add(c);
        }

        void UpdateCashier()
        {
            bool on = _cashier.Contains(_player.transform.position);
            _cashier.Highlight(on);
            bool ready = on && _queue.Count > 0 && _queue[0].ReadyToPay;
            _checkoutTimer = ready ? _checkoutTimer + Time.deltaTime : 0f;
            _cashier.SetFill(_checkoutTimer / checkoutSeconds);
            if (_checkoutTimer < checkoutSeconds) return;

            _checkoutTimer = 0f;
            var c = _queue[0];
            _queue.RemoveAt(0);
            for (int i = 0; i < _queue.Count; i++) _queue[i].SetQueueSpot(QueueSpot(i));

            int items = c.ItemCount;
            int total = c.Pay();
            AddMoney(total);
            Sfx.Ting();
            for (int i = 0; i < Mathf.Min(items, 3); i++) Invoke(nameof(CoinSound), 0.08f * (i + 1));
            AddPopup(c.transform.position + Vector3.up * 1.2f, "+" + total, new Color(0.25f, 0.55f, 0.25f));
            if (_guideStep == 2) _guideStep = 3;
        }

        void CoinSound() => Sfx.Coin();

        void AddMoney(int amount)
        {
            _money += amount;
            _moneyPunch = 1f;
        }

        // ---- the computer: order goods, buy decor ----

        bool AtComputer => _computer.Contains(_player.transform.position);

        bool CanOrder(int g) => _money >= GoodCosts[g] * boxSize;

        void Order(int g)
        {
            if (!CanOrder(g)) return;
            AddMoney(-GoodCosts[g] * boxSize);
            Sfx.Click();
            _deliveries.Add((_clock + deliverySeconds, g));
            if (_guideStep == 3) _guideStep = 4;
        }

        void BuyDecor(int d)
        {
            int price = DecorMode.Defs[d].Price;
            if (_money < price) return;
            AddMoney(-price);
            _decor.Stored[d]++;
            _decorPunch = 1f;
            Sfx.Ting();
        }

        void UpdateDeliveries()
        {
            for (int i = _deliveries.Count - 1; i >= 0; i--)
            {
                if (_clock < _deliveries[i].at) continue;
                int slot = FreeDropSlot();
                if (slot < 0) return; // the door is full; it waits
                SpawnBox(_deliveries[i].good, slot);
                _deliveries.RemoveAt(i);
            }
        }

        int FreeDropSlot()
        {
            for (int s = 0; s < 6; s++)
            {
                Vector3 p = DropSlot(s);
                if (!GroundBoxes.Exists(b => Flat(b.transform.position, p) < 0.2f)) return s;
            }
            return -1;
        }

        Vector3 DropSlot(int s) => _drop.transform.position + new Vector3((s % 3 - 1) * 0.55f, 0f, (s / 3 - 0.5f) * 0.6f);

        void SpawnBox(int good, int slot)
        {
            var b = new GameObject("Box").AddComponent<Box>();
            b.Init(good, boxSize);
            b.transform.position = DropSlot(slot) + Vector3.up * 4f;
            GroundBoxes.Add(b);
            StartCoroutine(b.DropIn(DropSlot(slot), Sfx));
        }

        // ---- guide: a bobbing marker instead of tutorial text ----

        void UpdateGuide()
        {
            Vector3? target = null;
            switch (_guideStep)
            {
                case 0:
                    if (GroundBoxes.Count > 0) target = GroundBoxes[0].transform.position + Vector3.up * 0.9f;
                    break;
                case 1:
                    if (_player.Carried.Count > 0)
                    {
                        int g = _player.Carried[0].Good;
                        var s = Shelves.Find(x => x.GoodIndex == g);
                        target = s.transform.position + Vector3.up * 1.9f;
                    }
                    break;
                case 2:
                    target = _cashier.transform.position + Vector3.up * 0.9f;
                    break;
                case 3:
                    target = _computer.transform.position + Vector3.up * 0.9f;
                    break;
            }

            _guide.gameObject.SetActive(target.HasValue);
            if (target.HasValue)
            {
                _guide.position = target.Value + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.25f;
                _guide.Rotate(Vector3.up, 120f * Time.deltaTime, Space.World);
            }
        }

        // ---- day and night, cosmetic only ----

        static readonly float[] LightKeys = { 0f, 0.45f, 0.62f, 0.76f, 0.92f, 1f };
        static readonly Color[] SunColors =
        {
            new Color(1f, 0.96f, 0.88f), new Color(1f, 0.90f, 0.75f), new Color(1f, 0.60f, 0.38f),
            new Color(0.45f, 0.50f, 0.80f), new Color(0.45f, 0.50f, 0.80f), new Color(1f, 0.96f, 0.88f),
        };
        static readonly Color[] SkyColors =
        {
            new Color(0.72f, 0.86f, 0.96f), new Color(0.80f, 0.86f, 0.92f), new Color(0.96f, 0.70f, 0.55f),
            new Color(0.12f, 0.14f, 0.25f), new Color(0.12f, 0.14f, 0.25f), new Color(0.72f, 0.86f, 0.96f),
        };
        static readonly Color[] AmbColors =
        {
            new Color(0.62f, 0.62f, 0.66f), new Color(0.62f, 0.60f, 0.60f), new Color(0.55f, 0.45f, 0.48f),
            new Color(0.20f, 0.22f, 0.32f), new Color(0.20f, 0.22f, 0.32f), new Color(0.62f, 0.62f, 0.66f),
        };
        static readonly float[] SunPower = { 1.15f, 1.0f, 0.6f, 0.15f, 0.15f, 1.15f };
        static readonly float[] SunPitch = { 55f, 45f, 15f, 30f, 30f, 55f };
        static readonly float[] Night = { 0f, 0f, 0.3f, 1f, 1f, 0f };

        /// <summary>Applies the light for cycle position t (0..1) and returns how much it is night (0..1).</summary>
        float ApplyDaylight(float t)
        {
            int i = 0;
            while (i < LightKeys.Length - 2 && t > LightKeys[i + 1]) i++;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LightKeys[i], LightKeys[i + 1], t));

            _sun.color = Color.Lerp(SunColors[i], SunColors[i + 1], k);
            _sun.intensity = Mathf.Lerp(SunPower[i], SunPower[i + 1], k);
            _sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(SunPitch[i], SunPitch[i + 1], k), -40f, 0f);
            _cam.backgroundColor = Color.Lerp(SkyColors[i], SkyColors[i + 1], k);
            RenderSettings.ambientLight = Color.Lerp(AmbColors[i], AmbColors[i + 1], k);
            float night = Mathf.Lerp(Night[i], Night[i + 1], k);
            _lamp.intensity = night * 3f;
            return night;
        }

        // ================= input: floating joystick and the decorate button =================

        bool _joyActive;
        Vector2 _joyOrigin, _joyKnob;

        static float S => Screen.height / 720f;
        static float W => Screen.width / S;
        float JoyRadius => 60f * S;
        static Vector2 ToGui(Vector2 screen) => new Vector2(screen.x / S, (Screen.height - screen.y) / S);

        static Rect DecorButtonRect() => new Rect(W - 104f, 720f - 124f, 84f, 84f);

        static Rect PanelRect() => new Rect((W - 560f) / 2f, 720f - 250f, 560f, 230f);

        static Rect TabRect(int i)
        {
            var p = PanelRect();
            return new Rect(p.x + 16 + i * 148, p.y + 12, 140, 38);
        }

        static Rect ItemRect(int i, int count)
        {
            var p = PanelRect();
            float size = 82f, gap = 18f;
            float total = count * size + (count - 1) * gap;
            return new Rect(p.x + (p.width - total) / 2f + i * (size + gap), p.y + 66, size, size);
        }

        void UpdatePointer()
        {
            _player.MoveInput = Vector2.zero;
            var p = Pointer.current;
            if (p == null) return;
            Vector2 pos = p.position.ReadValue();
            Vector2 gui = ToGui(pos);

            if (p.press.wasPressedThisFrame)
            {
                if (DecorButtonRect().Contains(gui))
                {
                    _joyActive = false;
                    _decor.Enter();
                    return;
                }
                if (!(AtComputer && PanelRect().Contains(gui)))
                {
                    _joyActive = true;
                    _joyOrigin = pos;
                }
            }
            if (_joyActive && p.press.isPressed)
            {
                Vector2 d = Vector2.ClampMagnitude(pos - _joyOrigin, JoyRadius);
                _joyKnob = d;
                _player.MoveInput = d / JoyRadius;
            }
            if (!p.press.isPressed) _joyActive = false;
        }

        // ================= UI (IMGUI placeholder, kept minimal) =================

        void OnGUI()
        {
            var ui = Ui;
            GUI.matrix = Matrix4x4.Scale(new Vector3(S, S, 1f));

            // money pill, top left: coin and number only
            float punch = 1f + _moneyPunch * 0.12f;
            GUI.DrawTexture(new Rect(16, 16, 170, 52), ui.Pill);
            ui.Coin(24, 22, 40 * punch);
            GUI.Label(new Rect(74, 16, 120, 52), _money.ToString(), ui.Number);

            if (_decor.Active) return;

            foreach (var p in _popups)
            {
                Vector3 sp = _cam.WorldToScreenPoint(p.World + Vector3.up * p.Age * 0.6f);
                if (sp.z < 0f) continue;
                var c = p.Color;
                c.a = 1f - Mathf.Clamp01((p.Age - 0.6f) / 0.5f);
                ui.Popup.normal.textColor = c;
                GUI.Label(new Rect(sp.x / S - 80, (Screen.height - sp.y) / S - 20, 160, 40), p.Text, ui.Popup);
            }

            if (AtComputer) DrawComputer(ui);

            // decorate button, bottom right, with a count of items waiting to be placed
            Rect db = DecorButtonRect();
            float dp = _decorPunch * 10f;
            Rect dbp = new Rect(db.x - dp / 2, db.y - dp / 2, db.width + dp, db.height + dp);
            ui.Circle(dbp, new Color(1f, 0.97f, 0.90f, 0.95f));
            ui.PlantIcon(dbp);
            if (_decor.StoredTotal > 0) ui.Badge(new Vector2(db.xMax - 8, db.y + 8), _decor.StoredTotal.ToString());

            if (_joyActive)
            {
                Vector2 o = ToGui(_joyOrigin);
                Vector2 k = o + new Vector2(_joyKnob.x, -_joyKnob.y) / S;
                float R = JoyRadius / S;
                ui.Circle(new Rect(o.x - R, o.y - R, R * 2, R * 2), new Color(1f, 1f, 1f, 0.22f));
                ui.Circle(new Rect(k.x - 26, k.y - 26, 52, 52), new Color(1f, 1f, 1f, 0.7f));
            }
        }

        void DrawComputer(UiKit ui)
        {
            Rect panel = PanelRect();
            ui.Box(panel, new Color(0.16f, 0.18f, 0.24f, 0.88f));

            string[] tabs = { "Nhập hàng", "Trang trí" };
            for (int i = 0; i < 2; i++)
            {
                Rect r = TabRect(i);
                ui.Box(r, i == _tab ? new Color(0.45f, 0.60f, 0.95f) : new Color(1f, 1f, 1f, 0.12f));
                GUI.Label(r, tabs[i], ui.Tab);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) _tab = i;
            }

            int count = _tab == 0 ? GoodNames.Length : DecorMode.Defs.Length;
            for (int i = 0; i < count; i++)
            {
                Rect r = ItemRect(i, count);
                string name = _tab == 0 ? GoodNames[i] : DecorMode.Defs[i].Name;
                Color icon = _tab == 0 ? GoodColors[i] : DecorMode.Defs[i].Icon;
                int price = _tab == 0 ? GoodCosts[i] * boxSize : DecorMode.Defs[i].Price;
                float a = _money >= price ? 1f : 0.35f;

                ui.Circle(r, new Color(1f, 1f, 1f, 0.9f * a));
                ui.Circle(new Rect(r.x + 12, r.y + 12, r.width - 24, r.height - 24), new Color(icon.r, icon.g, icon.b, a));
                GUI.Label(new Rect(r.x - 12, r.yMax + 2, r.width + 24, 24), name, ui.Caption);

                Rect pr = new Rect(r.x + 6, r.yMax + 28, r.width - 12, 26);
                ui.Coin(pr.x + 2, pr.y + 3, 20);
                GUI.Label(new Rect(pr.x + 20, pr.y, pr.width - 20, 26), price.ToString(), ui.Small);

                if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    if (_tab == 0) Order(i);
                    else BuyDecor(i);
                }
            }
        }

        void AddPopup(Vector3 world, string text, Color c)
        {
            _popups.Add(new Popup { World = world, Text = text, Color = c });
        }
    }
}
