using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Town;
using UnityEngine;

namespace TinyRex.Dinos
{
    /// <summary>
    /// A dino walking around the town. Simple utility AI:
    ///  - adults with a job walk to a staff spot in their building and work there;
    ///  - everyone else picks the most urgent need, walks along the roads to a free spot in the building that refills
    ///    it, does the activity (sleep, eat, play…), then decides again;
    ///  - with nothing urgent they just hang around for a few seconds.
    /// Created at runtime by TownView (no scene setup).
    /// </summary>
    public sealed class DinoAgent : MonoBehaviour
    {
        private enum Mode { Idle, Walking, Using, Working, Waiting }

        /// <summary>Seconds a dino waits in line before it gives up and does something else.</summary>
        private const float Patience = 25f;
        private BuildingState queueAt;
        private bool toQueue;

        private TownView town;
        private DinoState dino;
        private Transform model;
        private DinoIdleVisual idle;
        private readonly List<Vector3> path = new List<Vector3>();
        private int pathIndex;
        private Mode mode;
        private BuildingState at, target;
        private int station = -1;
        private bool goingToWork;
        private float timer, walkPhase;

        public DinoState Dino => dino;
        /// <summary>Need the dino is walking to fix (for the thought bubble), or null.</summary>
        public NeedType? Thinking { get; private set; }
        public bool IsSleeping => mode == Mode.Using && idle != null && idle.Sleeping;
        public Vector3 HeadWorld => transform.position + Vector3.up * (1.9f * transform.localScale.y);

        public void Init(TownView town, DinoState dino, GameObject prefab)
        {
            this.town = town;
            this.dino = dino;
            if (prefab != null)
            {
                model = Instantiate(prefab, transform).transform;
                model.localPosition = Vector3.zero;
                model.localRotation = Quaternion.identity;
                idle = model.GetComponent<DinoIdleVisual>();
                Redress(); // what its species wears (clothes, ride), else the town's hat
            }
            RefreshScale();
            PlaceAtStart();
            // tap area (the town opens the dino's card when it is touched)
            var hit = gameObject.AddComponent<CapsuleCollider>();
            hit.center = new Vector3(0f, 0.85f, 0f);
            hit.radius = 0.65f;
            hit.height = 1.9f;
            hit.isTrigger = true;
        }

        /// <summary>Dresses it again (a piece for its species was bought, put on or taken off).</summary>
        public void Redress()
        {
            if (model == null) return;
            DinoOutfit.Dress(model.gameObject, dino.Species != null ? dino.Species.id : "", town.CurrentTown, town.SaveData);
            riding = DinoOutfit.IsRiding(model.gameObject);
        }

        /// <summary>On a skateboard, bike or car: it rolls instead of hopping.</summary>
        private bool riding;

        public void RefreshScale() => transform.localScale = Vector3.one * town.Model.Dinos.StageScale(dino);

        /// <summary>Job changed (or the dino grew up): drop what it's doing and decide again.</summary>
        public void Retask()
        {
            ReleaseStation();
            if (idle != null) idle.Sleeping = false;
            mode = Mode.Idle;
            timer = 0f;
        }

