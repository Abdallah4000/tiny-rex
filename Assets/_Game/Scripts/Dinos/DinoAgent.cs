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
        private enum Mode { Idle, Walking, Using, Working }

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
            }
            if (model != null && mode != Mode.Walking) model.localPosition = Vector3.Lerp(model.localPosition, Vector3.zero, dt * 10f);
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
            NeedType? need = town.Model.Dinos.UrgentNeed(dino);
            if (need.HasValue)
            {
                BuildingState b = town.FindBuildingFor(need.Value);
                int idx = b != null ? town.ReserveStation(b, false) : -1;
                if (idx >= 0)
                {
                    Thinking = need;
                    GoTo(b, idx, false);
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
            if (delta.magnitude <= step)
            {
                transform.position = next;
                pathIndex++;
            }
            else transform.position = pos + delta.normalized * step;
            Vector3 flat = new Vector3(delta.x, 0f, delta.z);
            if (flat.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), dt * 10f);
            walkPhase += dt * speed * 3.2f;
            if (model != null) model.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(walkPhase)) * 0.14f);
        }

        private void Arrive()
        {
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
            if (station >= 0 && target != null) town.ReleaseStation(target, station);
            station = -1;
        }

        private void OnDestroy()
        {
            if (town != null) ReleaseStation();
        }
    }
}
