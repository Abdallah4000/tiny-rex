using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyRex.Town
{
    /// <summary>Colours of one building's room (walls, checker floor, accent props).</summary>
    [Serializable]
    public sealed class BuildingStyle
    {
        [Tooltip("Building id (matches BuildingDefinition ids from phase 4): nursery, cafe, school, doctor, toyshop, playground, mudspa, hotsprings, museum.")]
        public string id;
        [Tooltip("Back wall colour.")] public Color wall = Color.white;
        [Tooltip("Checker floor colour A.")] public Color floorA = Color.white;
        [Tooltip("Checker floor colour B.")] public Color floorB = Color.white;
        [Tooltip("Main accent (counters, beds, signs).")] public Color accent = Color.white;

        public BuildingStyle(string id, Color wall, Color floorA, Color floorB, Color accent)
        {
            this.id = id;
            this.wall = wall;
            this.floorA = floorA;
            this.floorB = floorB;
            this.accent = accent;
        }
    }

    /// <summary>
    /// Every colour of Dino Town in one asset (Assets/_Game/Data/Palette/Palette.asset).
    /// Procedural art bakes these into vertex colours: change a colour, then run "Tiny Rex → Update Project".
    /// </summary>
    [CreateAssetMenu(fileName = "Palette", menuName = "Tiny Rex/Palette")]
    public sealed class Palette : ScriptableObject
    {
        [Header("Sky & light")]
        [Tooltip("Camera background.")] public Color sky = Hex("#9FE3D3");
        [Tooltip("Ambient light from above.")] public Color ambientSky = Hex("#D9EEF7");
        [Tooltip("Ambient light from below.")] public Color ambientGround = Hex("#B9AFCF");
        [Tooltip("Sun colour.")] public Color sun = Hex("#FFF3DE");
        [Tooltip("Colour of shadowed sides (purple-ish, never grey).")] public Color shadowTint = Hex("#9A8BD0");

        [Header("Land")]
        public Color grass = Hex("#B5E39A");
        public Color grassDark = Hex("#93CF7C");
        public Color plain = Hex("#C3E8A8");
        public Color dirt = Hex("#C99B6B");
        public Color road = Hex("#F3DEAA");
        public Color sand = Hex("#F6E3B4");
        public Color lockedPlot = Hex("#D3EBC3");
        public Color mountain = Hex("#77BFA6");
        public Color mountainDark = Hex("#5FA892");
        public Color volcano = Hex("#9A7466");
        public Color lava = Hex("#FF7B45");
        public Color smoke = Hex("#F4F1F7");
        public Color palmTrunk = Hex("#A8784C");
        public Color palmLeaf = Hex("#4FAE62");
        public Color bush = Hex("#62BA6B");
        public Color rock = Hex("#B8B3C6");
        public Color water = Hex("#7FD4F2");
        public Color mud = Hex("#8C6A4F");

        [Header("Rooms")]
        public Color wallCap = Hex("#FFFFFF");
        public Color window = Hex("#BDE8FF");
        public Color wood = Hex("#D9A066");
        public Color woodDark = Hex("#A8774A");
        public Color white = Hex("#FBFAF7");
        public Color dark = Hex("#3B3448");
        public Color eggShell = Hex("#FFF1D6");
        public Color eggGlow = Hex("#FFD27A");

        [Header("Toys & food")]
        public List<Color> toys = new List<Color> { Hex("#FF8FA3"), Hex("#7EC8F2"), Hex("#FFD966"), Hex("#8FD16A"), Hex("#B79BF0"), Hex("#FFB25C") };

        [Header("Dinos")]
        [Tooltip("Body colours of the placeholder dinos.")]
        public List<Color> dinoColors = new List<Color> { Hex("#8FD16A"), Hex("#FFB25C"), Hex("#B79BF0"), Hex("#7EC8F2"), Hex("#FFD966"), Hex("#FF9BB8") };
        public Color dinoBelly = Hex("#FFF3D6");
        public Color dinoSpikes = Hex("#FF9A5C");
        public Color dinoCheek = Hex("#FF9BB0");
        public Color eyeWhite = Hex("#FFFFFF");
        public Color eyePupil = Hex("#2B2333");

        [Header("Pip the guide")]
        public Color guideBody = Hex("#5CC9A0");
        public Color guideHat = Hex("#E3B96B");
        public Color guideHatBand = Hex("#8A5A3A");
        public Color guideScarf = Hex("#F2665A");

        [Header("Buildings")]
        public List<BuildingStyle> buildings = new List<BuildingStyle>
        {
            new BuildingStyle("nursery", Hex("#F6E3D6"), Hex("#E6D8F5"), Hex("#F3ECFB"), Hex("#F7A8C4")),
            new BuildingStyle("cafe", Hex("#F8D3B8"), Hex("#FCEBDB"), Hex("#F7DCC4"), Hex("#FF9F5A")),
            new BuildingStyle("school", Hex("#F4E6B4"), Hex("#D7E9F8"), Hex("#EAF3FC"), Hex("#D9A066")),
            new BuildingStyle("doctor", Hex("#F3F3F3"), Hex("#DCEFF5"), Hex("#F5FBFC"), Hex("#F06A6A")),
            new BuildingStyle("toyshop", Hex("#CDB8F0"), Hex("#E8DEF9"), Hex("#F4EFFC"), Hex("#A98BE0")),
            new BuildingStyle("playground", Hex("#FFFFFF"), Hex("#A9DC8E"), Hex("#A9DC8E"), Hex("#FF8FA3")),
            new BuildingStyle("mudspa", Hex("#FFFFFF"), Hex("#E9D2AE"), Hex("#E9D2AE"), Hex("#FF9BB8")),
        };

        public BuildingStyle Building(string id)
        {
            foreach (BuildingStyle b in buildings)
                if (b.id == id) return b;
            return new BuildingStyle(id, white, white, white, wood);
        }

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
    }
}
