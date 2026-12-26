using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TapHoa.Tests.PlayMode.App
{
    /// <summary>The views that every GameRoot needs, on objects of their own.</summary>
    /// <example><code>RequiredViews.AddTo(root, _created);</code></example>
    internal static class RequiredViews
    {
        /// <summary>
        /// Creates the views, puts them into the fields of <paramref name="root"/> and adds their objects to
        /// <paramref name="created"/>, for the test to destroy. The root must still be inactive.
        /// </summary>
        public static void AddTo(GameRoot root, List<Object> created)
        {
            TouchView touchView = CreateTouch(created, out ScreenMetrics metrics);
            SetField(root, "_screenMetrics", metrics);
            SetField(root, "_touchView", touchView);
            SetField(root, "_shopkeeperView", CreateShopkeeper(created));
            SetField(root, "_courierView", CreateCouriers(created));
            SetField(root, "_boxesView", CreateBoxes(created));
            SetField(root, "_customersView", CreateCustomers(created));
            SetField(root, "_checkoutView", CreateCheckout(created));
            RequiredScreens.AddTo(root, metrics.transform, created);
        }

        /// <summary>Creates couriers without a picture.</summary>
        public static CourierView CreateCouriers(List<Object> created)
        {
            var view = new GameObject("Couriers").AddComponent<CourierView>();
            created.Add(view.gameObject);
            Transform template = CreatePart("Template", view.transform);
            SetField(view, "_template", template);
            SetField(view, "_seat", CreatePart("Seat", template));
            SetField(view, "_alleyEnd", CreatePart("Alley End", view.transform));
            SetField(view, "_stop", CreatePart("Stop", view.transform));
            return view;
        }

        /// <summary>Creates boxes without a picture.</summary>
        public static BoxesView CreateBoxes(List<Object> created)
        {
            var view = new GameObject("Boxes").AddComponent<BoxesView>();
            created.Add(view.gameObject);
            SetField(view, "_template", CreateBox(view.transform));
            return view;
        }

        /// <summary>Creates one box without a picture.</summary>
        public static BoxModel CreateBox(Transform parent)
        {
            var template = CreatePart("Template", parent).gameObject.AddComponent<BoxModel>();
            Transform lid = CreatePart("Lid", template.transform);
            SetField(template, "_sides", CreatePart("Sides", template.transform));
            SetField(template, "_lid", lid);
            SetField(template, "_closed", CreatePart("Closed", lid).gameObject);
            SetField(template, "_open", CreatePart("Open", lid).gameObject);
            return template;
        }

        /// <summary>Creates the root canvas, the safe area, the touch surface and the joystick.</summary>
        public static CustomersView CreateCustomers(List<Object> created)
        {
            var view = new GameObject("Customers").AddComponent<CustomersView>();
            created.Add(view.gameObject);
            SetField(view, "_template", CreateModel(view.transform));
            return view;
        }

        public static CustomerModel CreateModel(Transform parent)
        {
            var model = CreatePart("Template", parent).gameObject.AddComponent<CustomerModel>();
            Transform body = CreatePart("Body", model.transform);
            SetField(model, "_body", body);
            SetField(model, "_head", CreatePart("Head", body));
            SetField(model, "_leftArm", CreatePart("Left Arm", body));
            SetField(model, "_rightArm", CreatePart("Right Arm", body));
            SetField(model, "_hands", CreatePart("Hands", body));
            SetField(model, "_bag", CreatePart("Bag", body).gameObject);
            SetField(model, "_heart", CreatePart("Heart", model.transform).gameObject.AddComponent<SpriteRenderer>());
            return model;
        }

        public static CheckoutView CreateCheckout(List<Object> created)
        {
            var view = new GameObject("Checkout").AddComponent<CheckoutView>();
            created.Add(view.gameObject);
            SetField(view, "_scanner", CreatePart("Scanner", view.transform));
            SetField(view, "_drawer", CreatePart("Drawer", view.transform));
            return view;
        }

        public static TouchView CreateTouch(List<Object> created, out ScreenMetrics metrics) =>
            CreateTouch<ScreenMetrics>(created, out metrics);

        /// <summary>The same with metrics that a test changed.</summary>
        public static TouchView CreateTouch<T>(List<Object> created, out ScreenMetrics metrics) where T : ScreenMetrics
        {
            var canvas = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler));
            created.Add(canvas);
            canvas.SetActive(false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            metrics = canvas.AddComponent<T>();
            RectTransform safeArea = CreateChild<RectTransform>("SafeArea", canvas.transform);
            SetField(metrics, "_safeArea", safeArea);

            var touch = CreateChild<Canvas>("Touch", safeArea);
            touch.gameObject.AddComponent<GraphicRaycaster>();
            var view = touch.gameObject.AddComponent<TouchView>();
            SetField(view, "_surface", CreateChild<TouchSurface>("Surface", touch.transform));
            SetField(view, "_base", CreateChild<Image>("Base", touch.transform));
            SetField(view, "_knob", CreateChild<Image>("Knob", touch.transform));
            foreach (Image image in touch.GetComponentsInChildren<Image>(true)) image.raycastTarget = false;
            canvas.SetActive(true);
            return view;
        }

        /// <summary>Creates a shopkeeper with an empty body.</summary>
        public static ShopkeeperView CreateShopkeeper(List<Object> created)
        {
            var view = new GameObject("Shopkeeper").AddComponent<ShopkeeperView>();
            created.Add(view.gameObject);
            var body = new GameObject("Body").transform;
            body.SetParent(view.transform, false);
            SetField(view, "_body", body);
            SetField(view, "_noShelf", CreatePart("No Shelf", view.transform).gameObject.AddComponent<SpriteRenderer>());
            return view;
        }

        /// <summary>Adds a shelf for each goods asset of a catalog.</summary>
        public static void AddShelves(GameRoot root, ItemCatalogAsset catalog, List<Object> created)
        {
            if (catalog == null) return;

            SetField(
                root, "_shelfViews",
                catalog.Goods.Where(good => good != null).Select(good => CreateShelf(good, created)).ToArray());
        }

        /// <summary>Creates a shelf with empty objects for the goods. Its ID is <c>shelf_</c> and the ID of the goods.</summary>
        public static ShelfView CreateShelf(GoodAsset good, List<Object> created)
        {
            var shelf = new GameObject("Shelf", typeof(SpotMarker));
            created.Add(shelf);
            var marker = shelf.GetComponent<SpotMarker>();
            SetField(marker, "_id", "spot_shelf_" + good.ToSource().Id);
            SetField(marker, "_kind", SpotKind.Shelf);
            SetField(marker, "_shelfId", "shelf_" + good.ToSource().Id);
            SetField(marker, "_good", good);

            var view = shelf.AddComponent<ShelfView>();
            Transform model = CreatePart("Model", shelf.transform);
            Transform origin = CreatePart("Slots", model);
            SetField(view, "_model", model);
            SetField(view, "_slotOrigin", origin);
            Transform sign = CreatePart("Sign", model);
            SetField(view, "_sign", sign.gameObject.AddComponent<MeshRenderer>());
            SetField(view, "_signIcon", CreatePart("Sign Icon", sign).gameObject.AddComponent<SpriteRenderer>());
            SetField(view, "_busyMark", CreatePart("Busy Mark", model).gameObject);
            SetField(view, "_furniture", CreatePart("Furniture", shelf.transform).gameObject.AddComponent<MeshFilter>());
            SetField(view, "_cup", CreatePart("Cup", shelf.transform).gameObject.AddComponent<MeshFilter>());
            SetField(view, "_cupMeshes", new[] { new Mesh(), new Mesh(), new Mesh() });
            SetField(view, "_kindMeshes", new[] { new Mesh(), new Mesh(), new Mesh(), new Mesh(), new Mesh() });
            SetField(view, "_icon", CreatePart("Icon", shelf.transform).gameObject.AddComponent<SpriteRenderer>());
            return view;
        }

        /// <summary>Creates the ring of the counter with empty objects.</summary>
        public static RingView CreateRing(List<Object> created)
        {
            var spot = new GameObject("Counter", typeof(SpotMarker));
            created.Add(spot);
            SetField(spot.GetComponent<SpotMarker>(), "_id", "spot_counter");
            var view = spot.AddComponent<RingView>();
            Transform ring = CreatePart("Ring", spot.transform);
            SetField(view, "_ring", ring);
            SetField(view, "_disc", CreatePart("Disc", ring));
            return view;
        }

        private static Transform CreatePart(string name, Transform parent)
        {
            Transform part = new GameObject(name).transform;
            part.SetParent(parent, false);
            return part;
        }

        /// <summary>Writes a private field that the Inspector fills in the game.</summary>
        public static void SetField(object target, string name, object value)
        {
            for (System.Type type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
                if (field == null) continue;

                field.SetValue(target, value);
                return;
            }

            throw new System.MissingFieldException(target.GetType().Name, name);
        }

        // Fills its parent.
        private static T CreateChild<T>(string name, Transform parent) where T : Component
        {
            var child = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return child.TryGetComponent(out T existing) ? existing : child.AddComponent<T>();
        }
    }
}
