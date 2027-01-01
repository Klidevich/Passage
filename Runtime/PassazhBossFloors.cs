using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using EFT;
using EFT.Bots;
using EFT.Game.Spawning;
using HarmonyLib;
using UnityEngine;
using UnityEngine.AI;
using V = UnityEngine.Vector3;

// Installed on the Passazh scene root only. Native SPT waves decide whether a
// boss exists, as well as difficulty, faction, loadout and the no-bots option.
// The scene has one AI zone and core 0. Keep its markers intact for all AI.
internal sealed class PassazhBossFloors : MonoBehaviour
{
    public PassazhBossFloors(IntPtr pointer) : base(pointer) { }
    static PassazhBossFloors active;
    static Guard basementGuard;
    readonly Harmony hooks = new Harmony("local.passage.runtime.boss-floors");
    readonly List<Guard> guards = new List<Guard>(2);

    readonly List<V> squads = new List<V>(4);
    readonly HashSet<V> placed = new HashSet<V>();

    // Boss entry anchors are independent of Scav and PMC starts.
    // The other points are on the two cross corridors and the tunnel to S7.
    static readonly V[] Upper = {
        new V(13.7f,4.25f,-2.54f), new V(37,4.25f,17),
        new V(-15,4.25f,28), new V(-7,4.25f,11.5f),
        new V(6,4.25f,11.5f), new V(-15,4.25f,13)
    };
    static readonly V[] Lower = {
        new V(-9.9f,-2.55f,15.66f), new V(-15,-2.55f,23),
        new V(23,-2.55f,11.5f), new V(-27,-2.55f,56.5f),
        new V(-15,-2.55f,46), new V(-7,-2.55f,11.5f)
    };

    void Awake()
    {
        active = this;
        try {
            foreach(var root in gameObject.scene.GetRootGameObjects())
                foreach(var zone in root.GetComponentsInChildren<BotZone>(true))
                    if(zone.NameZone=="ZoneMain") zone.CanSpawnBoss=true;
            hooks.Patch(AccessTools.Method(typeof(BotCreationData), nameof(BotCreationData.AddPosition)),
                prefix:new HarmonyMethod(typeof(PassazhBossFloors),nameof(Place)));
            hooks.Patch(AccessTools.Method(typeof(BotSpawner), nameof(BotSpawner.AfterCreation)),
                postfix:new HarmonyMethod(typeof(PassazhBossFloors),nameof(Track)));
            hooks.Patch(AccessTools.Method(typeof(BotPathController), nameof(BotPathController.SetCurPath)),
                prefix:new HarmonyMethod(typeof(PassazhBossFloors),nameof(CheckPath)));
            // Direct combat steering can bypass the path controller altogether.
            hooks.Patch(AccessTools.DeclaredMethod(typeof(Player), nameof(Player.Move),new[]{typeof(Vector2)}),
                prefix:new HarmonyMethod(typeof(PassazhBossFloors),nameof(BasementDirection)));
            hooks.Patch(AccessTools.Method(typeof(SpawnSystem.SpawnPointsFilteredCollection),
                nameof(SpawnSystem.SpawnPointsFilteredCollection.ClampPointsCountToMaximum)),
                prefix:new HarmonyMethod(typeof(PassazhBossFloors),nameof(SpreadSquads)));
            hooks.Patch(AccessTools.Method(typeof(SpawnPoint), nameof(SpawnPoint.IsInPlayersIndividualLimits)),
                postfix:new HarmonyMethod(typeof(PassazhBossFloors),nameof(ScavStarts)));
            // Read the final start-raid data after other prefixes have copied it
            // into the location, including the SPT 5 response used by Gravity.
            hooks.Patch(AccessTools.DeclaredMethod(typeof(LocalGame), nameof(LocalGame.Create)),
                prefix:new HarmonyMethod(typeof(PassazhBossFloors),nameof(SaveWaves)) { priority = Priority.Last },
                postfix:new HarmonyMethod(typeof(PassazhBossFloors),nameof(ClearWaves)));
            hooks.Patch(AccessTools.DeclaredMethod(typeof(WavesSpawnScenario), nameof(WavesSpawnScenario.Create)),
                prefix:new HarmonyMethod(typeof(PassazhBossFloors),nameof(RestoreWaves)),
                postfix:new HarmonyMethod(typeof(PassazhBossFloors),nameof(ReportWaves)));
            PassageClimate.Log.LogInfo("PASSAZH BOSSES ready ZoneMain, floor guards enabled");
        }
        catch(Exception ex) {
            PassageClimate.Log.LogError("PASSAZH BOSSES installation failed: "+ex);
        }
    }

