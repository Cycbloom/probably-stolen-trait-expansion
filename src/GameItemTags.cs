namespace TraitRanks
{
    // The current game build reads tag values through GetTagReadonly(...).GetInt();
    // keep the earlier ReadTagInt call sites working with the same 0 fallback.
    internal static class GameItemTags
    {
        internal static int ReadTagInt(this GameItem item, string tagName)
        {
            TagState state = item.GetTagReadonly(tagName);
            return state == null ? 0 : state.GetInt();
        }
    }
}
