using System;
using System.Collections.Generic;
using EFT;
using EFT.Interactive;
using HarmonyLib;
using UnityEngine;
using UnityEngine.AI;

// The navigation link follows the physical span even on leaves whose authored
// DoorForward is the normal. EFT also needs the span for its breach-side test.
internal sealed class PassageDoorways128 : MonoBehaviour
{
    public PassageDoorways128(IntPtr pointer) : base(pointer) { }
    static PassageDoorways128 current;
    readonly Dictionary<Door, Leaf> leaves = new Dictionary<Door, Leaf>(144);
    readonly Dictionary<BotOwner, DoorApproach> approaches = new Dictionary<BotOwner, DoorApproach>();
    readonly Dictionary<Vector2Int, List<Leaf>> cells = new Dictionary<Vector2Int, List<Leaf>>();
    readonly Harmony hooks = new Harmony("local.passage.runtime.door-motion");
    const float CellSize = 5f;
    const float CarveRange = 5f;
    const float CarveLinger = 2f;
    float next;
    int seen;

    sealed class Leaf
    {
        internal readonly NavMeshDoorLink Link;
        internal readonly Door Door;
        internal readonly BoxCollider Box;
        internal readonly Vector3 Pivot;
        internal readonly float Width, Thickness;
        internal EDoorState State;
        internal float RetryAfter;
        internal BotOwner Pending;
        internal float Radius;
        internal float NearbyUntil;
        readonly bool travelOffice;
        internal Vector3 CarvedDirection;
        Vector3 lastSpan, previousSpan;
        int lastFrame = -2;

        internal Leaf(NavMeshDoorLink link, Door door, BoxCollider box, Vector3 radius)
        {
            Link = link;
            Door = door;
            travelOffice = door.Id == "passazh_public_119_0";
            Box = box;
            Pivot = door.transform.position;
            State = door.DoorState;
            Width = radius.magnitude * 2f;
            Vector3 size = Vector3.Scale(box.size, box.transform.lossyScale);
            Thickness = Mathf.Min(Mathf.Abs(size.x), Mathf.Abs(size.z));
        }

        // Recompute from the live box, including doors which swing either way.
        internal Vector3 Span()
        {
            Vector3 v = Box.transform.TransformPoint(Box.center) - Pivot;
            v.y = 0f;
            return v * 2f;
        }

        internal Vector3 PreviousSpan(Vector3 span)
        {
            // Share the previous pose between bots. A gap means nobody was
            // sampling this swing, so never apply several frames at once.
            int frame = Time.frameCount;
            if (frame != lastFrame)
            {
                previousSpan = frame == lastFrame + 1 ? lastSpan : span;
                lastFrame = frame;
            }
            lastSpan = span;
            return previousSpan;
        }

        internal void Align()
        {
            var l = Link;
            Vector3 span = Span();
            Quaternion inverse = Quaternion.Inverse(Door.GetDoorRotation(Door.CurrentAngle));
            Vector3 At(float angle) => Door.GetDoorRotation(angle) * inverse * span;
            // Both BotDoorOpener and ORBIT test against the bot's chest.
            l.BottomY = Pivot.y;
            l.Open1 = l.Close1 = Pivot + Vector3.up;
            l.Open2 = l.Open1 + At(Door.CloseAngle);
            float swing = Door.OpenAngle;
            l.Close2_Normal = l.Close1 + At(swing);
            l.Close2_Breach = l.Close1 + At(swing - Mathf.Sign(swing - Door.CloseAngle) * 16f);
            l.MidOpen = (l.Open1 + l.Open2) * .5f;
            l.MidClose = (l.Close1 + l.Close2_Normal) * .5f;
            l.segmentOpen = null;
            l.segmentClose = null;
            Place(l.Carver_Closed, l.Open2 - l.Open1);
            Place(l.Carver_Opened, l.Close2_Normal - l.Close1);
            Place(l.Carver_Breached, l.Close2_Breach - l.Close1);
            CarvedDirection = Vector3.zero;
        }

