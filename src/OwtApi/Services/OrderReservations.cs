using System.Text.Json.Nodes;
using OwtApi.DTO;
using OwtApi.Helpers;
using static OwtApi.Helpers.Json;

namespace OwtApi.Services;

/// <summary>Whole-item sales-order reservations. The repository transaction owns exclusivity.</summary>
public static class OrderReservations
{
    public static double Remaining(JsonObject state, JsonObject data, int productId)
    {
        double Requested(JsonNode? lines) =>
            (lines as JsonArray ?? [])
                .Where(line => line.I("product_id") == productId)
                .Sum(line => line!["qty"]!.GetValue<double>());
        var requested = Requested(data["lines"]);
        var saved = state.Map("pick_lists")[data.I("order_id").ToString()];
        if (saved is not null)
        {
            Require(saved.S("status") != "manually_completed", "Pick list is already complete");
            requested = Math.Min(requested, Requested(saved["lines"]));
        }
        var used = 0;
        foreach (var item in state.Map("items").Select(pair => pair.Value!))
        {
            if (item.I("product_id") != productId)
                continue;
            var entries = (item["consumption_log"] as JsonArray ?? []).AsEnumerable();
            if (item["pending_operation"] is JsonObject pending)
                entries = entries.Append(pending);
            used += entries
                .Where(entry =>
                    entry.S("kind") == "consume"
                    && entry.S("reference_type") == "salesorder"
                    && entry.I("reference_id") == data.I("order_id")
                )
                .Sum(entry => entry.I("quantity", entry.I("amount")));
        }
        return Math.Max(0, requested - used);
    }

    public static int Reserved(JsonObject state, int orderId, int productId) =>
        state
            .Map("items")
            .Count(pair =>
                pair.Value.I("product_id") == productId
                && pair.Value!["reservation"].I("order_id") == orderId
                && pair.Value!["pending_operation"] is null
            );

    public static JsonNode Change(JsonObject state, JsonObject data, Actor actor, bool release)
    {
        var orderId = data.I("order_id");
        Require(orderId > 0, "Select an order");
        var codes =
            data["codes"] as JsonArray ?? throw new ArgumentException("Scan at least one QR label");
        Require(codes.Count is > 0 and <= 200, "Scan between 1 and 200 items");
        Require(
            codes.Select(code => code!.GetValue<string>()).Distinct().Count() == codes.Count,
            "Duplicate QR identifier"
        );
        if (!release)
            PickLists.Save(state, data, actor);
        foreach (var code in codes)
        {
            var item =
                state.Map("items")[code!.GetValue<string>()] as JsonObject
                ?? throw new ArgumentException("Unknown QR label");
            Require(
                item["pending_operation"] is null
                    && item["pending_handoff"] is null
                    && item["pending_bin_move"] is null,
                "Reconcile this item first"
            );
            if (release)
            {
                Require(
                    item["reservation"].I("order_id") == orderId,
                    "Item is not reserved for this order"
                );
                item.Remove("reservation");
            }
            else
            {
                Require(
                    item.S("type") == "tracked"
                        && item.I("product_id") > 0
                        && item.S("status") != "consumed"
                        && item.I("qty") == 1
                        && item["checkout"] is null
                        && item.I("warehouse_id") == data.I("warehouse_id"),
                    "Only available registered tracked items in this warehouse can be reserved"
                );
                Require(
                    item["reservation"] is null || item["reservation"].I("order_id") == orderId,
                    "Item is reserved for another order"
                );
                if (item["reservation"] is not null)
                    continue;
                Require(
                    Remaining(state, data, item.I("product_id"))
                        - Reserved(state, orderId, item.I("product_id"))
                        >= 1,
                    "Reservation exceeds the remaining order quantity"
                );
                item["reservation"] = Object(
                    ("order_id", orderId),
                    ("at", Now),
                    ("user_id", actor.UserId)
                );
            }
            item["updated_at"] = Now;
        }
        return Object(("order_id", orderId), ("codes", codes.Copy()));
    }
}