    void OnDestroy()
    {
        if(active!=this)return;
        pending = null;
        basementGuard=null;
        active=null;
        hooks.UnpatchSelf();
        guards.Clear();
    }

    // The AI selector checks Side but omits Category for normal waves.
    // PMC squads use a separate selector and their own BotPmc markers.
    static void ScavStarts(SpawnPoint __instance, BotCreationData __0, ref bool __result)
    {
        if (!active || !__result || __instance.Categories == ESpawnCategoryMask.Bot) return;
        if (__0?._profileData != null && __0._profileData.TryGetRole(out var role, out _) &&
            (role == WildSpawnType.assault || role == WildSpawnType.cursedAssault))
            __result = false;
    }

    // Build 48982 inlines ModifySettings in LocalGame.Create. EFT can pass
    // copies to the scenario, so compare the map and wave data, not pointers.
    sealed class WaveRanges
    {
        internal string LocationId;
        internal bool Tagged;
        internal readonly (int Min, int Max, int Start, int End, EPlayerSide Side, bool KeepZone)[] Counts
            = new (int, int, int, int, EPlayerSide, bool)[8];
    }
    WaveRanges pending;
    string waveMode;
    bool waitingForScenario;

    static bool IsPassage(JsonType.LocationSettings.Location location) =>
        location != null && string.Equals(location.Id, "passazh", StringComparison.OrdinalIgnoreCase);

    static void SaveWaves(JsonType.LocationSettings.Location __6, WavesSettings __8)
    {
        if (!active) return;
        active.pending = null;
        if (!IsPassage(__6)) return;
        active.waveMode = __8.BotAmount.ToString();
        active.waitingForScenario = true;
        var waves = __6.waves;
        if (__8.BotAmount == EBotAmount.AsOnline && __6.OldSpawn && waves?.Length == 8)
            active.pending = CaptureWaves(__6, waves, __8.IsTaggedAndCursed);
        PassageClimate.Log.LogInfo($"PASSAZH wave setup amount={active.waveMode} oldSpawn={__6.OldSpawn} " +
            $"scav={waves?.Length ?? 0} bossAndPmc={__6.BossLocationSpawn?.Length ?? 0} saved={active.pending != null}");
    }

    static WaveRanges CaptureWaves(JsonType.LocationSettings.Location location,
        Il2CppReferenceArray<WildSpawnWave> waves, bool tagged)
    {
        var saved = new WaveRanges { LocationId = location.Id, Tagged = tagged };
        for (int i = 0; i < waves.Length; i++)
        {
            var wave = waves[i];
            if (wave == null || wave.isPlayers || wave.SpawnPoints != "ZoneMain" || wave.WildSpawnType != WildSpawnType.assault ||
                wave.slots_min < 0 || wave.slots_max < wave.slots_min) return null;
            saved.Counts[i] = (wave.slots_min, wave.slots_max, wave.time_min, wave.time_max, wave.BotSide, wave.KeepZoneOnSpawn);
        }
        return saved;
    }

    static void ClearWaves()
    {
        if (!active) return;
        if (active.waitingForScenario) PassageClimate.Log.LogInfo("PASSAZH wave setup finished without a Scav scenario callback");
        active.waitingForScenario = false;
        active.waveMode = null;
        active.pending = null;
    }

