using Bruhthrrr.Utils;
using ScheduleOne.DevUtilities;
using ScheduleOne.Dialogue;
using ScheduleOne.Money;
using ScheduleOne.NPCs.CharacterClasses;
using ScheduleOne.Vehicles;
using UnityEngine;

namespace Bruhthrrr;

internal static class Sales
{
    private static DialogueHandler_VehicleSalesman? handler;
    private static Jeremy.DealershipListing? listing;
    private static bool selected;

    internal static void Open()
    {
        if (!Patches.Ready) return;
        if (!FishNet.InstanceFinder.IsServer)
        {
            Core.Log("Joined as a client. Only the host can buy a Chopper.");
            return;
        }
        var manager = NetworkSingleton<VehicleManager>.Instance;
        var prefab = manager.GetVehiclePrefab(Constants.Code);
        if (!prefab || prefab != Motorcycle.Template || prefab.VehiclePrice != Constants.Price ||
            prefab.VehicleName != Constants.Name)
            throw new InvalidOperationException("Chopper registration incomplete. No listing added.");

        handler = UnityEngine.Object.FindObjectOfType<DialogueHandler_VehicleSalesman>(true);
        if (!handler || !handler.Salesman || !handler.Salesman.Dealership)
            throw new InvalidOperationException("Jeremy or Hyland Auto unavailable.");
        var stock = handler.Salesman.Listings;
        for (int i = 0; i < stock.Count; i++)
            if (stock[i].vehicleCode == Constants.Code) return;
        listing = new Jeremy.DealershipListing { vehicleCode = Constants.Code };
        stock.Add(listing);
        Core.Log($"Added {Constants.Name} ({MoneyManager.FormatAmount(listing.Price)}) to Hyland Auto.");
    }

    internal static void Reset()
    {
        selected = false;
        if (handler != null && handler.Salesman && listing != null) handler.Salesman.Listings.Remove(listing!);
        handler = null;
        listing = null;
    }

    private static bool IsPayment(DialogueHandler_VehicleSalesman seller, string label) =>
        (label == "BUY_CASH" || label == "BUY_ONLINE") && seller._selectedVehicle?.vehicleCode == Constants.Code;

    internal static bool Blocked(DialogueHandler_VehicleSalesman seller, string label)
    {
        if (label != Constants.Code && !IsPayment(seller, label)) return false;
        if (seller != handler || !FishNet.InstanceFinder.IsServer) return true;
        try { return !DeliveryPoint(seller); }
        catch (Exception ex) { Core.Warn("Delivery check", ex); return true; }
    }

    internal static bool Choose(DialogueHandler_VehicleSalesman seller, string label)
    {
        if (!IsPayment(seller, label))
        {
            if (seller == handler) selected = label == Constants.Code;
            return true;
        }

        // Consume one selection before spawning. Never fall through to the
        // vanilla debit-first callback, even on failure or a repeated click.
        if (seller == handler && selected)
        {
            selected = false;
            Core.Guard("Chopper delivery", () => Purchase(seller, label == "BUY_CASH"));
        }
        return false;
    }

    private static Transform? DeliveryPoint(DialogueHandler_VehicleSalesman seller)
    {
        // The Cheetah's wheel centres reach 0.82 m either side of the bike.
        var clearance = new Vector3(1f, 1.14f, 1.5f);
        foreach (var point in seller.Salesman.Dealership.SpawnPoints)
        {
            if (point && !Physics.CheckBox(point.position, clearance,
                    point.rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore)) return point;
        }
        return null;
    }

    private static void Purchase(DialogueHandler_VehicleSalesman seller, bool cash)
    {
        var money = NetworkSingleton<MoneyManager>.Instance;
        var manager = NetworkSingleton<VehicleManager>.Instance;
        var point = DeliveryPoint(seller);
        var prefab = manager.GetVehiclePrefab(Constants.Code);
        if (point == null || !FishNet.InstanceFinder.IsServer || !prefab || prefab != Motorcycle.Template ||
            prefab.VehiclePrice != Constants.Price || (cash ? money.cashBalance : money.onlineBalance) < Constants.Price)
        {
            Core.Log("Purchase cancelled on final balance, authority or delivery check.");
            return;
        }
        var bike = manager.SpawnAndReturnVehicle(Constants.Code, point.position, point.rotation, true);
        if (!bike) throw new InvalidOperationException("Spawn failed before payment.");
        try
        {
            if (!bike.IsSpawned || !bike.IsPlayerOwned || !manager.PlayerOwnedVehicles.Contains(bike))
                throw new InvalidOperationException("Native ownership failed before payment.");
            if (cash) money.ChangeCashBalance(-Constants.Price);
            else money.CreateOnlineTransaction(Constants.Code + " purchase", -Constants.Price, 1f, string.Empty);
        }
        catch
        {
            manager.PlayerOwnedVehicles.Remove(bike);
            if (bike.IsSpawned) bike.DestroyVehicle();
            else UnityEngine.Object.Destroy(bike.gameObject);
            throw;
        }
        money.PlayCashSound();
        Core.Log($"Purchased one Chopper at {point.position}, cash={cash}.");
    }
}