        void Place(NavMeshObstacle obstacle, Vector3 span)
        {
            if (!obstacle) return;
            // The route into the travel office turns back around the free
            // end. Only pad the open leaf's navigation cut, never the box,
            // interaction points, closed door or breach link.
            bool turn = travelOffice && obstacle == Link.Carver_Opened;
            float tip = turn ? .66f : 0f;
            if (turn) span += span.normalized * tip;
            obstacle.transform.SetPositionAndRotation(Pivot + span * .5f + Vector3.up * .8f,
                Quaternion.LookRotation(Vector3.Cross(span, Vector3.up), Vector3.up));
            obstacle.size = new Vector3(Width + tip, 1.6f, Thickness + (turn ? .58f : 0f));
        }

        internal void Refresh(float now)
        {
            if (!Link || !Door || !Box) return;
            var state = Door.DoorState;
            if (state != State)
            {
                Pending = null;
                if (state == EDoorState.Shut) RetryAfter = now + 3.5f;
                if (state == EDoorState.Open) Link.LastOpenByBotTime = now;
                State = state;
            }
            // Waypoints enables two hypothetical swings. Only the occupied
            // pose may cut the NavMesh. Locked-state carving remains native.
            var other = Link.Carver_Breached;
            if (other && other.carving) other.carving = false;
            if (other && other.enabled) other.enabled = false;
            var open = Link.Carver_Opened;
            if (!open) return;
            bool standing = state == EDoorState.Open && Box.enabled && Box.gameObject.activeInHierarchy;
            if (standing)
            {
                Vector3 actual = Span();
                if ((actual - CarvedDirection).sqrMagnitude > .0001f)
                {
                    Place(open, actual);
                    CarvedDirection = actual;
                    Link.Close2_Normal = Link.Close1 + actual;
                    Link.MidClose = Link.Close1 + actual * .5f;
                    Link.segmentClose = null;
                }
            }
            if (open.enabled != standing) open.enabled = standing;
            // Far-away open leaves can exhaust Unity's path query on the
            // opposite side of the yard. Keep the physical guard everywhere
            // and cut only the occupied side on an approaching bot's floor.
            // D119 is approached diagonally from outside the five metre
            // trigger. Include its turn when planning the initial route.
            bool carve = standing && (travelOffice || now < NearbyUntil);
            if (open.carving != carve) open.carving = carve;
        }
    }

