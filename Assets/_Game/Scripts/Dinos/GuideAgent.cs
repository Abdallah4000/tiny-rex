using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Town;
using UnityEngine;

namespace TinyRex.Dinos
{
    /// <summary>
    /// Pip, the guide dino, in the 3D town. Walks along the roads to the door of the building the current quest is
    /// about, then waits there facing the camera with a little bounce. Hops while talking and jumps for joy when a
    /// quest is done. Created at runtime by TownView from the guide prefab.
    /// </summary>
    public sealed class GuideAgent : MonoBehaviour
    {
        private TownView town;
        private Transform model;
        private readonly List<Vector3> path = new List<Vector3>();
        private int pathIndex;
        private float phase, joy, talk;

        [Tooltip("Walking speed (units per second).")]
        [Min(0.1f)] [SerializeField] private float speed = 4.5f;

        public bool IsWalking => pathIndex < path.Count;
        public Vector3 HeadWorld => transform.position + Vector3.up * 2.2f;

        public void Init(TownView town, GameObject prefab, Vector3 start)
        {
            this.town = town;
            if (prefab != null)
            {
                model = Instantiate(prefab, transform).transform;
                model.localPosition = Vector3.zero;
                var idle = model.GetComponent<DinoIdleVisual>();
                if (idle != null) idle.Sleeping = false;
            }
            transform.position = start;
            FaceCamera();
        }

        /// <summary>Walk to the outside of a building's door (null = the road in front of the Nursery).</summary>
        public void GoTo(BuildingState b)
        {
            if (b == null) b = town.FindNursery();
            if (b == null) return;
            TownLayout layout = town.Layout;
            path.Clear();
            Vector3 from = TownPaths.SnapToRoad(transform.position, layout.roadLines);
            if ((transform.position - from).sqrMagnitude > 0.05f) path.Add(from);
            TownPaths.RoadRoute(from, layout.RoadPoint(b.Def), layout.roadLines, path);
            Vector3 door = layout.OutsideDoor(b.Def);
            Vector3 aside = (door - layout.PlotCenter(b.Def.plot)).normalized;
            path.Add(door + Vector3.Cross(Vector3.up, aside) * 1.2f + aside * 0.4f); // stand next to the doorway
            pathIndex = 0;
        }

        public void Celebrate() => joy = 1.2f;
        public void Talk(float seconds) => talk = Mathf.Max(talk, seconds);

        private void Update()
        {
            float dt = Time.deltaTime;
            joy = Mathf.Max(0f, joy - dt);
            talk = Mathf.Max(0f, talk - dt);
            if (pathIndex < path.Count)
            {
                Vector3 next = path[pathIndex], delta = next - transform.position;
                float step = speed * dt;
                if (delta.magnitude <= step)
                {
                    transform.position = next;
                    if (++pathIndex >= path.Count) FaceCamera();
                }
                else transform.position += delta.normalized * step;
                var flat = new Vector3(delta.x, 0f, delta.z);
                if (flat.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), dt * 10f);
                phase += dt * speed * 3f;
                if (model != null) model.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(phase)) * 0.18f);
                return;
            }
            phase += dt * (joy > 0f ? 9f : talk > 0f ? 6f : 2f);
            float hop = joy > 0f ? Mathf.Abs(Mathf.Sin(phase)) * 0.7f : talk > 0f ? Mathf.Abs(Mathf.Sin(phase)) * 0.18f : (Mathf.Sin(phase) * 0.5f + 0.5f) * 0.05f;
            if (model != null) model.localPosition = Vector3.up * hop;
            if (joy > 0f) transform.Rotate(0f, dt * 540f, 0f);
            else FaceCamera(dt * 6f);
        }

        private void FaceCamera(float blend = 1f)
        {
            Camera cam = town != null ? town.Cam : null;
            if (cam == null) return;
            Vector3 toCam = cam.transform.position - transform.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toCam), Mathf.Clamp01(blend));
        }
    }
}
