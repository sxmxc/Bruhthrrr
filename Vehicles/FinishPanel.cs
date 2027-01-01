using S1API.UI;
using S1API.Utils;
using ScheduleOne.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Bruhthrrr;

// A separate panel leaves the native colour dictionary and paid swatches intact.
internal static class FinishPanel
{
    private static VehicleModMenu? menu;
    private static BikerFinish? finish;
    private static GameObject? root;
    private static Button? apply;
    private static Text? status;
    private static readonly List<(Button Button, Action Click)> listeners = new();
    private static int selection;
    internal static bool Active => finish is not null;

    internal static void Open(VehicleModMenu shop)
    {
        Close();
        var bike = shop.currentVehicle;
        if (!bike || !bike.IsPlayerOwned || BikerFinish.For(bike) is not { } paint) return;
        menu = shop;
        finish = paint;
        // Clients still need to see and cancel native colour previews.
        if (!bike.IsServer) return;
        try
        {
            root = UIFactory.Panel("ChopperFinishes", shop.canvas.transform, new Color(.055f, .065f, .085f, .95f),
                Vector2.zero, Vector2.zero, false);
            var panel = root.GetComponent<RectTransform>();
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0, .5f);
            panel.anchoredPosition = new Vector2(24, 0);
            panel.sizeDelta = new Vector2(246, 342);

            Text Label(string id, string content, float y, int size)
            {
                var label = UIFactory.Text(id, content, panel, size, TextAnchor.MiddleCenter, FontStyle.Bold);
                Place(label.gameObject, y, 32);
                label.color = Color.white;
                return label;
            }

            Button Choice(string id, string text, float y, Color color, Action action)
            {
                var (box, button, _) = UIFactory.RoundedButtonWithLabel(id, text, panel, color, 214, 40, 17, Color.white);
                Place(box, y, 40);
                Action click = () => Core.Guard("Biker finish selection", action);
                EventHelper.AddListener(click, button.onClick);
                listeners.Add((button, click));
                return button;
            }

            Label("Title", "BIKER FINISHES", 142, 20);
            float offset = 98;
            foreach (var (variant, name) in BikerFinish.Options)
            {
                var button = Choice("Finish" + variant, name, offset, new Color(.18f, .22f, .27f), () => Select(variant));
                button.interactable = BikerFinish.Available(variant);
                offset -= 48;
            }
            status = Label("Selection", "", -87, 14);
            apply = Choice("Apply", "Apply finish  ·  Free", -133, new Color(.04f, .45f, .38f), Confirm);
            Display(paint.Installed);
        }
        catch { Close(); throw; }
    }

    private static void Place(GameObject item, float y, float height)
    {
        var rect = item.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(0, y);
        rect.sizeDelta = new Vector2(214, height);
    }

    private static void Display(int variant)
    {
        selection = variant;
        bool changed = variant != finish!.Installed;
        apply!.interactable = changed;
        foreach (var (id, label) in BikerFinish.Options)
            if (id == variant) status!.text = (changed ? "Previewing " : "Fitted · ") + label;
    }

    private static void Select(int variant)
    {
        if (!menu || !menu!.IsOpen || !menu.currentVehicle) return;
        // Discard an unpurchased colour preview before overlaying a finish.
        if (menu.selectedColor != menu.currentVehicle.OwnedColor)
            menu.ColorClicked(menu.currentVehicle.OwnedColor);
        finish!.Preview(variant);
        Display(variant);
    }

    private static void Confirm()
    {
        if (!menu || !menu!.IsOpen || !menu.currentVehicle) return;
        string? error = finish!.Apply(selection);
        if (error != null) status!.text = error;
        else Display(selection);
    }

    internal static void PaintSelected(VehicleModMenu shop)
    {
        if (menu != shop || finish is not { } paint) return;
        paint.Preview(0);
        if (!apply) return;
        Display(0);
        // A vanilla colour purchase still goes through the game's paid button.
        if (shop.selectedColor != shop.currentVehicle.OwnedColor) apply!.interactable = false;
    }

    internal static void PaintBought(BikerFinish paint)
    {
        if (finish == paint && apply) Display(0);
    }

    internal static void Frame()
    {
        if (!menu || !menu!.IsOpen || !menu.currentVehicle ||
            !ReferenceEquals(finish, BikerFinish.For(menu.currentVehicle))) Close();
    }

    internal static void Close()
    {
        menu = null;
        foreach (var (button, listener) in listeners)
            if (button) Core.Guard("Finish button cleanup", () => EventHelper.RemoveListener(listener, button.onClick));
        listeners.Clear();
        if (root) UnityEngine.Object.Destroy(root);
        root = null;
        status = null;
        apply = null;
        var closing = finish;
        finish = null;
        closing?.Preview(null);
    }
}
