using TinyRex.Core;

namespace TinyRex.Dinos
{
    /// <summary>Runtime view of one dino: species data plus its saved state.</summary>
    public sealed class DinoState
    {
        public readonly DinoSpecies Species;
        public readonly DinoSave Save;

        public DinoState(DinoSpecies species, DinoSave save)
        {
            Species = species;
            Save = save;
            if (Save.needs == null || Save.needs.Length != DinoText.NeedCount) Save.needs = new float[DinoText.NeedCount];
        }

        public string Id => Save.id;
        public LifeStage Stage => (LifeStage)Save.stage;
        public bool IsAdult => Stage == LifeStage.Adult;
        public string Job => Save.job ?? string.Empty;
        public bool HasJob => !string.IsNullOrEmpty(Save.job);
        public float Need(NeedType n) => Save.needs[(int)n];

        public string DisplayName => $"{(Species != null ? Species.displayName : "Dino")} #{Save.id}";
    }
}
