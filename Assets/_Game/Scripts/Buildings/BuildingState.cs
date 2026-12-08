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
    }
}