    static void RestoreWaves(Il2CppReferenceArray<WildSpawnWave> __1,
        JsonType.LocationSettings.Location __3, out bool __state)
    {
        __state = false;
        if (!active || active.pending == null) return;
        var saved = active.pending;
        if (!IsPassage(__3) || !string.Equals(__3.Id, saved.LocationId, StringComparison.OrdinalIgnoreCase)) return;
        if (!__3.OldSpawn || __1 == null || __1.Length != saved.Counts.Length)
        {
            PassageClimate.Log.LogInfo($"PASSAZH wave skipped reason=scenario oldSpawn={__3.OldSpawn} count={__1?.Length ?? 0} expected={saved.Counts.Length}");
            return;
        }
        // Build 48982 passed a copy with all eight counts set to 2, including
        // the 1–3 and 2–4 waves. Calling ToBotAmountSlots again returned 1 for
        // the very same 2–4 wave. Do not roll the engine's selector twice.
        // Only accept the complete observed conversion or an intact schedule.
        // Respect a disabled wave or a custom preset that differs in any slot.
        bool converted = true;
        bool original = true;
        for (int i = 0; i < __1.Length; i++)
        {
            var wave = __1[i];
            var source = saved.Counts[i];
            string reason = null;
            if (wave == null) reason = "missing";
            else if (wave.isPlayers || wave.BotSide != source.Side) reason = "side";
            else if (wave.SpawnPoints != "ZoneMain" || wave.KeepZoneOnSpawn != source.KeepZone) reason = "zone";
            else if (wave.time_min != source.Start || wave.time_max != source.End) reason = "time";
            else if (wave.WildSpawnType != WildSpawnType.assault && !(saved.Tagged && wave.WildSpawnType == WildSpawnType.cursedAssault)) reason = "role";
            else if (source.Min <= 0 || wave.slots_min <= 0) reason = "disabled";
            else
            {
                original &= wave.slots_min == source.Min && wave.slots_max == source.Max;
                converted &= wave.slots_min == 2 && wave.slots_max == 2 &&
                    ((source.Min == 2 && source.Max == 4) || (source.Min == 1 && source.Max == 3));
                if (!original && !converted) reason = "custom-count";
            }
            if (reason == null) continue;
            PassageClimate.Log.LogInfo($"PASSAZH wave skipped index={i} reason={reason} source={source.Min}-{source.Max} " +
                $"received={wave?.slots_min}-{wave?.slots_max} " +
                $"time={wave?.time_min}-{wave?.time_max} sourceTime={source.Start}-{source.End}");
            return;
        }
        active.pending = null;
        for (int i = 0; i < __1.Length; i++)
        {
            __1[i].slots_min = saved.Counts[i].Min;
            __1[i].slots_max = saved.Counts[i].Max;
        }
        __state = true;
    }

    static void ReportWaves(WavesSpawnScenario __result, JsonType.LocationSettings.Location __3, bool __state)
    {
        if (!active || !IsPassage(__3)) return;
        active.waitingForScenario = false;
        var scheduled = __result ? __result.SpawnWaves : null;
        var counts = new int[scheduled?.Length ?? 0];
        for (int i = 0; i < counts.Length; i++) counts[i] = scheduled[i]?.BotsCount ?? 0;
        string ranges = __state ? "restored" : active.pending == null ? "native" : "different-input";
        PassageClimate.Log.LogInfo($"PASSAZH scheduled Scav waves={counts.Length} {active.waveMode ?? "unknown"} " +
            $"slots={string.Join(",", counts)} ranges={ranges}");
    }

    // Called after the engine has rejected blocked and occupied points. With
    // one human entry its default distance sort otherwise picks the same corner.
    static void SpreadSquads(SpawnSystem.SpawnPointsFilteredCollection __instance)
    {
        if (!active || __instance.ValidPointsCount == 0) return;
        var eligible = __instance.ValidPointsAlloc;
        foreach (var p in eligible) if (p.Categories != ESpawnCategoryMask.BotPmc) return;
        var chosen = eligible[0];
        float best = -1;
        foreach (var point in eligible)
        {
            float spacing = 32f;
            foreach (V earlier in active.squads)
                spacing = Mathf.Min(spacing, V.Distance(earlier,point.Position));
            float score = spacing + UnityEngine.Random.value;
            if (score > best) { best = score; chosen = point; }
        }
        active.squads.Add(chosen.Position);
        __instance.ApplySorting(p => p.Id == chosen.Id ? 0 : 1);
    }

