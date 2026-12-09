using System.Collections.Generic;
using TinyRex.Buildings;
using UnityEngine;

namespace TinyRex.Town
{
    /// <summary>
    /// Town geometry (Data/Town/TownLayout.asset): plot grid, floors, roads, and the walking route into a building.
    /// A building is entered through the doorway in its front ledge: the −Z side for the upper two rows, the −X side
    /// for the bottom row (that side faces a road). Route: station → inside door → outside door → road → … → road →
    /// outside door → inside door → station.
    /// </summary>
    [CreateAssetMenu(fileName = "TownLayout", menuName = "Tiny Rex/Town Layout")]
    public sealed class TownLayout : ScriptableObject
    {
        [Tooltip("Distance between plot centres (plots are 8 × 8, roads 3 wide).")]
        public float plotSpacing = 11f;

        [Tooltip("Half size of a plot.")]
        public float plotHalf = 4f;

        [Tooltip("Height of the room floors above the ground.")]
        public float floorTop = 0.3f;

        [Tooltip("Road centre lines (both directions use the same values).")]
        public float[] roadLines = { -5.5f, 5.5f };

        public Vector3 PlotCenter(Vector2Int plot) => new Vector3(plot.x * plotSpacing, 0f, plot.y * plotSpacing);

        /// <summary>Doors face −Z when the plot's front road exists (upper rows), else −X.</summary>
        public bool DoorFacesZ(Vector2Int plot) => plot.y >= 0;

        public Vector3 InsideDoor(BuildingDefinition b)
        {
            Vector3 c = PlotCenter(b.plot);
            return DoorFacesZ(b.plot) ? c + new Vector3(0f, floorTop, -plotHalf + 0.9f) : c + new Vector3(-plotHalf + 0.9f, floorTop, 0f);
        }

        public Vector3 OutsideDoor(BuildingDefinition b)
        {
            Vector3 c = PlotCenter(b.plot);
            return DoorFacesZ(b.plot) ? c + new Vector3(0f, 0f, -plotHalf - 0.5f) : c + new Vector3(-plotHalf - 0.5f, 0f, 0f);
        }

        /// <summary>Point on the road in front of the building's door.</summary>
        public Vector3 RoadPoint(BuildingDefinition b)
        {
            Vector3 c = PlotCenter(b.plot);
            return DoorFacesZ(b.plot)
                ? new Vector3(c.x, 0f, TownPaths.NearestLine(c.z - plotSpacing * 0.5f, roadLines))
                : new Vector3(TownPaths.NearestLine(c.x - plotSpacing * 0.5f, roadLines), 0f, c.z);
        }

        public Vector3 StationWorld(BuildingDefinition b, StationSpot s) =>
            PlotCenter(b.plot) + new Vector3(s.position.x, floorTop + s.position.y, s.position.z);

        /// <summary>Waypoints from a building (or from a loose point when <paramref name="fromBuilding"/> is null) to a station.</summary>
        /// <summary>
        /// Spot number <paramref name="index"/> in the waiting line outside a building: beside its door, one dino
        /// after another along the front.
        /// </summary>
        public Vector3 QueueSpot(BuildingDefinition b, int index)
        {
            Vector3 inside = InsideDoor(b), outside = OutsideDoor(b), outward = outside - inside;
            outward.y = 0f;
            outward = outward.sqrMagnitude > 1e-4f ? outward.normalized : Vector3.back;
            Vector3 side = Vector3.Cross(Vector3.up, outward);
            return outside + outward * 0.5f + side * (1.4f + index * 1.45f); // (wider than the dinos' personal space)
        }

        /// <summary>Path from where a dino is to a spot in a building's waiting line.</summary>
        public void RouteToQueue(BuildingDefinition fromBuilding, Vector3 from, BuildingDefinition to, Vector3 spot, List<Vector3> result)
        {
            result.Clear();
            Vector3 startRoad;
            if (fromBuilding != null && fromBuilding != to)
            {
                result.Add(InsideDoor(fromBuilding));
                result.Add(OutsideDoor(fromBuilding));
                startRoad = RoadPoint(fromBuilding);
            }
            else startRoad = TownPaths.SnapToRoad(from, roadLines);
            result.Add(startRoad);
            TownPaths.RoadRoute(startRoad, RoadPoint(to), roadLines, result);
            result.Add(spot);
        }

        public void Route(BuildingDefinition fromBuilding, Vector3 from, BuildingDefinition to, StationSpot station, List<Vector3> result)
        {
            result.Clear();
            Vector3 startRoad;
            if (fromBuilding != null)
            {
                if (fromBuilding == to)
                {
                    result.Add(StationWorld(to, station));
                    return;
                }
                result.Add(InsideDoor(fromBuilding));
                result.Add(OutsideDoor(fromBuilding));
                startRoad = RoadPoint(fromBuilding);
            }
            else startRoad = TownPaths.SnapToRoad(from, roadLines);
            result.Add(startRoad);
            TownPaths.RoadRoute(startRoad, RoadPoint(to), roadLines, result);
            result.Add(OutsideDoor(to));
            result.Add(InsideDoor(to));
            result.Add(StationWorld(to, station));
        }
    }
}
