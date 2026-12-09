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
            target = b;
            TownLayout layout = town.Layout;
            Vector3 door = layout.OutsideDoor(b.Def);
            Vector3 aside = (door - layout.PlotCenter(b.Def.plot)).normalized;
            Vector3 spot = door + Vector3.Cross(Vector3.up, aside) * 1.2f + aside * 0.4f; // stand next to the doorway
            // already there (the next quest is at the same place): stay put, no walk to the road and back (that
            // looked like a spin right after his dance)
            if ((transform.position - spot).sqrMagnitude < 1.5f * 1.5f)
            {
                path.Clear();
                pathIndex = 0;
                pendingGo = null;
                return;
            }
            // dancing: finish the dance first, then set off
            if (joy > 0f) { pendingGo = b; return; }
            pendingGo = null;
            path.Clear();
            Vector3 from = TownPaths.SnapToRoad(transform.position, layout.roadLines);
            if ((transform.position - from).sqrMagnitude > 0.05f) path.Add(from);
            TownPaths.RoadRoute(from, layout.RoadPoint(b.Def), layout.roadLines, path);
            path.Add(spot);
            pathIndex = 0;
            // a short hop over: he side-steps facing the player instead of turning his back and turning round again
            float length = 0f;
            Vector3 p = transform.position;
            foreach (Vector3 q in path) { length += Vector3.Distance(p, q); p = q; }
            shortWalk = length < 4f;
        }

        private BuildingState pendingGo;
        private bool shortWalk;

        // ---------- celebrations: five dances, a different one each time ----------
        private const float DanceSeconds = 1.4f;
        private int dance = -1, lastDance = -1;
        private Vector3 baseScale = Vector3.one;
        private bool scaleKnown;

        /// <summary>A happy dance (a random one, never the same twice in a row).</summary>
        public void Celebrate()
        {
            int pick = Random.Range(0, 5);
            if (pick == lastDance) pick = (pick + 1 + Random.Range(0, 4)) % 5;
            dance = lastDance = pick;
            joy = DanceSeconds;
        }

        public void Talk(float seconds) => talk = Mathf.Max(talk, seconds);

        // ---------- going places: the spot the player is shown, else a stroll between open places ----------
        private BuildingState target;
        private float lastFollow = -999f, idleFor;

        /// <summary>Walks to the place the player is being shown (ignored if he's already going there).</summary>
        public void Follow(BuildingState b)
        {
            if (b == null) return;
            lastFollow = Time.time;
            if (b == target) return;
            GoTo(b);
        }

        /// <summary>Plays the current dance on the model (t = 0…1).</summary>
        private void Dance(float t, float dt)
        {
            if (model == null) return;
            if (!scaleKnown) { baseScale = model.localScale; scaleKnown = true; }
            float s = Mathf.Sin(t * Mathf.PI); // 0 → 1 → 0 over the dance
            Vector3 pos = Vector3.zero, scale = Vector3.one;
            Quaternion rot = Quaternion.identity;
            switch (dance)
            {
                case 0: // pogo: three springy hops, stretching up in the air and squashing on landing (no turning)
                {
                    float h = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f));
                    pos.y = h * 0.6f;
                    float squash = 1f - h; // on the ground
                    scale = new Vector3(1f + squash * 0.12f * s - h * 0.06f, 1f - squash * 0.14f * s + h * 0.1f, 1f + squash * 0.12f * s - h * 0.06f);
                    break;
                }
                case 1: // side shuffle: steps left and right, rocking, little hops
                    pos.x = Mathf.Sin(t * Mathf.PI * 4f) * 0.35f;
                    pos.y = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 8f)) * 0.15f;
                    rot = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 4f) * 14f);
                    break;
                case 2: // big jump: crouch, one high jump stretching up (no flip, no turning), squash on landing
                {
                    float crouch = t < 0.15f ? Mathf.Sin(t / 0.15f * Mathf.PI) : 0f;
                    float air = Mathf.Clamp01((t - 0.15f) / 0.65f);
                    pos.y = Mathf.Sin(air * Mathf.PI) * 1.2f;
                    float stretch = Mathf.Sin(air * Mathf.PI), land = t > 0.8f ? Mathf.Sin((t - 0.8f) / 0.2f * Mathf.PI) : 0f, squash = crouch + land;
                    scale = new Vector3(1f + squash * 0.15f - stretch * 0.06f, 1f - squash * 0.18f + stretch * 0.12f, 1f + squash * 0.15f - stretch * 0.06f);
                    break;
                }
                case 3: // happy wiggle: quick squash and stretch with a wobbly roll
                {
                    float w = Mathf.Sin(t * Mathf.PI * 10f);
                    scale = new Vector3(1f - w * 0.1f * s, 1f + w * 0.14f * s, 1f - w * 0.1f * s);
                    rot = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 7f) * 12f * s); // rolls side to side, never turns
                    pos.y = s * 0.2f;
                    break;
                }
                default: // cheer: leans back and forth like shouting hooray, with bouncy hops
                    rot = Quaternion.Euler(Mathf.Sin(t * Mathf.PI * 4f) * 18f, 0f, 0f);
                    pos.y = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 4f)) * 0.45f;
                    scale = Vector3.one * (1f + s * 0.06f);
                    break;
            }
            model.localPosition = pos;
            model.localRotation = rot;
            model.localScale = Vector3.Scale(baseScale, scale);
        }

        private void ResetPose()
        {
            if (model == null) return;
            model.localRotation = Quaternion.identity;
            if (scaleKnown) model.localScale = baseScale;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool dancing = joy > 0f;
            joy = Mathf.Max(0f, joy - dt);
            if (dancing && joy <= 0f)
            {
                ResetPose();
                if (pendingGo != null) GoTo(pendingGo); // the dance is over: now walk to the next place
            }
            talk = Mathf.Max(0f, talk - dt);
            // nothing to show for a while: stroll over to another open place now and then
            if (pathIndex >= path.Count && joy <= 0f && Time.time - lastFollow > 20f)
            {
                idleFor += dt;
                if (idleFor > Random.Range(14f, 22f))
                {
                    idleFor = 0f;
                    BuildingState next = town != null ? town.RandomOpenBuilding() : null;
                    if (next != null && next != target) GoTo(next);
                }
            }
            else idleFor = 0f;
            if (pathIndex < path.Count)
            {
                Vector3 next = path[pathIndex], delta = next - transform.position;
                float step = speed * dt;
                if (delta.magnitude <= step)
                {
                    transform.position = next;
                    ++pathIndex; // arrived: the idle code below turns him smoothly back to the player
                }
                else transform.position += delta.normalized * step;
                var flat = new Vector3(delta.x, 0f, delta.z);
                if (shortWalk) FaceCamera(dt * 6f); // a few steps: keep facing the player
                else if (flat.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), dt * 10f);
                phase += dt * speed * 3f;
                if (model != null) model.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(phase)) * 0.18f);
                return;
            }
            if (joy > 0f)
            {
                Dance(1f - joy / DanceSeconds, dt);
                FaceCamera(dt * 6f); // the dances move only the model: his body keeps facing the player
                return;
            }
            phase += dt * (talk > 0f ? 6f : 2f);
            float hop = talk > 0f ? Mathf.Abs(Mathf.Sin(phase)) * 0.18f : (Mathf.Sin(phase) * 0.5f + 0.5f) * 0.05f;
            if (model != null) model.localPosition = Vector3.up * hop;
            FaceCamera(dt * 6f);
        }

        private void FaceCamera(float blend = 1f)
        {
            Camera cam = town != null ? town.Cam : null;
            if (cam == null) return;
            // the camera's view direction (orthographic: the same everywhere, so he doesn't swivel while the camera pans)
            Vector3 toCam = -cam.transform.forward;
            toCam.y = 0f;
            if (toCam.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toCam), Mathf.Clamp01(blend));
        }
    }
}