    static Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.z / CellSize));

    // Doors may snap shut when the raid state arrives after squad placement.
    // The live collider tests the current pose. Open1/Open2 bound the shut
    // leaf, including its free end and both halves of a double door.
    internal static bool BlocksPartner(Vector3 feet)
    {
        if (!current || !current.cells.TryGetValue(Cell(feet), out var nearby)) return false;
        foreach (var leaf in nearby)
        {
            if (!leaf.Link || Mathf.Abs(feet.y - leaf.Pivot.y) > 1.25f) continue;
            Vector3 segment = leaf.Link.Open2 - leaf.Link.Open1;
            Vector3 offset = feet - leaf.Pivot;
            segment.y = offset.y = 0f;
            if (segment.sqrMagnitude < .0001f) continue;
            float t = Mathf.Clamp01(Vector3.Dot(offset, segment) / segment.sqrMagnitude);
            float clearance = .4f + .012f + .5f * leaf.Thickness;
            if ((offset - segment * t).sqrMagnitude < clearance * clearance) return true;
        }
        return false;
    }

    void Bind(NavMeshDoorLink link)
    {
        if (!link || !link.Door) return;
        var door = link.Door;
        if (door.gameObject.scene != gameObject.scene || !door.Operatable ||
            door.Id == null || !door.Id.StartsWith("passazh_", StringComparison.Ordinal) ||
            door.Collider == null) return;
        var box = door.Collider.TryCast<BoxCollider>();
        if (!box || box.isTrigger) return;

        if (leaves.TryGetValue(door, out var existing))
        {
            if (existing.Link == link) existing.Align();
            return;
        }
        Vector3 offset = box.transform.TransformPoint(box.center) - door.transform.position;
        offset.y = 0f;
        Vector3 size = Vector3.Scale(box.size, box.transform.lossyScale);
        float width = Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.z));
        // Hinged rectangular leaves only. Do not reinterpret unrelated shapes.
        if (width < .4f || Mathf.Abs(2f * offset.magnitude - width) > .04f) return;
        var leaf = new Leaf(link, door, box, offset);
        leaf.Align();
        leaves.Add(door, leaf);
        // Include both possible swing sides and a margin for swept bot motion.
        var margin = Vector3.one * (leaf.Width + 2f);
        var min = Cell(leaf.Pivot - margin);
        var max = Cell(leaf.Pivot + margin);
        for (int x = min.x; x <= max.x; x++)
        for (int z = min.y; z <= max.y; z++)
        {
            var key = new Vector2Int(x, z);
            if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<Leaf>();
            list.Add(leaf);
        }
    }

    [HarmonyPatch(typeof(NavMeshDoorLink), nameof(NavMeshDoorLink.SetDoor))]
    internal static class Binding
    {
        static void Postfix(NavMeshDoorLink __instance)
        {
            if (current) current.Bind(__instance);
        }
    }

    void OnEnable()
    {
        current = this;
        foreach (var link in GetComponentsInChildren<NavMeshDoorLink>(true)) Bind(link);
        hooks.Patch(AccessTools.Method(typeof(MovementContext), nameof(MovementContext.DirectApplyMotion)),
            prefix: new HarmonyMethod(typeof(PassageDoorways128), nameof(LimitMotion)));
        hooks.Patch(AccessTools.Method(typeof(BotPointControl), nameof(BotPointControl.SetWay)),
            prefix: new HarmonyMethod(typeof(PassageDoorways128), nameof(FirstPatrol)));
    }

    void OnDisable()
    {
        if (current != this) return;
        current = null;
        hooks.UnpatchSelf();
        cells.Clear();
        leaves.Clear();
        approaches.Clear();
    }

    void LateUpdate()
    {
        float now = Time.time;
        if (now < next) return;
        next = now + .1f;
        var bots = Comfort.Common.Singleton<GameWorld>.Instantiated
            ? Comfort.Common.Singleton<GameWorld>.Instance?.AllAlivePlayersList : null;
        for (int i = 0; bots != null && i < bots.Count; i++)
        {
            var bot = bots[i];
            if (!bot || !bot.gameObject.activeInHierarchy || bot.AIData?.BotOwner == null) continue;
            Vector3 p = bot.Position;
            foreach (var leaf in leaves.Values)
            {
                Vector3 v = p - leaf.Pivot;
                if (Mathf.Abs(v.y) > 1.65f || v.x * v.x + v.z * v.z > CarveRange * CarveRange) continue;
                // Avoid rapid recarves as an actor walks along the boundary.
                leaf.NearbyUntil = now + CarveLinger;
            }
        }
        foreach (var leaf in leaves.Values)
        {
            leaf.Refresh(now);
            if (leaf.Pending) RetryOpen(leaf, now);
        }
        if (seen == leaves.Count) return;
        seen = leaves.Count;
        PassageClimate.Log.LogInfo("P128 Passage door links=" + seen);
    }


    // ZoneMain spans several levels. Prefer a local, reachable first patrol
    // for a basement Scav. Keep native assignment and all subsequent orders.
    static void FirstPatrol(BotPointControl __instance, ref PatrolWay __0)
    {
        var map = current;
        if (!map || __instance.Way || !__0 || __0.PatrolType != PatrolType.patrolling ||
            __0.gameObject.scene != map.gameObject.scene) return;
        var bot = __instance._owner;
        if (!bot || bot.Profile?.Info?.Settings?.Role != WildSpawnType.assault) return;
        Vector3 p = bot.Position;
        var ways = bot.BotsGroup?.BotZone?.PatrolWays;
        if (p.y > -2.05f || ways == null || !NavMesh.SamplePosition(p, out var from, .75f, NavMesh.AllAreas))
            return;
        var path = new NavMeshPath();
        float shortest = float.PositiveInfinity;
        foreach (var way in ways)
        {
            if (!way || way.PatrolType != PatrolType.patrolling ||
                !way.name.StartsWith("Route128_Basement_", StringComparison.Ordinal) || !way.HaveFreeSpace()) continue;
            foreach (var point in way.Points)
            {
                if (!point || point.Owner != null) continue;
                Vector3 target = point.transform.position;
                if ((target - from.position).sqrMagnitude >= shortest * shortest ||
                    !NavMesh.CalculatePath(from.position, target, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;
                var corners = path.corners;
                float length = 0f;
                for (int i = 1; i < corners.Length; i++)
                {
                    if (corners[i].y > -2.05f) { length = float.PositiveInfinity; break; }
                    length += Vector3.Distance(corners[i-1], corners[i]);
                }
                if (corners.Length > 0 && length < shortest)
                {
                    __0 = way;
                    shortest = length;
                }
            }
        }
    }
    // Only the moving collider of a registered Passage leaf constrains this step.
    static void LimitMotion(MovementContext __instance, ref Vector3 __0)
    {
        var player = __instance._player;
        var owner = current;
        // SAIN's MovementContextIsAIPatch returns false even for bots.
        // ORBIT also masks that property while controlling an actor.
        if (!owner || !player || player.AIData?.BotOwner == null) return;
        owner.Guard(player.AIData.BotOwner, __instance.TransformPosition, __instance.CharacterController.radius, ref __0);
    }

    // Let EFT finish its interactions before applying a door or corner correction.
    static bool Busy(BotOwner bot)
    {
        var player = bot.GetPlayer;
        if (!player || player.HandsController?.TryCast<Player.MedsController>() != null || bot.DoorOpener?.Interacting == true)
            return true;
        var med = bot.Medecine;
        var loot = bot.LootOpener;
        return med?.Using == true || med?.FirstAid?.Using == true || med?.SurgicalKit?.Using == true ||
            med?.Stimulators?.Using == true || (loot != null && loot._traversingLink && loot._traversingEnd > Time.time);
    }

    // Resolve only the current physical displacement against a collider.
    // A closed operable leaf is handled separately, outside the collision hook.
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    void Approach(BotOwner bot, Vector3 pos, float radius, ref Vector3 motion)
    {
        var planar = new Vector3(motion.x, 0f, motion.z);
        if (planar.sqrMagnitude < 1e-10f || planar.sqrMagnitude > .32f * .32f) return;
        if (!approaches.TryGetValue(bot, out var state))
            approaches.Add(bot, state = new DoorApproach());
        float now = Time.time;
        if (bot.Memory?.GoalEnemy?.IsVisible == true || Busy(bot))
        {
            state.Reset();
            return;
        }
        if (state.Guide(pos, ref motion, now) || !state.AtSameSpot(pos, now)) return;
        var direction = planar.normalized;
        var closed = ClosedContact(pos, radius, direction);
        if (closed != null)
        {
            if (now >= closed.RetryAfter && !closed.Pending)
            {
                closed.Pending = bot;
                closed.Radius = radius;
            }
            return;
        }
        if (FindLane(pos, radius, direction, out var normal, out var target) ||
            YardLane(pos, radius, direction, out normal, out target))
        {
            state.Begin(pos, -normal, (target - pos).normalized, target, now);
            state.Guide(pos, ref motion, now);
        }
    }

    // Recorded ground-floor corners where the straight combat input
    // can keep aiming at a static collider instead of the next NavMesh turn.
    // Use the short side of the object that the recorded exits cleared.
    static bool YardLane(Vector3 pos, float radius, Vector3 intent, out Vector3 normal, out Vector3 target)
    {
        normal = target = Vector3.zero;
        if (Mathf.Abs(pos.y) > .25f) return false;
        Vector3 offset;
        string expected;
        if (Mathf.Abs(pos.x + 55.78f) < .42f && Mathf.Abs(pos.z - 29.33f) < .45f)
        {
            expected = "Plant_cargo_blue";
            normal = Vector3.right;
            offset = new Vector3(.12f, 0f, 30.39f - pos.z);
        }
        else if (Mathf.Abs(pos.x - 4.37f) < .16f && Mathf.Abs(pos.z - 18.37f) < .17f)
        {
            expected = "Support104 Env47_1110";
            normal = Vector3.right;
            // The wheel cuts across the straight line along the cart.
            // Step just outside its corner, then return control to the bot.
            offset = new Vector3(.18f, 0f, .15f);
        }
        else if (Mathf.Abs(pos.x - 56.05f) < .36f && Mathf.Abs(pos.z + 28.72f) < .35f)
        {
            expected = "Market_100_Metal_table_01";
            normal = Vector3.forward;
            offset = new Vector3(55.47f - pos.x, 0f, .12f);
        }
        else if (Mathf.Abs(pos.x + 50.33f) < .32f && Mathf.Abs(pos.z + 18.38f) < .36f)
        {
            // Oblique diner frontage. Follow the return away from the glazing.
            expected = "skin";
            normal = new Vector3(-.8341f, 0f, -.5515f);
            offset = new Vector3(.56f, 0f, -1.06f);
        }
        else if (Mathf.Abs(pos.x + 57.39f) < .19f && Mathf.Abs(pos.z - 15.64f) < .24f)
        {
            // Narrow recess between the cable spools. Back out before turning.
            expected = "Cargo_032_Cabel_pallet_01";
            normal = Vector3.back;
            offset = new Vector3(.08f, 0f, -.66f);
        }
        else if (Mathf.Abs(pos.x - 34.96f) < .17f && Mathf.Abs(pos.z - 4.59f) < .16f)
        {
            // The post office leaf is pinned open. Back out past the free end,
            // without treating the panel or the frame as an interactive door.
            expected = "door";
            normal = new Vector3(-.84f, 0f, -.5426f);
            offset = new Vector3(34.37f - pos.x, 0f, 3.44f - pos.z);
        }
        else if (Mathf.Abs(pos.x - 37.61f) < .26f && Mathf.Abs(pos.z - 9.24f) < .15f)
        {
            expected = "railing";
            normal = Vector3.forward;
            offset = new Vector3(38.11f - pos.x, 0f, .12f);
        }
        else if (Mathf.Abs(pos.x + 53.47f) < .24f && Mathf.Abs(pos.z - 50.47f) < .16f)
        {
            // Inside the boiler room, clear the return wall before heading
            // toward the wide gate. The matching outside face is excluded.
            expected = "wall";
            normal = new Vector3(-.64f, 0f, .768375f);
            // Pass between the stone skirting and the electrical cabinet.
            offset = new Vector3(-54.174f - pos.x, 0f, 50.631f - pos.z);
        }
        else if (Mathf.Abs(pos.x + 61.13f) < .26f && Mathf.Abs(pos.z - 50.47f) < .16f)
        {
            // Pull clear of the door edge before passing the west jamb.
            expected = "wall";
            normal = Vector3.forward;
            offset = new Vector3(-60.26f - pos.x, 0f, 51.10f - pos.z);
        }
        else return false;
        if (Vector3.Dot(intent, normal) > -.75f ||
            !Physics.CapsuleCast(pos + Vector3.up * .62f, pos + Vector3.up * 1.22f, radius * .7f,
                intent, out var h, .34f, 1 << 11, QueryTriggerInteraction.Ignore) ||
            (h.collider.name != expected && !(expected == "door" && h.collider.name == "Д075 · полотно на упоре") &&
             !(expected == "wall" && h.collider.name == "Plant_stone"))) return false;
        // The controller can be slightly inside the baked edge. Start
        // on its free side, test the actual sweep from the feet as well.
        var start = pos + normal * .12f;
        var end = pos + offset;
        if (!NavMesh.SamplePosition(start, out var a, .31f, NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(end, out var b, .24f, NavMesh.AllAreas) ||
            NavMesh.Raycast(a.position, b.position, out _, NavMesh.AllAreas) ||
            Blocked(pos, end, radius, expected == "wall")) return false;
        target = end;
        return true;
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    Leaf ClosedContact(Vector3 pos, float radius, Vector3 intent)
    {
        if (!Physics.Raycast(pos + Vector3.up, intent, out var hit, radius + .08f,
            (1 << 9) | (1 << 11) | 1, QueryTriggerInteraction.Ignore) ||
            Vector3.Dot(intent, hit.normal) > -.85f || !cells.TryGetValue(Cell(pos), out var nearby))
            return null;
        foreach (var leaf in nearby)
        {
            if (!leaf.Box || leaf.Box != hit.collider || !leaf.Link || !leaf.Door ||
                !leaf.Door.isActiveAndEnabled || !leaf.Door.Operatable ||
                leaf.Door.DoorState != EDoorState.Shut || !leaf.Link.ShallInteract()) continue;
            float span = Vector3.Dot(hit.point - leaf.Pivot, (leaf.Link.Open2 - leaf.Link.Open1).normalized);
            if (span < .16f || span > leaf.Width - .16f) continue;
            // A closed leaf should lead to a walkable floor on its other side.
            if (NavMesh.SamplePosition(pos - hit.normal * (2f * radius + .32f), out _, .27f, NavMesh.AllAreas))
                return leaf;
        }
        return null;
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    void RetryOpen(Leaf leaf, float now)
    {
        var bot = leaf.Pending;
        leaf.Pending = null;
        if (now < leaf.RetryAfter || !bot || bot.IsDead || !bot.gameObject.activeInHierarchy ||
            bot.DoorOpener == null || bot.DoorOpener.Interacting || bot.Memory?.GoalEnemy?.IsVisible == true ||
            !leaf.Link || now - leaf.Link.LastInteractByBotTime < 3.5f) return;
        var player = bot.GetPlayer;
        if (!player || player.AIData?.BotOwner != bot || player.CurrentManagedState == null || Busy(bot)) return;
        var normal = Vector3.Cross(Vector3.up, leaf.Link.Open2 - leaf.Link.Open1).normalized;
        if (Vector3.Dot(bot.Position - leaf.Pivot, normal) > 0f) normal = -normal;
        if (ClosedContact(bot.Position, leaf.Radius, normal) != leaf) return;
        // Respect CanInteract and the normal lock/animation. Do not assign
        // DoorState, disable collisions or start another movement controller.
        var request = Door.Interact(player, EInteractionType.Open);
        if (!request.Succeeded) return;
        leaf.RetryAfter = now + 3.5f;
        player.ExecuteInteraction(leaf.Door, request.Value);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    bool FindLane(Vector3 pos, float radius, Vector3 intent, out Vector3 normal, out Vector3 target)
    {
        normal = target = Vector3.zero;
        bool basement = pos.y < -2.05f;
        if (!cells.TryGetValue(Cell(pos), out var nearby) && !basement) return false;
        Vector3 chest = pos + Vector3.up;
        if (!Physics.Raycast(chest, intent, out var hit, radius + .26f, 1 << 11, QueryTriggerInteraction.Ignore) ||
            hit.collider.gameObject.scene != gameObject.scene ||
            Mathf.Abs(hit.normal.y) > .05f || Vector3.Dot(intent, hit.normal) > -.72f) return false;
        // The narrow panel beside a working service door is fixed in the facade.
        // Require an aligned service entrance, never steer towards an adjacent gate.
        string surface = hit.collider.name;
        bool service = surface != "wall";
        if (service && (Mathf.Abs(pos.y) > .25f || (surface != "Plant_brick" &&
            !surface.EndsWith("_Outside_Door_Metal_17_R_210-140_Door_L", StringComparison.Ordinal)))) return false;
        normal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
        Vector3 shoulder = pos + normal * .12f;
        if (!NavMesh.SamplePosition(shoulder, out var start, .25f, NavMesh.AllAreas)) return false;
        // Most basement openings have no moving leaf or door link. Require
        // both legs of a short dogleg to fit before guiding along the wall.
        if (basement)
        {
            var tangent = new Vector3(normal.z, 0f, -normal.x);
            if (Vector3.Dot(intent, tangent) < 0f) tangent = -tangent;
            for (int i = 0; i < 13; i++)
            {
                var axis = (i % 2 == 0 ? tangent : -tangent);
                if (Vector3.Dot(intent, axis) < -.3f) continue;
                var goal = shoulder + axis * (.6f + .3f * (i / 2));
                var through = goal - normal * 1.25f;
                if (!NavMesh.SamplePosition(goal, out var turn, .2f, NavMesh.AllAreas) ||
                    !NavMesh.SamplePosition(through, out var far, .2f, NavMesh.AllAreas) ||
                    NavMesh.Raycast(start.position, turn.position, out _, NavMesh.AllAreas) ||
                    NavMesh.Raycast(turn.position, far.position, out _, NavMesh.AllAreas) ||
                    Blocked(pos, goal, radius) || Blocked(goal, through, radius)) continue;
                target = goal;
                return true;
            }
            return false;
        }
        float best = 2.45f;
        bool found = false;
        foreach (var leaf in nearby)
        {
            if (!leaf.Door || !leaf.Link ||
                (leaf.Door.DoorState != EDoorState.Open && leaf.Door.DoorState != EDoorState.Shut)) continue;
            if (service && leaf.Door.Id != "passazh_yard_180" && leaf.Door.Id != "passazh_yard_186" &&
                leaf.Door.Id != "passazh_yard_187" && leaf.Door.Id != "passazh_yard_192" &&
                leaf.Door.Id != "passazh_yard_197") continue;
            Vector3 gap = leaf.Link.MidOpen - chest;
            Vector3 axis = new Vector3(normal.z, 0f, -normal.x);
            float lateral = Vector3.Dot(axis, gap);
            float dist = Mathf.Abs(lateral);
            float depth = -Vector3.Dot(gap, hit.normal);
            if (Mathf.Abs(gap.y) > .45f || Mathf.Abs(Vector3.Dot(axis, (leaf.Link.Open2 - leaf.Link.Open1).normalized)) < .98f ||
                depth < .22f || depth > radius + .4f || dist >= best || dist < leaf.Width * .5f) continue;
            axis *= Mathf.Sign(lateral);
            if (Vector3.Dot(intent, axis) < -.3f) continue;
            Vector3 goal = shoulder + axis * dist;
            if (!NavMesh.SamplePosition(goal, out var end, .24f, NavMesh.AllAreas) ||
                NavMesh.Raycast(start.position, end.position, out _, NavMesh.AllAreas) ||
                Blocked(pos, goal, radius)) continue;
            best = dist;
            target = goal;
            found = true;
        }
        return found;
    }

    static bool Blocked(Vector3 pos, Vector3 goal, float radius, bool fullRadius = false)
    {
        const int solids = (1 << 11) | (1 << 9) | 1;
        if (fullRadius && Physics.CheckCapsule(goal + Vector3.up * .55f, goal + Vector3.up * 1.3f,
            radius, solids, QueryTriggerInteraction.Ignore)) return true;
        Vector3 delta = goal - pos;
        return Physics.CapsuleCast(pos + Vector3.up * .55f, pos + Vector3.up * 1.3f,
            fullRadius ? radius : radius * .9f, delta.normalized, delta.magnitude, solids, QueryTriggerInteraction.Ignore);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    void Guard(BotOwner bot, Vector3 pos, float radius, ref Vector3 motion)
    {
        DoorClearance.LowerL6(pos, ref motion);
        bool linked = cells.TryGetValue(Cell(pos), out var nearby);
        if (linked || pos.y < -2.05f || Mathf.Abs(pos.y) < .25f) Approach(bot, pos, radius, ref motion);
        if (!linked) return;
        float reach = Mathf.Abs(motion.x) + Mathf.Abs(motion.z);
        bool redirected = false;
        foreach (var leaf in nearby)
        {
            Vector3 delta = pos - leaf.Pivot;
            if (Mathf.Abs(delta.y) > 1.25f) continue;
            float limit = leaf.Width + radius + reach + .25f;
            if (delta.x * delta.x + delta.z * delta.z > limit * limit) continue;
            var door = leaf.Door;
            if (!door || !leaf.Link || !leaf.Box || !leaf.Box.enabled || !leaf.Box.gameObject.activeInHierarchy) continue;
            var state = door.DoorState;
            if (state != EDoorState.Open && state != EDoorState.Interacting) continue;
            if (state == EDoorState.Open && reach == 0f) continue;
            var span = leaf.Span();
            if (state == EDoorState.Open)
            {
                if (!redirected)
                {
                    var step = motion;
                    if (DoorClearance.Guide(delta, span, leaf.Link.Open2 - leaf.Link.Open1,
                        leaf.Thickness, radius, ref step) && !Busy(bot))
                    {
                        motion = step;
                        redirected = true;
                    }
                }
            }
            if (state == EDoorState.Interacting)
                DoorClearance.Swing(delta, leaf.PreviousSpan(span), span, leaf.Link.Open2 - leaf.Link.Open1,
                                    leaf.Thickness, radius, ref motion);
            else
                DoorClearance.Slide(delta, span, leaf.Thickness, radius, ref motion);
        }
        // A turn around the second leaf of a pair must still respect the first.
        if (redirected && nearby.Count > 1)
            foreach (var leaf in nearby)
            {
                var door = leaf.Door;
                if (!door || !leaf.Link || !leaf.Box || !leaf.Box.enabled || !leaf.Box.gameObject.activeInHierarchy ||
                    (door.DoorState != EDoorState.Open && door.DoorState != EDoorState.Interacting)) continue;
                var delta = pos - leaf.Pivot;
                if (Mathf.Abs(delta.y) > 1.25f) continue;
                var span = leaf.Span();
                if (door.DoorState == EDoorState.Interacting)
                    DoorClearance.Swing(delta, leaf.PreviousSpan(span), span, leaf.Link.Open2 - leaf.Link.Open1,
                                        leaf.Thickness, radius, ref motion, false);
                else
                    DoorClearance.Slide(delta, span, leaf.Thickness, radius, ref motion);
            }
    }
}
