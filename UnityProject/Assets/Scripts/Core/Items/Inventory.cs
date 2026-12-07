using System;

namespace Valley.Items
{
    public struct ItemStack
    {
        public string ItemId;
        public int Count;
        public bool IsEmpty { get { return Count <= 0 || ItemId == null; } }
    }

    /// <summary>Fixed-slot stackable inventory. Pure C#.</summary>
    public sealed class Inventory
    {
        private readonly ItemStack[] slots;

        public int Capacity { get { return slots.Length; } }
        public int MaxStack { get; }

        public Inventory(int capacity, int maxStack)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (maxStack < 1) throw new ArgumentOutOfRangeException(nameof(maxStack));
            slots = new ItemStack[capacity];
            MaxStack = maxStack;
        }

        public ItemStack Slot(int index)
        {
            if (index < 0 || index >= slots.Length) throw new ArgumentOutOfRangeException(nameof(index));
            return slots[index];
        }

        public int CountOf(string itemId)
        {
            int total = 0;
            for (int i = 0; i < slots.Length; i++)
                if (!slots[i].IsEmpty && slots[i].ItemId == itemId) total += slots[i].Count;
            return total;
        }

        /// <summary>How many more of this item would fit right now.</summary>
        public int SpaceFor(string itemId)
        {
            int space = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].IsEmpty) space += MaxStack;
                else if (slots[i].ItemId == itemId) space += MaxStack - slots[i].Count;
            }
            return space;
        }

        /// <summary>Adds items; returns how many did NOT fit.</summary>
        public int Add(string itemId, int count)
        {
            if (string.IsNullOrEmpty(itemId)) throw new ArgumentException("itemId required", nameof(itemId));
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            int left = count;
            for (int i = 0; i < slots.Length && left > 0; i++)
            {
                if (!slots[i].IsEmpty && slots[i].ItemId == itemId && slots[i].Count < MaxStack)
                {
                    int put = Math.Min(left, MaxStack - slots[i].Count);
                    slots[i].Count += put;
                    left -= put;
                }
            }
            for (int i = 0; i < slots.Length && left > 0; i++)
            {
                if (slots[i].IsEmpty)
                {
                    int put = Math.Min(left, MaxStack);
                    slots[i].ItemId = itemId;
                    slots[i].Count = put;
                    left -= put;
                }
            }
            return left;
        }

        /// <summary>All-or-nothing removal. Returns false (and changes nothing) if not enough.</summary>
        public bool Remove(string itemId, int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (CountOf(itemId) < count) return false;
            int left = count;
            for (int i = slots.Length - 1; i >= 0 && left > 0; i--)
            {
                if (!slots[i].IsEmpty && slots[i].ItemId == itemId)
                {
                    int take = Math.Min(left, slots[i].Count);
                    slots[i].Count -= take;
                    left -= take;
                    if (slots[i].Count == 0) slots[i].ItemId = null;
                }
            }
            return true;
        }

        /// <summary>Used by the save system.</summary>
        public void SetSlot(int index, string itemId, int count)
        {
            if (index < 0 || index >= slots.Length) return;
            if (string.IsNullOrEmpty(itemId) || count < 1) { slots[index] = default(ItemStack); return; }
            slots[index].ItemId = itemId;
            slots[index].Count = Math.Min(count, MaxStack);
        }
    }
}