        /// <summary>Just hatched: appear in front of the building (where everyone can see it), then walk inside.</summary>
        public void HatchedAt(BuildingState nursery)
        {
            if (nursery == null) return;
            ReleaseStation();
            if (idle != null) idle.Sleeping = false;
            at = null;
            transform.position = town.Layout.OutsideDoor(nursery.Def);
            Vector3 inward = town.Layout.InsideDoor(nursery.Def) - transform.position;
            inward.y = 0f;
            if (inward.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(-inward); // face the street first
            mode = Mode.Idle;
            timer = 2.2f; // stand outside a moment so the player sees the new friend
        }

        private void PlaceAtStart()
        {
            BuildingState b = dino.HasJob ? town.Model.Get(dino.Job) : town.FindNursery();
            if (b == null || !b.Unlocked) b = town.RandomOpenBuilding();
            if (b == null) return;
            int idx = town.ReserveStation(b, dino.HasJob);
            if (idx < 0) idx = town.ReserveStation(b, !dino.HasJob);
            at = b;
            if (idx >= 0)
            {
                station = idx;
                StationSpot spot = b.Def.stations[idx];
                transform.position = town.Layout.StationWorld(b.Def, spot);
                transform.rotation = Quaternion.Euler(0f, spot.yaw, 0f);
                mode = dino.HasJob ? Mode.Working : Mode.Using;
                timer = Random.Range(1f, town.Model.Dinos.Config.visitSeconds);
                goingToWork = dino.HasJob;
                target = b;
            }
            else
            {
                transform.position = town.Layout.InsideDoor(b.Def);
                mode = Mode.Idle;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            switch (mode)
            {
                case Mode.Idle:
                    timer -= dt;
                    if (timer <= 0f) Decide();
                    break;
                case Mode.Walking:
                    Walk(dt);
                    break;
                case Mode.Using:
                    timer -= dt;
                    if (timer > 0f) break;
                    town.Model.Dinos.CompleteVisit(dino, at);
                    town.OnVisitDone(this, at);
                    ReleaseStation();
                    if (idle != null) idle.Sleeping = false;
                    mode = Mode.Idle;
                    timer = Random.Range(0.3f, 1.5f);
                    break;
                case Mode.Working:
                    if (dino.Job != (at != null ? at.Id : null)) Retask();
                    break;
                case Mode.Waiting:
                    timer -= dt;
                    if (queueAt != null && model != null) // look at the door now and then, a bit impatient
                    {
                        Vector3 look = town.Layout.InsideDoor(queueAt.Def) - transform.position;
                        look.y = 0f;
                        if (look.sqrMagnitude > 1e-3f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), dt * 4f);
                    }
                    if (timer > 0f) break;
                    LeaveQueue(); // waited long enough: go and do something else
                    mode = Mode.Idle;
                    timer = 0.2f;
                    break;
            }
            if (mode == Mode.Idle || mode == Mode.Walking) KeepApart(dt);
            if (model != null && mode != Mode.Walking) model.localPosition = Vector3.Lerp(model.localPosition, Vector3.zero, dt * 10f);
        }

        // ---- walking: direction, and getting unstuck ----
        private Vector3 walkDir;
        private float bestDist = float.MaxValue, stuckFor, dodge;
        private int progressIndex = -1;

        // ---- personal space: dinos never stand inside each other ----
        private static readonly List<DinoAgent> Everyone = new List<DinoAgent>();
        private void OnEnable() => Everyone.Add(this);
        private void OnDisable() => Everyone.Remove(this);

        /// <summary>
        /// Walking or waiting dinos step aside from each other (both move half) and around dinos busy at a spot
        /// (those stay put). Gentle, so walkers slide past each other instead of crossing through.
        /// </summary>
        private void KeepApart(float dt)
        {
            Vector3 pos = transform.position, push = Vector3.zero;
            float me = transform.localScale.x;
            foreach (DinoAgent other in Everyone)
            {
                if (other == this) continue;
                Vector3 d = pos - other.transform.position;
                d.y = 0f;
                float min = 0.62f * (me + other.transform.localScale.x) + 0.12f;
                float dist2 = d.sqrMagnitude;
                if (dist2 >= min * min) continue;
                float dist = Mathf.Sqrt(dist2);
                Vector3 dir = dist > 1e-3f ? d / dist : Quaternion.Euler(0f, (dino != null ? dino.Id.GetHashCode() & 255 : 0) * 1.41f, 0f) * Vector3.forward;
                bool otherMoves = other.mode == Mode.Idle || other.mode == Mode.Walking;
                push += dir * (min - dist) * (otherMoves ? 0.5f : 1f);
                // someone in front while walking: keep to the right and slide past (a straight push back would just
                // cancel the walk, and two dinos meeting head-on would stand nose to nose forever)
                if (mode == Mode.Walking && walkDir.sqrMagnitude > 0.5f && Vector3.Dot(walkDir, -dir) > 0.2f)
                    push += Vector3.Cross(Vector3.up, walkDir) * (min - dist) * 1.4f;
            }
            if (push.sqrMagnitude < 1e-6f) return;
            Vector3 move = push * Mathf.Clamp01(dt * 8f);
            float maxStep = 2.2f * dt;
            if (move.magnitude > maxStep) move = move.normalized * maxStep;
            transform.position = pos + move;
        }

        private void Decide()
        {
            Thinking = null;
            if (dino.HasJob)
            {
                BuildingState job = town.Model.Get(dino.Job);
                int idx = job != null ? town.ReserveStation(job, true) : -1;
                if (idx < 0 && job != null) idx = town.ReserveStation(job, false);
                if (idx >= 0)
                {
                    GoTo(job, idx, true);
                    return;
                }
            }
            // needs from most to least urgent: a free spot first; if all are full, a short line; else the next need
            if (town.Model.Dinos.UrgentNeed(dino).HasValue)
            {
                var order = new List<NeedType>();
                float urgent = town.Model.Dinos.Config.urgentNeed;
                for (int i = 0; i < dino.Save.needs.Length; i++) if (dino.Save.needs[i] < urgent) order.Add((NeedType)i);
                order.Sort((x, y) => dino.Save.needs[(int)x].CompareTo(dino.Save.needs[(int)y]));
                foreach (NeedType n in order)
                {
                    BuildingState b = town.FindBuildingFor(n);
                    int idx = b != null ? town.ReserveStation(b, false) : -1;
                    if (idx < 0) continue;
                    Thinking = n;
                    GoTo(b, idx, false);
                    return;
                }
                foreach (NeedType n in order)
                {
                    BuildingState q = town.FindQueueFor(n);
                    if (q == null) continue;
                    Thinking = n;
                    JoinQueue(q);
                    return;
                }
            }
            if (at == null)
            {
                // Out on the street with nothing urgent (e.g. just hatched): go home to the Nursery.
                BuildingState home = town.FindNursery();
                int idx = home != null && home.Unlocked ? town.ReserveStation(home, false) : -1;
                if (idx >= 0)
                {
                    GoTo(home, idx, false);
                    return;
                }
            }
            timer = Random.Range(1.5f, 4f); // nothing to do: hang around
        }

        private void GoTo(BuildingState b, int idx, bool work)
        {
            ReleaseStation();
            station = idx;
            target = b;
            goingToWork = work;
            town.Layout.Route(at != null ? at.Def : null, transform.position, b.Def, b.Def.stations[idx], path);
            pathIndex = 0;
            mode = Mode.Walking;
        }

        // ---------- waiting in line ----------
        private void JoinQueue(BuildingState b)
        {
            ReleaseStation();
            queueAt = b;
            int place = town.JoinQueue(b, this);
            town.Layout.RouteToQueue(at != null ? at.Def : null, transform.position, b.Def, town.Layout.QueueSpot(b.Def, place), path);
            at = null;
            pathIndex = 0;
            toQueue = true;
            mode = Mode.Walking;
        }

        /// <summary>Someone ahead left the line: step up to the new place.</summary>
        public void QueuePlaceChanged(int place)
        {
            if (queueAt == null) return;
            Vector3 spot = town.Layout.QueueSpot(queueAt.Def, place);
            if (mode == Mode.Waiting || (mode == Mode.Walking && toQueue && pathIndex >= path.Count - 1))
            {
                path.Clear();
                path.Add(spot);
                pathIndex = 0;
                toQueue = true;
                mode = Mode.Walking;
            }
            else if (mode == Mode.Walking && toQueue && path.Count > 0) path[path.Count - 1] = spot;
        }

        /// <summary>A spot inside became free and it's this dino's turn.</summary>
        public void GrantStation(BuildingState b, int idx)
        {
            queueAt = null;
            toQueue = false;
            at = null;
            GoTo(b, idx, false);
        }

        private void LeaveQueue()
        {
            if (queueAt == null) return;
            BuildingState b = queueAt;
            queueAt = null;
            toQueue = false;
            town.LeaveQueue(b, this);
        }

        private void Walk(float dt)
        {
            if (pathIndex >= path.Count)
            {
                Arrive();
                return;
            }
            float speed = town.Model.Dinos.Config.walkSpeed * Mathf.Lerp(0.75f, 1f, transform.localScale.x);
            Vector3 next = path[pathIndex], pos = transform.position, delta = next - pos;
            float step = speed * dt;
            Vector3 flat = new Vector3(delta.x, 0f, delta.z);
            walkDir = flat.sqrMagnitude > 1e-4f ? flat.normalized : Vector3.zero;

            // stuck (blocked by others and not getting closer): side-step to the right for a moment
            float distLeft = flat.magnitude;
            // (getting closer, a new waypoint or a new path all count as progress)
            if (pathIndex != progressIndex || distLeft < bestDist - 0.15f || distLeft > bestDist + 0.5f) { progressIndex = pathIndex; bestDist = distLeft; stuckFor = 0f; }
            else if ((stuckFor += dt) > 1.2f) { dodge = 0.7f; stuckFor = 0f; bestDist = distLeft; }
            if (dodge > 0f)
            {
                dodge -= dt;
                transform.position += Vector3.Cross(Vector3.up, walkDir) * speed * 0.8f * dt;
                pos = transform.position;
                delta = next - pos;
            }

            if (delta.magnitude <= step)
            {
                transform.position = next;
                pathIndex++;
            }
            else transform.position = pos + delta.normalized * step;
            if (flat.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), dt * 10f);
            walkPhase += dt * speed * 3.2f;
            if (model != null) model.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(walkPhase)) * (riding ? 0.025f : 0.14f));
        }

        private void Arrive()
        {
            if (toQueue)
            {
                toQueue = false;
                mode = Mode.Waiting;
                timer = Patience;
                return;
            }
            at = target;
            Thinking = null;
            if (at == null || station < 0 || station >= at.Def.stations.Count)
            {
                mode = Mode.Idle;
                timer = 1f;
                return;
            }
            StationSpot spot = at.Def.stations[station];
            transform.rotation = Quaternion.Euler(0f, spot.yaw, 0f);
            if (goingToWork)
            {
                mode = Mode.Working;
                return;
            }
            mode = Mode.Using;
            timer = town.Model.Dinos.Config.visitSeconds;
            if (idle != null) idle.Sleeping = spot.sleepy;
        }

        private void ReleaseStation()
        {
            LeaveQueue();
            int s = station;
            station = -1; // cleared first: freeing the spot may let the next dino in line take it
            if (s >= 0 && target != null) town.ReleaseStation(target, s);
        }

        private void OnDestroy()
        {
            if (town != null) ReleaseStation();
        }
    }
}
