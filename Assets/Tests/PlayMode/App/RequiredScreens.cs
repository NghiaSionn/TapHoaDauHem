using System.Collections.Generic;
using System.Linq;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TapHoa.Tests.PlayMode.App
{
    /// <summary>The decor in the shop, the HUD, the computer panel and the decorate screen, without pictures.</summary>
    /// <example><code>RequiredScreens.AddTo(root, metrics.transform, _created);</code></example>
    internal static class RequiredScreens
    {
        /// <summary>
        /// Creates the views and puts them into the fields of <paramref name="root"/>. The screens go under
        /// <paramref name="ui"/>, which a test destroys together with them.
        /// </summary>
        public static void AddTo(GameRoot root, Transform ui, List<Object> created)
        {
            RequiredViews.SetField(root, "_decorView", CreateDecor(created));
            RequiredViews.SetField(root, "_decorGridView", CreateGrid(created));
            RequiredViews.SetField(root, "_hudView", CreateHud(ui));
            RequiredViews.SetField(root, "_panelView", CreatePanel(ui));
            RequiredViews.SetField(root, "_decorUiView", CreateDecorScreen(ui));
            RequiredViews.SetField(root, "_guideArrowView", CreateGuideArrow(ui));
            RequiredViews.SetField(root, "_flyView", CreateFly(ui));
            RequiredViews.SetField(root, "_speechView", CreateSpeech(ui));
            RequiredViews.SetField(root, "_thoughtView", CreateThoughts(ui));
            RequiredViews.SetField(root, "_regularsAsset", CreateEmpty<RegularsAsset>(created));
            RequiredViews.SetField(root, "_funnyGuestsAsset", CreateEmpty<FunnyGuestsAsset>(created));
            RequiredViews.SetField(root, "_photoCameraView", CreatePhotoCamera(created));
            RequiredViews.SetField(root, "_photoScreenView", CreatePhotoScreen(ui));
            RequiredViews.SetField(root, "_fallenGoodsView", CreateFallenGoods(created));
            RequiredViews.SetField(root, "_shopLighting", CreateLighting(created));
            RequiredViews.SetField(root, "_laundryView", CreateLaundry(created));
            RequiredViews.SetField(root, "_alleyView", CreateAlley(created));
            RequiredViews.SetField(root, "_houseView", CreateHouse(created));
            RequiredViews.SetField(root, "_shopSizeView", CreateShopSize(created));
            RequiredViews.SetField(root, "_coverView", CreateCover(ui));
            RequiredViews.SetField(root, "_settingsView", CreateSettings(ui));
            RequiredViews.SetField(root, "_giftView", CreateGifts(ui));
            RequiredViews.SetField(root, "_errandView", CreateErrand(ui));
            RequiredViews.SetField(root, "_levelView", CreateLevel(ui));
            RequiredViews.SetField(root, "_bookView", CreateBook(ui));
            RequiredViews.SetField(root, "_ledgerView", CreateLedger(ui));
            RequiredViews.SetField(root, "_helperView", CreateHelpers(created));
            RequiredViews.SetField(root, "_stockerView", CreateStocker(created));
            RequiredViews.SetField(root, "_litterView", CreateLitter(created));
            RequiredViews.SetField(root, "_cleanerView", CreateCleaner(created));
            RequiredViews.SetField(root, "_thiefView", CreateThief(created));
            RequiredViews.SetField(root, "_callView", CreateCall(created));
            RequiredViews.SetField(root, "_festivalView", CreateFestivals(created));
            RequiredViews.SetField(root, "_starsView", CreateStars(created, ui));
            RequiredViews.SetField(root, "_shopLookView", CreateShopLook(created));
            RequiredViews.SetField(root, "_lookScreenView", CreateLookScreen(ui));
            RequiredViews.SetField(root, "_audio", CreateAudio(created));
        }

        private static DecorView CreateDecor(List<Object> created)
        {
            var view = new GameObject("Decor").AddComponent<DecorView>();
            created.Add(view.gameObject);
            Fill(view, view.transform, "_template", "_ghost", "_outline", "_ghostShadow");
            return view;
        }

        private static DecorGridView CreateGrid(List<Object> created)
        {
            var view = new GameObject("Decor Grid").AddComponent<DecorGridView>();
            created.Add(view.gameObject);
            Fill(view, view.transform, "_lines");
            RequiredViews.SetField(view, "_cells", Many<SpriteRenderer>(4, view.transform));
            FillSprites(view, "_plain", "_striped");
            return view;
        }

        private static HudView CreateHud(Transform ui)
        {
            HudView view = Screen<HudView>("Hud", ui);
            Fill(
                view, view.transform, "_pill", "_money", "_decorate", "_decorateBody", "_dot", "_dotCount", "_coin",
                "_notice");
            var texts = Enumerable.Range(0, MoneyDisplay.MostActive)
                .Select(i => (TMP_Text)Part<TextMeshProUGUI>("Plus " + i, view.transform)).ToArray();
            RequiredViews.SetField(view, "_plusTexts", texts);
            var notice = view.GetComponentInChildren<NoticeView>(true);
            Fill(notice, notice.transform, "_pill", "_words");
            RequiredViews.SetField(notice, "_texts", ScriptableObject.CreateInstance<UiTextAsset>());
            return view;
        }

        private static DecorUiView CreateDecorScreen(Transform ui)
        {
            DecorUiView view = Screen<DecorUiView>("Decor Screen", ui);
            Fill(view, view.transform, "_tray", "_slotTemplate", "_emptyPicture", "_exit", "_rotate", "_stow");
            RequiredViews.SetField(view, "_canvas", view.GetComponent<Canvas>());
            var slot = view.GetComponentInChildren<TraySlot>(true);
            Fill(slot, slot.transform, "_icon", "_badge", "_count", "_ring");
            return view;
        }

        private static PanelView CreatePanel(Transform ui)
        {
            PanelView view = Screen<PanelView>("Panel", ui);
            Fill(
                view, view.transform, "_back", "_panel", "_goodsTab", "_decorTab", "_close", "_counter", "_counterText",
                "_gear", "_scroll", "_cellTemplate", "_packTemplate",
                "_decorDot", "_arrow");
            AddPictures(view.GetComponentInChildren<ArrowPart>(true));
            RequiredViews.SetField(view, "_canvas", view.GetComponent<Canvas>());
            RequiredViews.SetField(view, "_raycaster", view.GetComponent<GraphicRaycaster>());
            RequiredViews.SetField(
                view, "_tabNames", Many<TextMeshProUGUI>(2, view.transform).Cast<TMP_Text>().ToArray());
            RequiredViews.SetField(view, "_texts", ScriptableObject.CreateInstance<UiTextAsset>());
            RequiredViews.SetField(view, "_emptyDecor", new GameObject("Empty Decor"));
            FillSprites(view, "_boxReason", "_trayReason", "_shelfReason", "_smallFootprint", "_longFootprint",
                "_bigFootprint");
            foreach (Button tab in view.GetComponentsInChildren<Button>(true)) tab.image = tab.gameObject.AddComponent<Image>();

            var scroll = view.GetComponentInChildren<ScrollRect>(true);
            scroll.content = Part<RectTransform>("Content", scroll.transform);
            foreach (PanelCellView cell in view.GetComponentsInChildren<PanelCellView>(true))
            {
                Fill(
                    cell, cell.transform, "_body", "_icon", "_name", "_price", "_count", "_shadow", "_bar", "_barFill",
                    "_reason", "_footprint", "_shade");
            }

            return view;
        }

        private static GuideArrowView CreateGuideArrow(Transform ui)
        {
            GuideArrowView view = Screen<GuideArrowView>("Guide", ui);
            Fill(view, view.transform, "_arrow", "_counter", "_computer");
            AddPictures(view.GetComponentInChildren<ArrowPart>(true));
            return view;
        }

        private static void AddPictures(ArrowPart arrow) =>
            RequiredViews.SetField(arrow, "_pictures", Many<RectTransform>(2, arrow.transform));

        // An empty bank: these tests make no sound.
        private static GameAudio CreateAudio(List<Object> created)
        {
            var view = new GameObject("Audio").AddComponent<GameAudio>();
            var bank = ScriptableObject.CreateInstance<SoundBankAsset>();
            created.Add(view.gameObject);
            created.Add(bank);
            RequiredViews.SetField(view, "_bank", bank);
            return view;
        }

        private static FlyView CreateFly(Transform ui)
        {
            FlyView view = Screen<FlyView>("Fly", ui);
            RequiredViews.SetField(view, "_pictures", Many<Image>(4, view.transform));
            return view;
        }

        private static SpeechBubbleView CreateSpeech(Transform ui)
        {
            SpeechBubbleView view = Screen<SpeechBubbleView>("Speech", ui);
            Fill(view, view.transform, "_body", "_tail", "_words");
            return view;
        }

        private static ThoughtView CreateThoughts(Transform ui)
        {
            ThoughtView view = Screen<ThoughtView>("Thought", ui);
            Fill(view, view.transform, "_body", "_tail", "_thing", "_face");
            var cross = new GameObject("Cross");
            cross.transform.SetParent(view.transform);
            RequiredViews.SetField(view, "_cross", cross);
            return view;
        }

        private static PhotoCameraView CreatePhotoCamera(List<Object> created)
        {
            var view = new GameObject("Photo Camera").AddComponent<PhotoCameraView>();
            created.Add(view.gameObject);
            Fill(
                view, view.transform, "_shopCamera", "_frameCamera", "_frame", "_picture", "_title", "_day", "_line",
                "_speaker", "_shopName");
            RequiredViews.SetField(view, "_texts", ScriptableObject.CreateInstance<UiTextAsset>());
            foreach (Camera camera in view.GetComponentsInChildren<Camera>()) camera.enabled = false;
            return view;
        }

        private static FallenGoodsView CreateFallenGoods(List<Object> created)
        {
            var view = new GameObject("Fallen Goods").AddComponent<FallenGoodsView>();
            created.Add(view.gameObject);
            return view;
        }

        private static ShopLighting CreateLighting(List<Object> created)
        {
            var view = new GameObject("Lighting").AddComponent<ShopLighting>();
            created.Add(view.gameObject);
            Fill(view, view.transform, "_sun", "_lamp", "_farLamp");
            Camera eye = Part<Camera>("Eye", view.transform);
            eye.enabled = false;
            RequiredViews.SetField(view, "_cameras", new[] { eye });
            return view;
        }

        private static AlleyView CreateAlley(List<Object> created)
        {
            var view = new GameObject("Alley").AddComponent<AlleyView>();
            created.Add(view.gameObject);
            Transform Part(string name, float x = 0f)
            {
                Transform part = new GameObject(name).transform;
                part.SetParent(view.transform, false);
                part.localPosition = new Vector3(x, 0f, 0f);
                return part;
            }

            RequiredViews.SetField(view, "_roadLeft", Part("Left", -10f));
            RequiredViews.SetField(view, "_roadRight", Part("Right", 10f));
            RequiredViews.SetField(view, "_riders", new[] { Part("Flowers"), Part("Crates"), Part("Cyclo") });
            RequiredViews.SetField(view, "_homeBike", Part("Bike"));
            RequiredViews.SetField(view, "_cat", Part("Cat"));
            RequiredViews.SetField(view, "_catSpots", new[] { Part("Morning"), Part("Afternoon"), Part("Night") });
            return view;
        }

        private static HouseView CreateHouse(List<Object> created)
        {
            var view = new GameObject("House").AddComponent<HouseView>();
            created.Add(view.gameObject);
            RequiredViews.SetField(view, "_fronts", new Renderer[] { view.gameObject.AddComponent<MeshRenderer>() });
            RequiredViews.SetField(view, "_sign", CreateSign(view.transform));
            return view;
        }

        private static TextMeshPro CreateSign(Transform parent)
        {
            var sign = new GameObject("Sign").AddComponent<TextMeshPro>();
            sign.transform.SetParent(parent, false);
            return sign;
        }

        private static ShopLookView CreateShopLook(List<Object> created)
        {
            var view = new GameObject("Shop Look").AddComponent<ShopLookView>();
            created.Add(view.gameObject);
            var paint = new Material(Shader.Find("UI/Default"));
            created.Add(paint);
            Renderer[] Part(string name)
            {
                var part = new GameObject(name).AddComponent<MeshRenderer>();
                part.transform.SetParent(view.transform, false);
                return new Renderer[] { part };
            }

            LookItem[] looks = Looks();
            RequiredViews.SetField(view, "_coats", Structs<ShopLookView>("Coat", looks.Length, (coat, i) =>
            {
                Set(coat, "Id", looks[i].Id);
                Set(coat, "Main", paint);
                Set(coat, "House", paint);
            }));
            RequiredViews.SetField(view, "_floors", Part("Floor"));
            RequiredViews.SetField(view, "_walls", Part("Wall"));
            RequiredViews.SetField(view, "_fronts", Part("Front"));
            RequiredViews.SetField(view, "_signs", new TMP_Text[] { CreateSign(view.transform) });
            return view;
        }

        private static LookScreenView CreateLookScreen(Transform ui)
        {
            var view = new GameObject("Look", typeof(RectTransform), typeof(Canvas)).AddComponent<LookScreenView>();
            view.transform.SetParent(ui, false);
            T Part<T>(string name) where T : Component
            {
                var part = new GameObject(name, typeof(RectTransform));
                part.transform.SetParent(view.transform, false);
                return part.GetComponent<T>() ?? part.AddComponent<T>();
            }

            RequiredViews.SetField(view, "_canvas", view.GetComponent<Canvas>());
            RequiredViews.SetField(view, "_roller", Part<Button>("Roller"));
            RequiredViews.SetField(view, "_strip", Part<RectTransform>("Strip"));
            RequiredViews.SetField(view, "_rename", Part<Button>("Rename"));
            RequiredViews.SetField(view, "_name", Part<TextMeshProUGUI>("Name"));
            RequiredViews.SetField(view, "_cells", Structs<LookScreenView>("Cell", Looks().Length, (cell, i) =>
            {
                Set(cell, "Button", Part<Button>("Cell"));
                Set(cell, "Picture", Part<Image>("Picture"));
                Set(cell, "Ring", Part<RectTransform>("Ring").gameObject);
                Set(cell, "Price", Part<TextMeshProUGUI>("Price"));
            }));
            return view;
        }

        private static LookItem[] Looks()
        {
            var asset = ScriptableObject.CreateInstance<LookTuningAsset>();
            LookItem[] looks = asset.Read().Items.ToArray();
            Object.DestroyImmediate(asset);
            return looks;
        }

        // An array of a private struct of a view.
        private static System.Array Structs<TView>(string name, int count, System.Action<object, int> fill)
        {
            System.Type type = typeof(TView).GetNestedType(name, System.Reflection.BindingFlags.NonPublic);
            var all = System.Array.CreateInstance(type, count);
            for (int i = 0; i < count; i++)
            {
                object one = System.Activator.CreateInstance(type);
                fill(one, i);
                all.SetValue(one, i);
            }

            return all;
        }

        private static void Set(object target, string field, object value) => target.GetType().GetField(field).SetValue(target, value);

        private static LaundryView CreateLaundry(List<Object> created)
        {
            var view = new GameObject("Laundry").AddComponent<LaundryView>();
            created.Add(view.gameObject);
            Fill(view, view.transform, "_clothes");
            return view;
        }

        private static ShopSizeView CreateShopSize(List<Object> created)
        {
            var view = new GameObject("Shop Size").AddComponent<ShopSizeView>();
            created.Add(view.gameObject);
            return view;
        }

        private static CoverView CreateCover(Transform ui)
        {
            CoverView view = Screen<CoverView>("Cover", ui);
            Fill(view, view.transform, "_words");
            RequiredViews.SetField(view, "_canvas", view.GetComponent<Canvas>());
            RequiredViews.SetField(view, "_group", view.gameObject.AddComponent<CanvasGroup>());
            RequiredViews.SetField(view, "_texts", ScriptableObject.CreateInstance<UiTextAsset>());
            return view;
        }

        private static SettingsView CreateSettings(Transform ui)
        {
            SettingsView view = Screen<SettingsView>("Settings", ui);
            Fill(
                view, view.transform, "_back", "_card", "_close", "_music", "_musicButton", "_sound", "_soundButton",
                "_calm", "_big", "_startOver", "_no", "_yes", "_rows", "_question", "_musicOff", "_soundOff", "_calmOn",
                "_bigOn");
            foreach (Button button in view.GetComponentsInChildren<Button>(true))
            {
                button.image = button.gameObject.AddComponent<Image>();
            }

            RequiredViews.SetField(view, "_canvas", view.GetComponent<Canvas>());
            RequiredViews.SetField(view, "_raycaster", view.GetComponent<GraphicRaycaster>());
            RequiredViews.SetField(
                view, "_words", Many<TextMeshProUGUI>(6, view.transform).Cast<TMP_Text>().ToArray());
            RequiredViews.SetField(view, "_texts", ScriptableObject.CreateInstance<UiTextAsset>());
            return view;
        }

        private static GiftView CreateGifts(Transform ui)
        {
            GiftView view = Screen<GiftView>("Gifts", ui);
            Fill(
                view, view.transform, "_back", "_card", "_close", "_machine", "_turn", "_payIcon", "_price", "_found",
                "_egg", "_result", "_rays", "_toy", "_toyName", "_toyWords", "_toyShells", "_toyShellCount");
            foreach (Button button in view.GetComponentsInChildren<Button>(true))
            {
                button.image = button.gameObject.AddComponent<Image>();
            }

            RequiredViews.SetField(view, "_canvas", view.GetComponent<Canvas>());
            RequiredViews.SetField(view, "_raycaster", view.GetComponent<GraphicRaycaster>());
            RequiredViews.SetField(view, "_payPictures", Enumerable.Range(0, 3).Select(i => EmptyPicture()).ToArray());
            RequiredViews.SetField(view, "_stock", Texts(2, view.transform));
            RequiredViews.SetField(view, "_chances", Texts(3, view.transform));
            RequiredViews.SetField(view, "_toys", Many<Image>(1, view.transform));
            RequiredViews.SetField(view, "_toyBacks", Many<Image>(1, view.transform));
            RequiredViews.SetField(view, "_texts", ScriptableObject.CreateInstance<UiTextAsset>());
            return view;
        }

        private static ErrandView CreateErrand(Transform ui)
        {
            ErrandView view = Screen<ErrandView>("Errand", ui);
            Fill(view, view.transform, "_pill", "_icon", "_count", "_thanks");
            FillSprites(view, "_guests", "_shelf", "_ticket", "_coin");
            return view;
        }

        private static LevelView CreateLevel(Transform ui)
        {
            LevelView view = Screen<LevelView>("Level", ui);
            Fill(view, view.transform, "_badge", "_button", "_number", "_fill", "_dot");
            return view;
        }

        private static LedgerView CreateLedger(Transform ui)
        {
            LedgerView view = Screen<LedgerView>("Ledger", ui);
            Fill(view, view.transform, "_open", "_back", "_close", "_card");
            foreach (Button button in view.GetComponentsInChildren<Button>(true))
            {
                button.image = button.gameObject.AddComponent<Image>();
            }

            RequiredViews.SetField(view, "_canvas", view.GetComponent<Canvas>());
            RequiredViews.SetField(view, "_raycaster", view.GetComponent<GraphicRaycaster>());
            foreach (string bars in new[] { "_earned", "_goods", "_things" })
            {
                var parts = new RectTransform[MoneyLedger.DayCount];
                for (int i = 0; i < parts.Length; i++) parts[i] = (RectTransform)Part<RectTransform>(bars + i, view.transform);
                RequiredViews.SetField(view, bars, parts);
            }

            var sums = new TMP_Text[3];
            for (int i = 0; i < sums.Length; i++)
            {
                sums[i] = Part<RectTransform>("_sums" + i, view.transform).gameObject.AddComponent<TextMeshProUGUI>();
            }

            RequiredViews.SetField(view, "_sums", sums);
            return view;
        }

        private static BookView CreateBook(Transform ui)
        {
            BookView view = Screen<BookView>("Book", ui);
            Fill(
                view, view.transform, "_back", "_card", "_close", "_peopleTitle", "_oldTitle", "_knock", "_knockWords",
                "_price", "_chance", "_scene", "_door", "_rays", "_face", "_name", "_line");
            foreach (Button button in view.GetComponentsInChildren<Button>(true))
            {
                button.image = button.gameObject.AddComponent<Image>();
            }

            RequiredViews.SetField(view, "_canvas", view.GetComponent<Canvas>());
            RequiredViews.SetField(view, "_raycaster", view.GetComponent<GraphicRaycaster>());
            FillCell(view, "_people");
            FillCell(view, "_packaging");
            RequiredViews.SetField(view, "_texts", ScriptableObject.CreateInstance<UiTextAsset>());
            return view;
        }

        // One cell in the list. Its type is private.
        private static void FillCell(BookView view, string list)
        {
            System.Type type = typeof(BookView).GetField(
                list, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).FieldType.GetElementType();
            object cell = System.Activator.CreateInstance(type);
            foreach (System.Reflection.FieldInfo field in type.GetFields())
            {
                Transform part = Part<RectTransform>(list + " " + field.Name, view.transform);
                field.SetValue(cell, field.FieldType == typeof(GameObject)
                    ? part.gameObject
                    : (object)part.gameObject.AddComponent(
                        field.FieldType == typeof(TMP_Text) ? typeof(TextMeshProUGUI) : field.FieldType));
            }

            System.Array cells = System.Array.CreateInstance(type, 1);
            cells.SetValue(cell, 0);
            RequiredViews.SetField(view, list, cells);
        }

        private static HelperView CreateHelpers(List<Object> created)
        {
            var view = new GameObject("Helpers").AddComponent<HelperView>();
            created.Add(view.gameObject);
            var mesh = new Mesh();
            created.Add(mesh);
            RequiredViews.SetField(view, "_model", RequiredViews.CreateModel(view.transform));
            RequiredViews.SetField(view, "_orderModel", RequiredViews.CreateModel(view.transform));
            RequiredViews.SetField(view, "_sitting", new[] { mesh });
            RequiredViews.SetField(view, "_habits", new HelperHabit[1]);
            return view;
        }

        private static StockerView CreateStocker(List<Object> created)
        {
            var view = new GameObject("Stocker").AddComponent<StockerView>();
            created.Add(view.gameObject);
            RequiredViews.SetField(view, "_model", RequiredViews.CreateModel(view.transform));
            RequiredViews.SetField(view, "_box", RequiredViews.CreateBox(view.transform));
            return view;
        }

        private static StarsView CreateStars(List<Object> created, Transform ui)
        {
            var view = new GameObject("Stars", typeof(RectTransform)).AddComponent<StarsView>();
            view.transform.SetParent(ui, false);
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), Vector2.zero);
            created.Add(sprite);
            Image Picture(string name)
            {
                var image = new GameObject(name).AddComponent<Image>();
                image.transform.SetParent(view.transform, false);
                return image;
            }

            RequiredViews.SetField(view, "_row", (RectTransform)Picture("Row").transform);
            RequiredViews.SetField(view, "_stars", new[] { Picture("1"), Picture("2"), Picture("3"), Picture("4"), Picture("5") });
            RequiredViews.SetField(view, "_bars", new[] { Picture("6"), Picture("7"), Picture("8"), Picture("9") });
            RequiredViews.SetField(view, "_weakest", Picture("Weakest"));
            var opinion = new GameObject("Opinion").AddComponent<SpriteRenderer>();
            opinion.transform.SetParent(view.transform, false);
            RequiredViews.SetField(view, "_opinion", opinion);
            RequiredViews.SetField(view, "_pictures", new[] { sprite, sprite, sprite, sprite });
            RequiredViews.SetField(view, "_bubbles", new[] { sprite, sprite, sprite, sprite, sprite });
            return view;
        }

        private static LitterView CreateLitter(List<Object> created)
        {
            var view = new GameObject("Litter").AddComponent<LitterView>();
            var mesh = new Mesh();
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            created.AddRange(new Object[] { view.gameObject, mesh, material });
            RequiredViews.SetField(view, "_kinds", new[] { mesh });
            RequiredViews.SetField(view, "_material", material);
            return view;
        }

        private static CleanerView CreateCleaner(List<Object> created)
        {
            var view = new GameObject("Cleaner").AddComponent<CleanerView>();
            created.Add(view.gameObject);
            var broom = new GameObject("Broom").transform;
            broom.SetParent(view.transform);
            RequiredViews.SetField(view, "_model", RequiredViews.CreateModel(view.transform));
            RequiredViews.SetField(view, "_broom", broom);
            return view;
        }

        private static ThiefView CreateThief(List<Object> created)
        {
            var view = new GameObject("Thief").AddComponent<ThiefView>();
            created.Add(view.gameObject);
            var sack = new GameObject("Sack").transform;
            sack.SetParent(view.transform);
            RequiredViews.SetField(view, "_model", RequiredViews.CreateModel(view.transform));
            RequiredViews.SetField(view, "_sack", sack);
            return view;
        }

        private static CallView CreateCall(List<Object> created)
        {
            var view = new GameObject("Call").AddComponent<CallView>();
            created.Add(view.gameObject);
            var note = new GameObject("Note").transform;
            note.SetParent(view.transform);
            RequiredViews.SetField(view, "_notes", new[] { note });
            return view;
        }

        private static FestivalView CreateFestivals(List<Object> created)
        {
            var view = new GameObject("Festivals").AddComponent<FestivalView>();
            created.Add(view.gameObject);
            foreach (string field in new[] { "_tet", "_midAutumn" })
            {
                var group = new GameObject(field);
                group.transform.SetParent(view.transform);
                RequiredViews.SetField(view, field, group);
            }

            return view;
        }

        private static TMP_Text[] Texts(int count, Transform parent) =>
            Many<TextMeshProUGUI>(count, parent).Cast<TMP_Text>().ToArray();

        private static PhotoScreenView CreatePhotoScreen(Transform ui)
        {
            PhotoScreenView view = Screen<PhotoScreenView>("Photos", ui);
            Fill(
                view, view.transform, "_thumb", "_thumbPicture", "_screen", "_back", "_photo", "_photoPicture",
                "_older", "_newer", "_share", "_close");
            RequiredViews.SetField(view, "_canvas", view.GetComponent<Canvas>());
            RequiredViews.SetField(view, "_raycaster", view.GetComponent<GraphicRaycaster>());
            return view;
        }

        // Nobody is a special guest in these tests.
        private static T CreateEmpty<T>(List<Object> created) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            created.Add(asset);
            return asset;
        }

        private static T Screen<T>(string name, Transform ui) where T : GameView
        {
            var canvas = Part<Canvas>(name, ui);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            return canvas.gameObject.AddComponent<T>();
        }

        // Gives each field a new object with the component that it asks for.
        private static void Fill(Component target, Transform parent, params string[] fields)
        {
            foreach (string name in fields)
            {
                System.Type type = target.GetType().GetField(
                    name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).FieldType;
                GameObject part = Part<Transform>(name, parent).gameObject;
                bool isInUi = parent is RectTransform;
                if (isInUi) part.AddComponent<RectTransform>();
                object value = type == typeof(GameObject) ? part
                    : typeof(Transform).IsAssignableFrom(type) ? part.transform
                    : part.AddComponent(type == typeof(TMP_Text) ? typeof(TextMeshProUGUI) : type);
                if (value is MeshFilter) part.AddComponent<MeshRenderer>();
                RequiredViews.SetField(target, name, value);
            }
        }

        // No picture is looked at in these tests, but an empty slot counts as missing.
        private static void FillSprites(Component target, params string[] fields)
        {
            foreach (string name in fields) RequiredViews.SetField(target, name, EmptyPicture());
        }

        private static Sprite EmptyPicture() =>
            Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one / 2f);

        private static T[] Many<T>(int count, Transform parent) where T : Component =>
            Enumerable.Range(0, count).Select(i => Part<T>("Part " + i, parent)).ToArray();

        private static T Part<T>(string name, Transform parent) where T : Component
        {
            var part = new GameObject(name);
            if (typeof(T) != typeof(Transform) && parent is RectTransform) part.AddComponent<RectTransform>();
            part.transform.SetParent(parent, false);
            return part.TryGetComponent(out T existing) ? existing : part.AddComponent<T>();
        }
    }
}
