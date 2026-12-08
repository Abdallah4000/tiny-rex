using TinyRex.Core;
using TinyRex.Economy;

namespace TinyRex.Buildings
{
    /// <summary>Runtime view of one building: its design data plus its saved state.</summary>
    public sealed class BuildingState
    {
        public readonly BuildingDefinition Def;
        public readonly BuildingSave Save;

        public BuildingState(BuildingDefinition def, BuildingSave save)
        {
            Def = def;
            Save = save;
        }

        public string Id => Def.id;
        public bool Unlocked => Save.unlocked;
        public int Level => Save.level;
        public bool HasManager => Save.hasManager;
        public int StaffCount => Save.staffDinoIds.Count;
        public bool StaffFull => StaffCount >= Def.staffSlots;
        public bool ManagerAvailable => Unlocked && !HasManager && Level >= Def.managerLevel;
        public BigNumber Pending => Save.pending;

        /// <summary>Level of room item i (0 = not bought). The save list grows with the design data.</summary>
        public int ItemLevel(int i)
        {
            if (i < 0 || i >= Def.items.Count) return 0;
            EnsureItems();
            return Save.items[i];
        }

        public int OwnedItems
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Def.items.Count; i++) if (ItemLevel(i) > 0) n++;
                return n;
            }
        }

        /// <summary>Adds missing entries (new saves, or items added in an update): owned-from-start items get level 1.</summary>
        public void EnsureItems()
        {
            Save.items ??= new System.Collections.Generic.List<int>();
            while (Save.items.Count < Def.items.Count) Save.items.Add(Def.items[Save.items.Count].startsOwned ? 1 : 0);
        }

        /// <summary>False while the station belongs to an item that isn't bought yet.</summary>
        public bool StationOpen(int station)
        {
            for (int i = 0; i < Def.items.Count; i++)
                if (Def.items[i].station == station) return ItemLevel(i) > 0;
            return true;
        }
    }
}
