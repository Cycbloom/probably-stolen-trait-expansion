using System;
using System.Collections.Generic;
using HarmonyLib;

namespace TraitRanks
{
    [HarmonyPatch(typeof(ShowcaseHelper), "HandleDisplayCase")]
    internal static class PrimeRealEstateShowcase
    {
        private const string BuyerId = Core.Id + ".prime_real_estate.showcase_buyer";

        [HarmonyPostfix]
        private static void Postfix(List<StoreClient> __result)
        {
            if (!Core.Active("prime_real_estate")) return;

            string stockType = SelectBonusStockType(ShowcaseHelper.GetDisplayCaseType());
            if (stockType == null) return;

            string nativeId = ShowcaseHelper.CreateClientByStockType(stockType);
            StoreClient buyer = string.IsNullOrEmpty(nativeId) ? null : StoreClientListDict.CreateStoreClient(nativeId);
            if (buyer == null || buyer.clientIntent != StoreClient.ClientIntent.BUY)
                buyer = CreateStockBuyer(stockType);

            // A distinct ID keeps the ordinary showcase buyer and the bonus buyer in the same queue.
            buyer.identifier = BuyerId;
            buyer.attractedType = stockType;
            __result.Add(buyer);
        }

        private static StoreClient CreateStockBuyer(string stockType)
        {
            StoreClient buyer = StoreClientList.CreateFlexiBuyer();
            buyer.clientBuyingTagList.Add(stockType);
            if (stockType == "MATERIAL") buyer.clientBuyingTagList.Add("ENERGY_CELL");
            string typeName = TypeHelper.GetTypeDisplayName(stockType);
            string line = Core.Chinese ? "我看见橱窗里的商品了，想买些" + typeName + "。"
                : "I saw your display. I'm looking to buy some " + typeName + ".";
            buyer.mainDialogue.SetText(buyer.displayName, line).SetEndAction(null);
            return buyer;
        }

        private static string SelectBonusStockType(List<string> stockTypes)
        {
            return stockTypes.Count > 0 && Core.Active("prime_real_estate") ? stockTypes[0] : null;
        }

        [HarmonyPatch(typeof(ClienteleUIManager), "RefreshUI")]
        private static class Forecast
        {
            [HarmonyTranspiler]
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var body = new List<CodeInstruction>(instructions);
                var getTypes = AccessTools.Method(typeof(ShowcaseHelper), "GetDisplayCaseType");
                var calls = body.FindAllIndex(code => code.Calls(getTypes));
                if (calls.Count != 1)
                    throw new InvalidOperationException("Unexpected showcase forecast layout.");
                body.Insert(calls[0] + 1, CodeInstruction.Call(typeof(Forecast), "AddBonusForecast"));
                return body;
            }

            private static List<string> AddBonusForecast(List<string> stockTypes)
            {
                string stockType = SelectBonusStockType(stockTypes);
                if (stockType == null) return stockTypes;

                // Use the same day-one and attractiveness gates as ordinary showcase scheduling.
                PlayerStore store = PlayerStore.Instance;
                if ((store.skipIntro || StoreStation.GetDayCounter() != 1) && store.GetCurrentStoreAttractiveness() >= 100)
                    stockTypes.Add(stockType);
                return stockTypes;
            }
        }
    }
}