    // EFT duplicates a group's anchor. Place the partner on open ground
    // adjacent to the leader, never through a wall or on a different floor.
    static void SeparatePartner(ref V position)
    {
        // Only use bearings checked against every player start in the editor.
        int angle = UnityEngine.Random.Range(0, 72) * 5;
        foreach (float radius in new[]{2f,1.35f,2.7f})
        for (int i=0; i<12; ++i)
        {
            V target = position + Quaternion.Euler(0,(angle+i*30)%360,0)*V.forward*radius;
            if (!NavMesh.SamplePosition(target,out var hit,.30f,NavMesh.AllAreas) ||
                Mathf.Abs(hit.position.y-position.y)>.2f ||
                NavMesh.Raycast(position,hit.position,out _,NavMesh.AllAreas) ||
                Physics.CheckCapsule(hit.position+V.up*.5f,hit.position+V.up*1.52f,
                    .4f,~0,QueryTriggerInteraction.Ignore)) continue;
            V candidate = hit.position + V.up*.02f;
            if (PassageDoorways128.BlocksPartner(candidate)) continue;
            position = candidate;
            return;
        }
    }

    static bool IsBoss(WildSpawnType role) =>
        role==WildSpawnType.bossKilla || role==WildSpawnType.bossTagilla;

    // Do this before activation, not as a teleport from a visible street spawn.
    static void Place(BotCreationData __instance, ref V __0)
    {
        if(!active || __instance._profileData == null || !__instance._profileData.TryGetRole(out var role, out _))return;
        if(role==WildSpawnType.pmcUSEC || role==WildSpawnType.pmcBEAR)
        {
            // The leader and escort can arrive as separate BotCreationData objects.
            bool partner = !active.placed.Add(__0);
            if (partner) SeparatePartner(ref __0);
            PassageClimate.Log.LogInfo($"PASSAZH squad {role} partner={partner} at {__0}");
            return;
        }
        if(!IsBoss(role))return;
        bool upper=role==WildSpawnType.bossKilla;
        var choices=upper?Upper:Lower;
        int start=UnityEngine.Random.Range(0,choices.Length);
        __0=choices[0];
        for(int i=0;i<choices.Length;i++) {
            if(!Sample(choices[(start+i)%choices.Length],upper,out var point)) continue;
            __0=point;
            break;
        }
        PassageClimate.Log.LogInfo($"PASSAZH BOSSES placing {role} at {__0}");
    }

    const float FeetOffset=.035f;
    // The patrol mesh rises on the way to the sauna. Match the authored
    // basement routes, but keep recovery positions down on the landing.
    const float BasementTop=-2.10f;
    const float LandingTop=-2.48f;

    static bool CanRecover(V feet,bool upper) =>
        Allowed(feet,upper) && (upper || feet.y<=LandingTop);

