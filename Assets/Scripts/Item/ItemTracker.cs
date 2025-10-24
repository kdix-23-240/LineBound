using System.Collections.Generic;

public class ItemTracker
{
    private static HashSet<ItemObject> ActiveItems = new();
    private static int _itemIdCounter = 0;
    
    public static int GetActiveItemCount()
    {
        return ActiveItems.Count;
    }
    
    public static void RegisterItem(ItemObject item)
    {
        ActiveItems.Add(item);
    }
    
    public static void UnregisterItem(ItemObject item)
    {
        ActiveItems.Remove(item);
    }
    
    public static int GenerateItemId()
    {
        return _itemIdCounter++;
    }
}