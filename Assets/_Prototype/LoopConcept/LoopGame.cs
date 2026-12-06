// PROTOTYPE - NOT FOR PRODUCTION
// Question: Does stocking shelves and tapping to check out over 3-minute days feel relaxing and satisfying enough to keep playing 3+ days?
// Date: 2026-12-07
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TapHoa.Prototype
{
    /// <summary>
    /// The whole loop in one place: builds the stall, runs a 3-minute day, spawns customers,
    /// handles taps, and shows the end-of-day summary. Add it to an empty GameObject and press Play.
    /// </summary>
    public class LoopGame : MonoBehaviour
    {
        // ---- tuning (hardcoded on purpose, it's a prototype) ----
        public float dayLength = 180f;
        public float walkSpeed = 1.6f;
        public float pickSeconds = 0.8f;
        public Vector2 spawnGap = new Vector2(6f, 11f);
        public int startMoney = 20;
        public int packSize = 6;
        public int plantPrice = 150;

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
            new Color(0.62f, 0.86f, 0.62f), new Color(0.98f, 0.75f, 0.55f), new Color(0.70f, 0.75f, 0.98f),
            new Color(0.98f, 0.70f, 0.72f), new Color(0.85f, 0.72f, 0.95f), new Color(0.98f, 0.90f, 0.55f),
        };

        public SoftSfx Sfx { get; private set; }
        public Vector3 DoorPos => new Vector3(4.2f, 0f, -0.2f);
        public Vector3 ExitPos => new Vector3(7.5f, 0f, -0.2f);

        enum Phase { Open, Closing, Summary }

        Phase _phase;
        int _day = 1;
        float _clock;
        float _nextSpawn;
        int _money;
        int _earnedToday, _servedToday;
        bool _hasPlant;
        readonly int[] _backstock = { 6, 6, 6, 6 };

        Camera _cam;
        Light _sun;
        Transform _plantSpot;
        readonly List<Shelf> _shelves = new List<Shelf>();
        readonly List<Blob> _customers = new List<Blob>();
        readonly List<Blob> _queue = new List<Blob>();
        readonly List<Popup> _popups = new List<Popup>();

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
            _money = startMoney;
            Sfx = new SoftSfx(gameObject, 0.06f);
            BuildCameraAndLight();
            BuildStall();
            StartDay();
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
            _cam.transform.position = new Vector3(0.6f, 6.2f, -7.4f);
            _cam.transform.rotation = Quaternion.Euler(38f, 0f, 0f);
            _cam.fieldOfView = 42f;
            _cam.clearFlags = CameraClearFlags.SolidColor;

            // the game owns the only sun: switch off any directional light already in the scene
            foreach (var l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional) l.enabled = false;
            _sun = new GameObject("Sun").AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.45f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        }

        void BuildStall()
        {
            // floor and back wall
            Box("Floor", new Vector3(0.5f, -0.05f, 0.5f), new Vector3(9f, 0.1f, 6f), new Color(0.93f, 0.87f, 0.76f));
            Box("Street", new Vector3(6.5f, -0.06f, -0.2f), new Vector3(4f, 0.1f, 2.2f), new Color(0.72f, 0.72f, 0.74f));
            Box("BackWall", new Vector3(0.5f, 1.4f, 3.05f), new Vector3(9f, 2.8f, 0.1f), new Color(0.97f, 0.93f, 0.84f));
            Box("SideWall", new Vector3(-4f, 1.4f, 0.5f), new Vector3(0.1f, 2.8f, 6f), new Color(0.95f, 0.90f, 0.80f));
            Box("Awning", new Vector3(4.2f, 2.5f, -0.2f), new Vector3(0.6f, 0.12f, 1.8f), new Color(0.35f, 0.70f, 0.55f));

            // three shelves along the back wall, plus a small candy stand by the counter
            Color wood = new Color(0.78f, 0.60f, 0.42f);
            for (int g = 0; g < 3; g++)
                MakeShelf(g, new Vector3(-2.4f + g * 1.75f, 0f, 2.4f), 1f, wood);
            MakeShelf(3, new Vector3(2.9f, 0f, 1.3f), 0.75f, new Color(0.86f, 0.70f, 0.55f));

            // the counter, near the camera, where the player "stands"
            Box("Counter", new Vector3(-1.2f, 0.45f, -1.9f), new Vector3(3.2f, 0.9f, 0.7f), new Color(0.62f, 0.45f, 0.32f));
            Box("CounterTop", new Vector3(-1.2f, 0.92f, -1.9f), new Vector3(3.3f, 0.06f, 0.8f), new Color(0.86f, 0.74f, 0.58f));
            Box("Register", new Vector3(-2.2f, 1.1f, -1.9f), new Vector3(0.5f, 0.3f, 0.4f), new Color(0.45f, 0.50f, 0.55f));

            _plantSpot = new GameObject("PlantSpot").transform;
            _plantSpot.position = new Vector3(0.1f, 0.95f, -1.9f);
        }

        void MakeShelf(int good, Vector3 pos, float scale, Color body)
        {
            var go = new GameObject("Shelf_" + GoodNames[good]);
            go.transform.position = pos;
            var s = go.AddComponent<Shelf>();
            s.Init(good, 6, body);
            go.transform.localScale = Vector3.one * scale;
            s.FillInstant();
            _shelves.Add(s);
        }

        static void Box(string name, Vector3 pos, Vector3 size, Color c)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            Destroy(b.GetComponent<Collider>());
            b.transform.position = pos;
            b.transform.localScale = size;
            b.GetComponent<Renderer>().sharedMaterial = Mat(c);
        }

        // ================= shared helpers used by Shelf and Blob =================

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
                case 0: // cup noodle
                    g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    g.transform.localScale = new Vector3(0.26f, 0.12f, 0.26f) * scale;
                    break;
                case 1: // soda can
                    g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    g.transform.localScale = new Vector3(0.17f, 0.16f, 0.17f) * scale;
                    break;
                case 2: // snack bag
                    g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    g.transform.localScale = new Vector3(0.26f, 0.3f, 0.1f) * scale;
                    break;
                default: // candy
                    g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    g.transform.localScale = Vector3.one * 0.17f * scale;
                    break;
            }
            Destroy(g.GetComponent<Collider>());
            g.GetComponent<Renderer>().sharedMaterial = Mat(GoodColors[good]);
            return g.transform;
        }

        /// <summary>Unity's cylinder is 2 units tall at scale 1, the cube and sphere are 1.</summary>
        public static float GoodHalfHeightFactor(int good) => good <= 1 ? 1f : 0.5f;

        public Shelf RandomShelf() => _shelves[Random.Range(0, _shelves.Count)];

        public Shelf RandomStockedShelf()
        {
            var stocked = _shelves.FindAll(s => s.Count > 0);
            return stocked.Count == 0 ? null : stocked[Random.Range(0, stocked.Count)];
        }

        public void JoinQueue(Blob b)
        {
            _queue.Add(b);
            b.SetQueueSpot(QueueSpot(_queue.Count - 1));
        }

        public void RemoveCustomer(Blob b)
        {
            _customers.Remove(b);
            _queue.Remove(b);
        }

        Vector3 QueueSpot(int i) => new Vector3(-1.6f + i * 0.85f, 0f, -1.1f);

        // ================= the day =================

        void StartDay()
        {
            _phase = Phase.Open;
            _clock = 0f;
            _earnedToday = 0;
            _servedToday = 0;
            _nextSpawn = 2f;
            ApplyDaylight(0f);
        }

        void Update()
        {
            if (_phase != Phase.Summary)
            {
                _clock += Time.deltaTime;
                ApplyDaylight(Mathf.Clamp01(_clock / dayLength));

                if (_phase == Phase.Open)
                {
                    if (_clock >= _nextSpawn && _clock < dayLength - 12f)
                    {
                        SpawnCustomer();
                        _nextSpawn = _clock + Random.Range(spawnGap.x, spawnGap.y);
                    }
                    if (_clock >= dayLength) _phase = Phase.Closing;
                }
                else if (_customers.Count == 0)
                {
                    _phase = Phase.Summary;
                    Sfx.Ting();
                }

                HandleTap();
            }

            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                _popups[i].Age += Time.deltaTime;
                if (_popups[i].Age > 1.2f) _popups.RemoveAt(i);
            }
        }

        void SpawnCustomer()
        {
            var go = new GameObject("Blob");
            go.transform.position = ExitPos + new Vector3(0f, 0f, Random.Range(-0.3f, 0.3f));
            var b = go.AddComponent<Blob>();
            b.Init(this, BlobColors[Random.Range(0, BlobColors.Length)], Random.Range(1, 4));
            _customers.Add(b);
        }

        /// <summary>Morning to evening: the sun drops and warms, the sky turns peach.</summary>
        void ApplyDaylight(float t)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            _sun.color = Color.Lerp(new Color(1f, 0.97f, 0.90f), new Color(1f, 0.62f, 0.38f), k);
            _sun.intensity = Mathf.Lerp(1.15f, 0.6f, k);
            _sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(55f, 14f, k), Mathf.Lerp(-30f, -70f, k), 0f);
            _cam.backgroundColor = Color.Lerp(new Color(0.72f, 0.86f, 0.96f), new Color(0.96f, 0.70f, 0.55f), k);
            RenderSettings.ambientLight = Color.Lerp(new Color(0.62f, 0.62f, 0.66f), new Color(0.55f, 0.45f, 0.48f), k);
        }

        // ================= input =================

        void HandleTap()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

            Ray ray = _cam.ScreenPointToRay(mouse.position.ReadValue());
            if (!Physics.Raycast(ray, out var hit, 100f)) return;

            var blob = hit.collider.GetComponentInParent<Blob>();
            if (blob != null)
            {
                if (blob.ReadyToPay) StartCoroutine(Checkout(blob));
                return;
            }

            var shelf = hit.collider.GetComponentInParent<Shelf>();
            if (shelf != null) Restock(shelf);
        }

        void Restock(Shelf shelf)
        {
            int g = shelf.GoodIndex;
            Vector3 top = shelf.transform.position + Vector3.up * 1.6f;
            if (shelf.IsFull)
            {
                AddPopup(top, "Đầy kệ rồi", new Color(0.4f, 0.4f, 0.4f));
                return;
            }
            if (_backstock[g] <= 0)
            {
                AddPopup(top, "Kho hết " + GoodNames[g].ToLower(), new Color(0.6f, 0.35f, 0.35f));
                return;
            }
            _backstock[g]--;
            shelf.AddItem();
            Sfx.Click();
        }

        IEnumerator Checkout(Blob b)
        {
            int items = b.ItemCount;
            Vector3 at = b.transform.position + Vector3.up * 1.3f;
            _queue.Remove(b);
            for (int i = 0; i < _queue.Count; i++) _queue[i].SetQueueSpot(QueueSpot(i));

            int total = b.Pay();
            _money += total;
            _earnedToday += total;
            _servedToday++;
            Sfx.Ting();
            AddPopup(at, "+" + total + "k", new Color(0.25f, 0.55f, 0.25f));

            for (int i = 0; i < items; i++)
            {
                yield return new WaitForSeconds(0.09f);
                Sfx.Coin();
            }
        }

        void AddPopup(Vector3 world, string text, Color c)
        {
            _popups.Add(new Popup { World = world, Text = text, Color = c });
        }

        // ================= end of day =================

        void BuyPack(int g)
        {
            int cost = GoodCosts[g] * packSize;
            if (_money < cost) return;
            _money -= cost;
            _backstock[g] += packSize;
            Sfx.Click();
        }

        void BuyPlant()
        {
            if (_hasPlant || _money < plantPrice) return;
            _money -= plantPrice;
            _hasPlant = true;
            Sfx.Ting();

            var pot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pot.GetComponent<Collider>());
            pot.transform.position = _plantSpot.position + Vector3.up * 0.12f;
            pot.transform.localScale = new Vector3(0.3f, 0.12f, 0.3f);
            pot.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.80f, 0.45f, 0.30f));

            var leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(leaves.GetComponent<Collider>());
            leaves.transform.position = _plantSpot.position + Vector3.up * 0.45f;
            leaves.transform.localScale = new Vector3(0.45f, 0.5f, 0.45f);
            leaves.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.40f, 0.72f, 0.38f));
        }

        // ================= UI (IMGUI, placeholder) =================

        GUIStyle _label, _small, _big, _popup, _button, _box;

        void EnsureStyles()
        {
            if (_label != null) return;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 20 };
            _label.normal.textColor = new Color(0.22f, 0.18f, 0.16f);
            _small = new GUIStyle(_label) { fontSize = 16 };
            _big = new GUIStyle(_label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _popup = new GUIStyle(_label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 20 };
            _box = new GUIStyle(GUI.skin.box);
            var bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color(1f, 0.97f, 0.90f, 0.92f));
            bg.Apply();
            _box.normal.background = bg;
        }

        void OnGUI()
        {
            EnsureStyles();
            float s = Screen.height / 720f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s;

            // HUD: money and backstock, no countdown
            GUI.Box(new Rect(12, 12, 330, 74), GUIContent.none, _box);
            GUI.Label(new Rect(24, 16, 300, 30), "Ngày " + _day + "    Tiền: " + _money + "k", _label);
            GUI.Label(new Rect(24, 46, 320, 30),
                "Kho: mì " + _backstock[0] + " · nước " + _backstock[1] + " · snack " + _backstock[2] + " · kẹo " + _backstock[3],
                _small);

            foreach (var p in _popups)
            {
                Vector3 sp = _cam.WorldToScreenPoint(p.World + Vector3.up * p.Age * 0.6f);
                if (sp.z < 0f) continue;
                var c = p.Color;
                c.a = 1f - Mathf.Clamp01((p.Age - 0.7f) / 0.5f);
                _popup.normal.textColor = c;
                GUI.Label(new Rect(sp.x / s - 100, (Screen.height - sp.y) / s - 20, 200, 40), p.Text, _popup);
            }

            if (_phase == Phase.Summary) DrawSummary(w);
        }

        void DrawSummary(float w)
        {
            float pw = 520, ph = 470;
            float x = (w - pw) / 2f, y = (720 - ph) / 2f;
            GUI.Box(new Rect(x, y, pw, ph), GUIContent.none, _box);

            GUI.Label(new Rect(x, y + 14, pw, 44), "Hết ngày " + _day + " rồi!", _big);
            GUI.Label(new Rect(x + 40, y + 70, pw - 80, 28), "Hôm nay bán được: " + _earnedToday + "k", _label);
            GUI.Label(new Rect(x + 40, y + 98, pw - 80, 28), "Khách đã ghé mua: " + _servedToday, _label);
            GUI.Label(new Rect(x + 40, y + 126, pw - 80, 28), "Tiền trong két: " + _money + "k", _label);

            GUI.Label(new Rect(x + 40, y + 166, pw - 80, 28), "Nhập hàng (mỗi lần " + packSize + " cái):", _label);
            for (int g = 0; g < 4; g++)
            {
                int cost = GoodCosts[g] * packSize;
                float bx = x + 40 + (g % 2) * 225, by = y + 198 + (g / 2) * 48;
                GUI.enabled = _money >= cost;
                if (GUI.Button(new Rect(bx, by, 215, 40), GoodNames[g] + " (" + _backstock[g] + ")  -" + cost + "k", _button))
                    BuyPack(g);
                GUI.enabled = true;
            }

            float py = y + 310;
            if (_hasPlant)
            {
                GUI.Label(new Rect(x + 40, py + 8, pw - 80, 28), "Chậu cây đã nằm trên quầy rồi nè.", _label);
            }
            else
            {
                GUI.enabled = _money >= plantPrice;
                string plantText = _money >= plantPrice
                    ? "Mua chậu cây cho quầy  -" + plantPrice + "k"
                    : "Chậu cây cho quầy: còn thiếu " + (plantPrice - _money) + "k";
                if (GUI.Button(new Rect(x + 40, py, pw - 80, 44), plantText, _button)) BuyPlant();
                GUI.enabled = true;
            }

            if (GUI.Button(new Rect(x + 140, y + ph - 70, pw - 280, 50), "Mở cửa ngày mới", _button))
            {
                _day++;
                Sfx.Click();
                StartDay();
            }
        }
    }
}