    static bool Sample(V seed,bool upper,out V point)
    {
        point=seed;
        if(!NavMesh.SamplePosition(seed,out var hit,.8f,NavMesh.AllAreas) ||
           Mathf.Abs(seed.y-hit.position.y)>.21f || !Allowed(hit.position,upper))return false;
        point=hit.position+FeetOffset*V.up;
        return CanRecover(point,upper) && !Physics.CheckCapsule(point+.41f*V.up,point+1.53f*V.up,.33f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    }

    static void Track(BotOwner __0)
    {
        if(!active || !__0)return;
        var role=__0.Profile.Info.Settings.Role;
        if(!IsBoss(role))return;
        foreach(var g in active.guards)if(g.Bot==__0)return;
        var guard=new Guard(__0,role==WildSpawnType.bossKilla);
        active.guards.Add(guard);
        if(role==WildSpawnType.bossTagilla)basementGuard=guard;
        PassageClimate.Log.LogInfo($"PASSAZH BOSSES active {role} at {__0.Position}");
    }

    // Stair towers S2/S3 taper to a rounded return. Stay inside the glazing
    // and end the footprint at the gallery, short of the exposed roof walk.
    static bool Gallery(float x,float z)
    {
        float u=Mathf.Abs(x+15)-18.18703f, v=z+25.36355f;
        float along=.529919f*u-.848048f*v, across=.848048f*u+.529919f*v;
        if(along < -4.18f)return false;
        if(along<=6.606f)return Mathf.Abs(across)<2.86f+.075f*along;
        along-=6.606f;
        return along*along+across*across<3.41f*3.41f;
    }

    internal static bool Allowed(V p,bool upper)
    {
        if(!upper)return p.y>=-3.1f && p.y<=BasementTop;
        if(p.y<3.89f || p.y>9.2f)return false;
        if(p.y<=4.72f)return true;
        return Gallery(p.x,p.z) ||
            (p.x>=-22.9f && p.x<=-16.6f && p.z>=12.9f && p.z<=24.9f) ||
            (p.x>=2.1f && p.x<=7.9f && p.z>=12.9f && p.z<=17.9f) ||
            (p.x>=33.1f && p.x<=38.9f && p.z>=5.1f && p.z<=10.1f) ||
            (p.x>=41.1f && p.x<=46.9f && p.z>=7.6f && p.z<=12.7f);
    }

    static bool CheckPath(BotPathController __instance, VectorTargetBotPath __0)
    {
        if(!active || __0==null)return true;
        foreach(var g in active.guards) {
            if(g.Bot!=__instance._owner)continue;
            if(g.Accept(__0._path))return true;
            // Keep a valid current path. If idle, request a patrol on this
            // level instead of advancing on an inaccessible target downstairs.
            if(!__instance.HavePath)g.NeedsPatrol=true;
            return false;
        }
        return true;
    }

    // Only the tracked basement boss has a route here. No player or other
    // bot is steered, including bosses on other maps.
    static void BasementDirection(Player __instance,ref Vector2 __0)
    {
        var g=basementGuard;
        if(g==null || g.Actor!=__instance.Pointer || !g.Rerouting)return;
        g.Steer(__instance,ref __0);
    }

    void LateUpdate()
    {
        for(int i=guards.Count-1;i>=0;i--) {
            var g=guards[i];
            if(!g.Bot || !g.Bot.GetPlayer || !g.Bot.GetPlayer.HealthController.IsAlive) {
                if(g==basementGuard)basementGuard=null;
                guards.RemoveAt(i);
            }
            else if(g.Bot.BotState==EBotState.Active && g.Bot.Mover!=null)g.Tick();
            else g.Release();
        }
    }

    sealed class Guard
    {
        public readonly BotOwner Bot;
        public readonly IntPtr Actor;
        readonly bool upper;
        readonly V[] anchors;
        readonly NavMeshPath patrol=new NavMeshPath();
        V safe;
        int next;
        float retry;
        public bool NeedsPatrol;

        public Guard(BotOwner bot,bool up) {
            Bot=bot; upper=up; anchors=up?Upper:Lower;
            Actor=bot.GetPlayer.Pointer;
            safe=CanRecover(bot.Position,up)?bot.Position:anchors[0];
        }

        // First treads of basement flights 1–7, in placement.json order by ID.
        // Only arm a diversion at the foot of a flight, before the first riser.
        static readonly Vector2[] Entries={
            new(-50.169f,-.199f),new(-32.524f,-25.952f),new(4.006f,-25.025f),
            new(-18.018f,20.751f),new(6.528f,14.746f),new(37.528f,6.946f),Stair161.BasementFoot
        };
        V[] route;
        int corner;
        float plannedAt, nextPlan;
        V progress;
        public bool Rerouting => route!=null;

        public void Release() { route=null; }

        static bool AtStairs(V here)
        {
            var xz=new Vector2(here.x,here.z);
            foreach(var s in Entries)if((s-xz).sqrMagnitude<2.1f*2.1f)return true;
            return false;
        }

        bool Above()
        {
            var target=Bot.Memory?.GoalEnemy?.Person;
            return target!=null && target.Position.y>BasementTop;
        }

        void KeepInBasement(V here)
        {
            if(!Rerouting && !AtStairs(here))return;
            if(!Above()){Release();return;}
            if(Rerouting) {
                while(corner<route.Length && (route[corner]-here).sqrMagnitude<.36f)corner++;
                if((progress-here).sqrMagnitude>.36f) {
                    progress=here;
                    plannedAt=Time.time;
                }
                if(corner<route.Length && Time.time-plannedAt<2f)return;
                Release();
            }
            if(Time.time<nextPlan)return;
            nextPlan=Time.time+.5f;
            if(!NavMesh.SamplePosition(here,out var start,.65f,NavMesh.AllAreas))return;
            for(int i=0;i<anchors.Length;i++){
                var seed=anchors[next++%anchors.Length];
                if((seed-here).sqrMagnitude<16f || !Sample(seed,false,out V end))continue;
                if(!NavMesh.CalculatePath(start.position,end,NavMesh.AllAreas,patrol) ||
                   patrol.status!=NavMeshPathStatus.PathComplete)continue;
                var path=patrol.corners;
                if(path.Length<2 || !Accept(path))continue;
                route=path;
                corner=1;
                progress=here;
                plannedAt=Time.time;
                break;
            }
        }

        public void Steer(Player actor,ref Vector2 input)
        {
            if(input.sqrMagnitude<.0001f)return;
            if(!Above()){Release();return;}
            var offset=route[corner]-actor.Position;
            offset.y=0f;
            if(offset.sqrMagnitude<.01f){input=Vector2.zero;return;}
            Vector3 direction=offset.normalized;
            actor.CharacterController.SetSteerDirection(direction);
            var local=Quaternion.Euler(0,0,actor.Rotation.x)*new Vector3(direction.x,direction.z,0);
            input=new Vector2(local.x,local.y)*input.magnitude;
        }

        public bool Accept(V[] corners)
        {
            if(corners==null || corners.Length==0)return true;
            V prev=Bot.Position;
            foreach(var point in corners) {
                if(!Allowed(point,upper))return false;
                // A straight segment between two enclosed rooms can cross
                // the open deck without a corner on the intervening surface.
                if(upper && Mathf.Max(prev.y,point.y)>4.72f) {
                    int steps=Mathf.CeilToInt(V.Distance(prev,point)*3f);
                    for(int i=1;i<steps;i++)
                        if(!Allowed(V.Lerp(prev,point,(float)i/steps),true))return false;
                }
                prev=point;
            }
            return true;
        }

        public void Tick()
        {
            V here=Bot.Position;
            if(!Allowed(here,upper)) {
                // Physics, vaults, direct melee steering and external AI
                // teleports can bypass pathfinding. Restore the last safe
                // point on this floor, not the original distant spawn.
                Bot.Mover.Stop();
                Bot.Mover.Teleport(safe);
                NeedsPatrol=true;
                here=safe;
            } else if((here-safe).sqrMagnitude>.36f && CanRecover(here,upper) &&
                      NavMesh.SamplePosition(here,out var hit,.28f,NavMesh.AllAreas)) {
                // Validate the actual teleport target. Adding the foot clearance
                // after the check could return the boss outside his own floor.
                V feet=hit.position+FeetOffset*V.up;
                if(CanRecover(feet,upper))safe=feet;
            }
            if(!upper)KeepInBasement(here);
            if(Rerouting || !NeedsPatrol || Time.time<retry)return;
            NeedsPatrol=false;
            retry=Time.time+1.5f;
            if(Bot.Mover.HasPathAndNoComplete)return;
            for(int i=0;i<anchors.Length;i++) {
                V destination=anchors[next++%anchors.Length];
                if((destination-here).sqrMagnitude<9 || !Sample(destination,upper,out destination))continue;
                if(!NavMesh.CalculatePath(here,destination,NavMesh.AllAreas,patrol) ||
                   patrol.status!=NavMeshPathStatus.PathComplete)continue;
                var corners=patrol.corners;
                if(!Accept(corners))continue;
                Bot.Mover.GoToByWay(corners,.6f);
                break;
            }
        }
    }
}
