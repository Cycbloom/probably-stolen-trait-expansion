using System;
using HarmonyLib;

namespace TraitRanks
{
    [HarmonyPatch(typeof(StoreClientManager), "HandleScalperClient")]
    internal static class AddictionSuppliers
    {
        private const string CigarettePackId = "packet_red_cigarette";

        private sealed class Supplier
        {
            internal readonly string PerkId;
            internal readonly int VisitDay;
            internal readonly string ItemId;
            internal readonly string ChineseName;
            internal readonly string EnglishName;

            internal Supplier(string perkId, int visitDay, string itemId, string chineseName, string englishName)
            {
                PerkId = perkId;
                VisitDay = visitDay;
                ItemId = itemId;
                ChineseName = chineseName;
                EnglishName = englishName;
            }

            internal string ClientId { get { return Core.Id + ".supplier." + PerkId; } }

            internal StoreClient CreateClient(int stockCount)
            {
                string name = Core.Chinese ? ChineseName : EnglishName;
                var client = new StoreClient
                {
                    identifier = ClientId,
                    displayName = name,
                    spriteName = SpriteDict.GetShadyMerchantSpriteName(),
                    clientFaction = "FACTION_LOWER_LEVEL",
                    clientIntent = StoreClient.ClientIntent.SELL,
                    isBargainAvailable = false
                };
                client.SetWholesale(15);
                string line = Core.Chinese ? "这批货可以单买，也可以整批拿。" : "Buy what you need, or take the whole lot.";
                client.mainDialogue.SetText(name, line).SetEndAction(() => ShowStock(stockCount));
                client.AddBasicDialog();
                client.CompleteClientCreation(false);
                return client;
            }

            private void ShowStock(int stockCount)
            {
                PlayerStore store = PlayerStore.Instance;
                for (int i = 0; i < stockCount; i++)
                {
                    if (ItemId == CigarettePackId)
                        store.TryAddDirectSellingItemToTable(PreBuiltItemHelper.RandomCigarette(), false, false, true, 0);
                    else
                        store.TryAddDirectSellingItemToTable(ItemId, false, false, true, 0);
                }
            }
        }

        private static readonly Supplier[] Suppliers =
        {
            new Supplier("nicotine_addiction", 2, CigarettePackId, "烟草商人", "Tobacco Seller"),
            new Supplier("narcotic_addiction", 6, "pink_injector", "药品商人", "Medicine Seller"),
            new Supplier("alcohol_addiction", 4, "nudka", "酒商", "Liquor Seller")
        };

        [HarmonyPostfix]
        private static void Postfix(StoreClientManager __instance)
        {
            int day = StoreStation.GetDayCounter();
            foreach (Supplier supplier in Suppliers)
            {
                if (day % 7 == supplier.VisitDay && Core.Active(supplier.PerkId) &&
                    !__instance.clientStack.Exists(client => client.identifier == supplier.ClientId))
                {
                    __instance.AddClient(supplier.CreateClient(StockForDay(day)));
                }
            }
        }

        internal static void GiveStartingItems()
        {
            foreach (Supplier supplier in Suppliers)
            {
                if (!Core.Active3(supplier.PerkId))
                    continue;
                if (supplier.ItemId == CigarettePackId)
                    StartingBonuses.Give(PreBuiltItemHelper.GenuineCigarette());
                else
                    StartingBonuses.Give(supplier.ItemId);
            }
        }

        private static int StockForDay(int day)
        {
            return 2 + Math.Min(4, Math.Max(0, day - 1) / 7);
        }

        private static long SupplierUnitPrice(long basePrice, int addictionPenalty)
        {
            return (long)Math.Round(basePrice * (1.0 + addictionPenalty / 100.0));
        }

        [HarmonyPatch(typeof(GameItem), "GetNegociatedValue")]
        private static class SupplierPrice
        {
            [HarmonyPostfix]
            private static void Postfix(GameItem __instance, ref long __result)
            {
                if (!PlayerStore.HasInstance) return;

                PlayerStore store = PlayerStore.Instance;
                StoreClientInstance current = store.currentClientInstance;
                if (current == null)
                    return;

                StoreClient client = current.GetClientBlueprint();
                if (client == null || client.identifier == null ||
                    !client.identifier.StartsWith(Core.Id + ".supplier.", System.StringComparison.Ordinal))
                    return;
                if (GeneralHelper.IsItemOwned(__instance))
                    return;

                foreach (Supplier supplier in Suppliers)
                {
                    if (client.identifier == supplier.ClientId && __instance.identifier == supplier.ItemId)
                    {
                        // Replace the negotiated price so the addiction penalty is applied once to the base price.
                        __result = SupplierUnitPrice(__instance.GetBaseValue(), store.healthData.GetTotalAddictionPenalty());
                        return;
                    }
                }
            }
        }
    }
}
