using System.Collections.Generic;
using TinyRex.Buildings;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// The rooms (11 × 11 plots): which items each building has, where they stand, which start owned, what they
    /// cost (× the building's base upgrade cost) and the dino spot each opens. Used by BuildingArt (3 looks per item)
    /// and GameDataBuilder (BuildingDefinition.items + stations). Back walls are +X / +Z (inner faces at 5.2);
    /// doorways are in the middle of the −X and −Z sides, so those areas stay free.
    /// </summary>
    public static class RoomLayouts
    {
        public const int Version = 3;
        public const float Wall = 5.2f; // inner face of the back walls

        public sealed class Spec
        {
            public string Id, Name, Art, Perk;
            public Vector3 Pos;
            public float Yaw, CostMul = 1f, Income = 0.05f;
            public bool Owned;
            public bool HasStation;
            public StationSpot Station; // relative to the item (rotated with it)

            public Spec At(float x, float z, float yaw = 0f, float lift = 0f) { Pos = new Vector3(x, lift, z); Yaw = yaw; return this; }
            public Spec Spot(float x, float y, float z, float yaw, bool sleepy = false)
            {
                HasStation = true;
                Station = new StationSpot(x, y, z, yaw, false, sleepy);
                return this;
            }
            public Spec Own() { Owned = true; return this; }
            public Spec Cost(float m) { CostMul = m; return this; }
            public Spec Bonus(float b) { Income = b; return this; }
        }

        private static Spec I(string id, string name, string art, string perk) => new Spec { Id = id, Name = name, Art = art, Perk = perk };

        /// <summary>Wall-mounted art kinds (their slot marker sits on the floor in front, their decorations on the wall).</summary>
        public static readonly HashSet<string> WallArt = new HashSet<string>
            { "Window", "PicturePaw", "PictureEgg", "PictureSun", "WallShelf", "WallClock", "MenuBoard", "Chalkboard", "CrossSign" };

        public static readonly Dictionary<string, Spec[]> Items = new Dictionary<string, Spec[]>
        {
            ["nursery"] = new[]
            {
                I("walls", "Wallpaper", "Walls", "Prettier walls: more income").Own().Cost(2f).Bonus(0.08f),
                I("floor", "Floor", "Floor", "A nicer floor: more income").Own().Cost(2f).Bonus(0.08f),
                I("bed1", "Bed", "Bed", "A sleeping spot").At(-3.6f, 3.9f).Spot(0f, 0.45f, -0.2f, 200f, true).Own(),
                I("bed2", "Bed", "Bed", "One more sleeping spot").At(-1.6f, 3.9f).Spot(0f, 0.45f, -0.2f, 210f, true).Cost(1.2f),
                I("bed3", "Bed", "Bed", "One more sleeping spot").At(0.4f, 3.9f).Spot(0f, 0.45f, -0.2f, 200f, true).Cost(2f),
                I("bed4", "Bed", "Bed", "One more sleeping spot").At(2.4f, 3.9f).Spot(0f, 0.45f, -0.2f, 210f, true).Cost(3.5f),
                I("inc1", "Incubator", "Incubator", "Keeps an egg warm; a spot to watch it").At(4.3f, 1.6f).Spot(-0.95f, 0f, 0f, 90f).Own(),
                I("inc2", "Incubator", "Incubator", "One more egg-watching spot").At(4.3f, -0.4f).Spot(-0.95f, 0f, 0f, 90f).Cost(1.5f),
                I("inc3", "Incubator", "Incubator", "One more egg-watching spot").At(4.3f, -2.4f).Spot(-0.95f, 0f, 0f, 90f).Cost(2.5f),
                I("rug", "Rug", "Rug", "Soft rug: more income").At(-1.0f, -0.6f).Own().Cost(0.8f),
                I("toys", "Toy blocks", "BlockPile", "A play spot").At(-4.0f, -2.8f).Spot(0.9f, 0f, 0f, 270f).Cost(1.6f),
                I("lamp", "Floor lamp", "FloorLamp", "Warm light: more income").At(4.5f, 4.5f).Cost(0.7f),
                I("plant", "Plant", "Plant", "Green and fresh: more income").At(-4.6f, 1.5f).Cost(0.5f),
                I("window", "Window", "Window", "Sunshine: more income").At(5.2f, -3.4f, 90f).Own().Cost(1f),
                I("picture", "Picture", "PicturePaw", "A cute picture: more income").At(-1.2f, Wall, 0f, 0.6f).Cost(0.6f),
                I("shelf", "Wall shelf", "WallShelf", "Toys on display: more income").At(Wall, 0.6f, 90f).Cost(0.9f),
            },
            ["cafe"] = new[]
            {
                I("walls", "Wallpaper", "Walls", "Prettier walls: more income").Own().Cost(2f).Bonus(0.08f),
                I("floor", "Floor", "Floor", "A nicer floor: more income").Own().Cost(2f).Bonus(0.08f),
                I("counter", "Counter", "Counter", "Where dinos order").At(-1.0f, 3.7f).Spot(0f, 0f, -1.05f, 0f).Own().Bonus(0.07f),
                I("table1", "Table", "Table", "A table with two seats").At(-2.6f, 0.8f).Spot(-0.8f, 0.4f, 0f, 90f).Own(),
                I("table2", "Table", "Table", "One more table").At(1.4f, 0.8f).Spot(-0.8f, 0.4f, 0f, 90f).Cost(1.3f),
                I("table3", "Table", "Table", "One more table").At(-2.6f, -2.3f).Spot(-0.8f, 0.4f, 0f, 90f).Cost(2.2f),
                I("table4", "Table", "Table", "One more table").At(1.4f, -2.3f).Spot(-0.8f, 0.4f, 0f, 90f).Cost(3.5f),
                I("stove", "Stove", "Stove", "Hot food: more income").At(2.6f, 4.55f).Own().Cost(1.2f),
                I("fridge", "Fridge", "Fridge", "Fresh snacks: more income").At(4.55f, 2.6f, 90f).Cost(1.1f),
                I("menu", "Menu board", "MenuBoard", "Tasty menu: more income").At(-3.6f, Wall).Cost(0.6f),
                I("clock", "Clock", "WallClock", "On time: more income").At(1.0f, Wall).Cost(0.5f),
                I("plant", "Plant", "Plant", "Green and fresh: more income").At(-4.6f, 4.6f).Cost(0.5f),
                I("picture", "Picture", "PictureSun", "Sunny picture: more income").At(Wall, -2.4f, 90f).Cost(0.6f),
            },
            ["school"] = new[]
            {
                I("walls", "Wallpaper", "Walls", "Prettier walls: more income").Own().Cost(2f).Bonus(0.08f),
                I("floor", "Floor", "Floor", "A nicer floor: more income").Own().Cost(2f).Bonus(0.08f),
                I("board", "Chalkboard", "Chalkboard", "Lessons: more income").At(-0.4f, Wall).Own(),
                I("teacher", "Teacher's desk", "TeacherDesk", "The teacher's place").At(-0.4f, 3.5f).Own(),
                I("desk1", "Desk", "Desk", "A seat in class").At(-2.8f, 1.2f).Spot(0f, 0f, -0.7f, 0f).Own(),
                I("desk2", "Desk", "Desk", "A seat in class").At(-0.6f, 1.2f).Spot(0f, 0f, -0.7f, 0f).Own(),
                I("desk3", "Desk", "Desk", "One more seat").At(1.6f, 1.2f).Spot(0f, 0f, -0.7f, 0f).Cost(1.2f),
                I("desk4", "Desk", "Desk", "One more seat").At(-2.8f, -1.2f).Spot(0f, 0f, -0.7f, 0f).Cost(1.8f),
                I("desk5", "Desk", "Desk", "One more seat").At(-0.6f, -1.2f).Spot(0f, 0f, -0.7f, 0f).Cost(2.5f),
                I("desk6", "Desk", "Desk", "One more seat").At(1.6f, -1.2f).Spot(0f, 0f, -0.7f, 0f).Cost(3.2f),
                I("books", "Bookshelf", "Bookshelf", "Lots of books: more income").At(4.75f, -0.8f, 90f).Cost(1.2f),
                I("window", "Window", "Window", "Sunshine: more income").At(Wall, 2.4f, 90f).Own(),
                I("clock", "Clock", "WallClock", "On time: more income").At(2.4f, Wall).Cost(0.5f),
                I("plant", "Plant", "Plant", "Green and fresh: more income").At(4.5f, 4.5f).Cost(0.5f),
            },
            ["doctor"] = new[]
            {
                I("walls", "Wallpaper", "Walls", "Prettier walls: more income").Own().Cost(2f).Bonus(0.08f),
                I("floor", "Floor", "Floor", "A nicer floor: more income").Own().Cost(2f).Bonus(0.08f),
                I("exam1", "Exam bed", "ExamBed", "A check-up spot").At(2.8f, 2.6f).Spot(0f, 0.55f, 0f, 200f, true).Own(),
                I("exam2", "Exam bed", "ExamBed", "One more check-up spot").At(2.8f, -0.9f).Spot(0f, 0.55f, 0f, 200f, true).Cost(2f),
                I("chair1", "Waiting chair", "WaitingChair", "A waiting seat").At(-3.6f, 4.55f, 180f).Spot(0f, 0.4f, 0f, 180f).Own(),
                I("chair2", "Waiting chair", "WaitingChair", "One more waiting seat").At(-2.7f, 4.55f, 180f).Spot(0f, 0.4f, 0f, 180f).Cost(1.2f),
                I("chair3", "Waiting chair", "WaitingChair", "One more waiting seat").At(-1.8f, 4.55f, 180f).Spot(0f, 0.4f, 0f, 180f).Cost(1.8f),
                I("meds", "Medicine shelf", "MedicineShelf", "Plasters and lollipops: more income").At(0.8f, 4.75f).Own(),
                I("sign", "Cross sign", "CrossSign", "Easy to find: more income").At(2.6f, Wall).Cost(0.6f),
                I("lamp", "Floor lamp", "FloorLamp", "Warm light: more income").At(4.5f, 4.5f).Cost(0.7f),
                I("plant", "Plant", "Plant", "Green and fresh: more income").At(4.4f, -3.6f).Cost(0.5f),
                I("window", "Window", "Window", "Sunshine: more income").At(Wall, 0.9f, 90f).Own(),
            },
            ["toyshop"] = new[]
            {
                I("walls", "Wallpaper", "Walls", "Prettier walls: more income").Own().Cost(2f).Bonus(0.08f),
                I("floor", "Floor", "Floor", "A nicer floor: more income").Own().Cost(2f).Bonus(0.08f),
                I("cashier", "Cashier", "Cashier", "Where dinos pay").At(-2.0f, -0.8f).Own(),
                I("shelf1", "Toy shelf", "ToyShelf", "A spot to pick toys").At(-2.4f, 4.75f).Spot(0f, 0f, -1.0f, 0f).Own(),
                I("shelf2", "Toy shelf", "ToyShelf", "One more toy spot").At(0.4f, 4.75f).Spot(0f, 0f, -1.0f, 0f).Cost(1.4f),
                I("shelf3", "Toy shelf", "ToyShelf", "One more toy spot").At(4.75f, 1.6f, 90f).Spot(0f, 0f, -1.0f, 0f).Cost(2.4f),
                I("blocks1", "Block pile", "BlockPile", "A play spot").At(1.6f, -1.8f).Spot(0.9f, 0f, 0f, 270f).Own(),
                I("blocks2", "Block pile", "BlockPile", "One more play spot").At(2.8f, 2.2f).Spot(0.9f, 0f, 0f, 270f).Cost(1.8f),
                I("plant", "Plant", "Plant", "Green and fresh: more income").At(-4.5f, -3.4f).Cost(0.5f),
                I("picture", "Picture", "PicturePaw", "A cute picture: more income").At(2.4f, Wall, 0f, 0.6f).Cost(0.6f),
                I("shelf", "Wall shelf", "WallShelf", "More toys on display: more income").At(Wall, -1.8f, 90f).Cost(0.9f),
            },
            ["playground"] = new[]
            {
                I("floor", "Grounds", "Floor", "Prettier grounds: more income").Own().Cost(2f).Bonus(0.08f),
                I("slide", "Slide", "Slide", "A sliding spot").At(-2.6f, 2.0f).Spot(0.9f, 0f, -0.6f, 200f).Own(),
                I("bench", "Bench", "Bench", "A resting spot").At(0.2f, -0.2f, 45f).Spot(0f, 0.3f, 0f, 225f).Own(),
                I("swing", "Swing", "Swing", "A swinging spot").At(2.4f, 2.6f).Spot(0f, 0f, 0f, 225f).Cost(1.3f),
                I("ballpit", "Ball pit", "BallPit", "A ball pit spot").At(-2.2f, -2.6f).Spot(0f, 0f, 0f, 210f).Cost(2f),
                I("sandbox", "Sandbox", "Sandbox", "A sandbox spot").At(2.4f, -2.4f).Spot(0f, 0f, 0f, 250f).Cost(2.8f),
                I("tree", "Tree", "Tree", "Shade: more income").At(4.3f, 4.3f).Own(),
                I("bush", "Bush", "Bush", "Green and fresh: more income").At(-4.4f, 4.4f).Cost(0.5f),
                I("flowers1", "Flowers", "Flowers", "Pretty flowers: more income").At(4.6f, -0.2f).Cost(0.4f),
                I("flowers2", "Flowers", "Flowers", "Pretty flowers: more income").At(-4.6f, 0.4f).Cost(0.4f),
            },
            ["mudspa"] = new[]
            {
                I("floor", "Grounds", "Floor", "Prettier grounds: more income").Own().Cost(2f).Bonus(0.08f),
                I("mud", "Mud pool", "MudPool", "A warm mud bath").At(-1.2f, 1.4f).Spot(0f, 0.15f, 0f, 220f, true).Own(),
                I("water", "Water pool", "WaterPool", "A cool dip").At(2.6f, -2.0f).Spot(0f, 0.15f, 0f, 230f).Cost(1.5f),
                I("sunbed1", "Sunbed", "Sunbed", "A relaxing spot").At(-3.4f, -2.6f, 20f).Spot(0f, 0.35f, 0f, 200f, true).Own(),
                I("sunbed2", "Sunbed", "Sunbed", "One more relaxing spot").At(-1.4f, -3.4f, 20f).Spot(0f, 0.35f, 0f, 200f, true).Cost(1.6f),
                I("palm", "Palm", "Palm", "Holiday feeling: more income").At(3.6f, 3.4f, 30f).Own(),
                I("plant", "Plant", "Plant", "Green and fresh: more income").At(4.4f, 0.6f).Cost(0.5f),
                I("rock", "Rock", "Rock", "Natural look: more income").At(0.8f, -4.2f).Cost(0.4f),
                I("flowers", "Flowers", "Flowers", "Pretty flowers: more income").At(-4.4f, 4.2f).Cost(0.4f),
            },
        };

        /// <summary>Staff spots (always open), after the item stations.</summary>
        public static readonly Dictionary<string, StationSpot[]> Staff = new Dictionary<string, StationSpot[]>
        {
            ["nursery"] = new[] { new StationSpot(1.6f, 0, -1.8f, 230f, true), new StationSpot(-2.6f, 0, 1.0f, 200f, true) },
            ["cafe"] = new[] { new StationSpot(-1.0f, 0, 4.6f, 180f, true), new StationSpot(2.6f, 0, 3.6f, 0f, true), new StationSpot(3.7f, 0, 1.2f, 90f, true) },
            ["school"] = new[] { new StationSpot(-0.4f, 0, 4.4f, 180f, true), new StationSpot(3.6f, 0, 3.2f, 220f, true), new StationSpot(3.6f, 0, -2.6f, 270f, true) },
            ["doctor"] = new[] { new StationSpot(1.4f, 0, 0.9f, 240f, true), new StationSpot(-0.6f, 0, 3.4f, 180f, true) },
            ["toyshop"] = new[] { new StationSpot(-2.0f, 0, 0.1f, 180f, true), new StationSpot(3.6f, 0, -0.6f, 270f, true) },
            ["playground"] = new[] { new StationSpot(0.2f, 0, 1.4f, 200f, true), new StationSpot(-4.0f, 0, 1.6f, 120f, true) },
            ["mudspa"] = new[] { new StationSpot(3.6f, 0, 0.8f, 250f, true), new StationSpot(-4.2f, 0, 1.0f, 120f, true) },
        };

        /// <summary>Fixed decoration that is always there (not buyable).</summary>
        public static readonly Dictionary<string, (string art, float x, float z, float yaw)[]> Fixed = new Dictionary<string, (string, float, float, float)[]>
        {
            ["nursery"] = new[] { ("DoorMat", 0f, -4.6f, 0f) },
            ["cafe"] = new[] { ("DoorMat", 0f, -4.6f, 0f) },
            ["school"] = new[] { ("DoorMat", 0f, -4.6f, 0f) },
            ["doctor"] = new[] { ("DoorMat", -4.6f, 0f, 90f) },
            ["toyshop"] = new[] { ("DoorMat", -4.6f, 0f, 90f) },
        };

        /// <summary>
        /// Bigger-town places that reuse a room design (items, staff spots, colours, board icon) of an earlier one.
        /// </summary>
        public static readonly Dictionary<string, string> Alias = new Dictionary<string, string>
        {
            ["sleepyden"] = "nursery", ["snackbar"] = "cafe", ["artschool"] = "school", ["clinic"] = "doctor",
            ["arcade"] = "toyshop", ["bubblebath"] = "mudspa", ["adventurepark"] = "playground",
            // the former "coming soon" places, now real
            ["museum"] = "school", ["hotsprings"] = "mudspa",
            // places that only bigger towns have (town 3 gets the first, town 10 has all 25 plots)
            ["napnook"] = "nursery", ["bakery"] = "cafe", ["library"] = "school", ["theatre"] = "toyshop", ["picnic"] = "playground",
            ["gym"] = "doctor", ["pool"] = "mudspa", ["musichall"] = "toyshop", ["observatory"] = "school",
        };

        /// <summary>The room design a building uses (itself, or the one it reuses).</summary>
        public static string BaseOf(string id) => Alias.TryGetValue(id, out string b) ? b : id;

        static RoomLayouts()
        {
            foreach (KeyValuePair<string, string> a in Alias)
            {
                if (Items.TryGetValue(a.Value, out Spec[] specs)) Items[a.Key] = specs;
                if (Staff.TryGetValue(a.Value, out StationSpot[] staff)) Staff[a.Key] = staff;
                if (Fixed.TryGetValue(a.Value, out var fixedProps)) Fixed[a.Key] = fixedProps;
            }
        }

        /// <summary>World position of an item's station, relative to the plot centre.</summary>
        public static StationSpot StationOf(Spec s)
        {
            Vector3 p = s.Pos + Quaternion.Euler(0f, s.Yaw, 0f) * s.Station.position;
            return new StationSpot(p.x, s.Station.position.y, p.z, s.Station.yaw, false, s.Station.sleepy);
        }
    }
}
