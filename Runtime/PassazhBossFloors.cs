using System;
using System.Collections.Generic;
using System.Threading.Tasks;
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
    static PassazhBossFloors active;
    readonly Harmony hooks = new Harmony("local.passage.runtime.boss-floors");
    readonly List<Guard> guards = new List<Guard>(2);

    // The scenario timers run during deployment. Keep EFT's start-wave flags
    // and chosen squads, but release them on the playable raid clock.
    const float FirstWaveSeconds = 5f;
    readonly Queue<TaskCompletionSource<bool>> waiting = new Queue<TaskCompletionSource<bool>>(16);
    LocalGame startGame;
    Profile creating;
    bool opening, released;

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
        new V(-9.9f,-2.55f,16.86f), new V(-15,-2.55f,23),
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
            hooks.Patch(AccessTools.Method(typeof(SpawnSystem.SpawnPointsFilteredCollection),
                nameof(SpawnSystem.SpawnPointsFilteredCollection.ClampPointsCountToMaximum)),
                prefix:new HarmonyMethod(typeof(PassazhBossFloors),nameof(SpreadSquads)));
            hooks.Patch(AccessTools.Method(typeof(SpawnPoint), nameof(SpawnPoint.IsInPlayersIndividualLimits)),
                postfix:new HarmonyMethod(typeof(PassazhBossFloors),nameof(ScavStarts)));
            hooks.Patch(AccessTools.Method(typeof(LocalGame), nameof(LocalGame.ModifySettings)),
                prefix:new HarmonyMethod(typeof(PassazhBossFloors),nameof(SaveWaves)),
                postfix:new HarmonyMethod(typeof(PassazhBossFloors),nameof(RestoreWaves)));
            hooks.Patch(AccessTools.Method(typeof(BotCreatorClient), nameof(BotCreatorClient.CreateBot)),
                prefix:new HarmonyMethod(typeof(PassazhBossFloors),nameof(StartCharacter)));
            PassageClimate.Log.LogInfo("PASSAZH BOSSES ready ZoneMain, floor guards enabled");
        }
        catch(Exception ex) {
            PassageClimate.Log.LogError("PASSAZH BOSSES installation failed: "+ex);
        }
    }

    void OnDestroy()
    {
        released = true;
        while (waiting.Count > 0) waiting.Dequeue().TrySetResult(false);
        startGame = null;
        if(active!=this)return;
        active=null;
        hooks.UnpatchSelf();
        guards.Clear();
    }

    // Keep profile loading, map placement and the squad callback in EFT's
    // normal pipeline. Only the creation of the local character waits.
    static bool StartCharacter(BotCreatorClient __instance, Profile __0, PositionNote __1,
        Action<BotOwner> __2, bool __3, System.Threading.CancellationToken __4, ref Task __result)
    {
        var owner = active;
        if (!owner || owner.released || !__3 || ReferenceEquals(owner.creating, __0) ||
            !(__instance._game is LocalGame game) || __4.IsCancellationRequested ||
            (owner.startGame == null && game.Status == GameStatus.Started && game.PastTime >= FirstWaveSeconds))
            return true;
        var role = __0.Info.Settings.Role;
        if (role != WildSpawnType.assault && role != WildSpawnType.assaultGroup &&
            role != WildSpawnType.cursedAssault && role != WildSpawnType.pmcUSEC &&
            role != WildSpawnType.pmcBEAR && !IsBoss(role)) return true;
        if (owner.startGame == null) owner.startGame = game;
        if (!ReferenceEquals(owner.startGame, game)) return true;

        __result = owner.CreateOnStart(__instance, __0, __1, __2, __4);
        return false;
    }

    async Task CreateOnStart(BotCreatorClient creator, Profile profile, PositionNote position,
        Action<BotOwner> callback, System.Threading.CancellationToken cancel)
    {
        var ready = new TaskCompletionSource<bool>();
        waiting.Enqueue(ready);
        if (!await ready.Task || cancel.IsCancellationRequested || active != this ||
            !ReferenceEquals(startGame, creator._game) || startGame.Status != GameStatus.Started) return;
        // Bypass our prefix only for this re-entry. A squad may immediately
        // submit its next member when this call returns.
        Task creation;
        creating = profile;
        try { creation = creator.CreateBot(profile, position, callback, true, cancel); }
        finally { creating = null; }
        await creation;
    }

    void ReleaseFirstWaves()
    {
        if (released || waiting.Count == 0 || startGame == null ||
            startGame.Status != GameStatus.Started || startGame.PastTime < FirstWaveSeconds) return;
        // Building every character in a single frame caused a visible hitch.
        if (!opening) {
            opening = true;
            PassageClimate.Log.LogInfo($"Passage opening waves {waiting.Count} at {startGame.PastTime:F3}s");
        }
        waiting.Dequeue().TrySetResult(true);
        released = waiting.Count == 0;
    }

    // The AI selector checks Side but omits Category for normal waves.
    // PMC squads use a separate selector and their own BotPmc markers.
    static void ScavStarts(SpawnPoint __instance, BotCreationData __0, ref bool __result)
    {
        if (!active || !__result || __instance.Categories == ESpawnCategoryMask.Bot) return;
        if (__0?._profileData is GetProfileDataParams profile &&
            (profile.Role == WildSpawnType.assault || profile.Role == WildSpawnType.cursedAssault))
            __result = false;
    }

    // LocalGame reduces the range to a single count before WavesSpawnScenario
    // rolls it. Keep the map's authored ranges only on the default AI setting.
    static void SaveWaves(WavesSettings __0, WildSpawnWave[] __1, out int[] __state)
    {
        __state = null;
        if (!active || __0.BotAmount != EBotAmount.AsOnline || __1?.Length != 8) return;
        var counts = new int[__1.Length * 2];
        for (int i = 0; i < __1.Length; i++)
        {
            var wave = __1[i];
            if (wave.SpawnPoints != "ZoneMain" || wave.WildSpawnType != WildSpawnType.assault) return;
            counts[2*i] = wave.slots_min;
            counts[2*i+1] = wave.slots_max;
        }
        __state = counts;
    }

    static void RestoreWaves(WildSpawnWave[] __result, int[] __state)
    {
        if (__state == null || __result == null || __state.Length != __result.Length * 2) return;
        for (int i = 0; i < __result.Length; i++)
        {
            __result[i].slots_min = __state[2*i];
            __result[i].slots_max = __state[2*i+1];
        }
        PassageClimate.Log.LogInfo($"PASSAZH scheduled Scav waves={__result.Length} AsOnline");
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
        __instance.ApplySorting(p => p == chosen ? 0 : 1);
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
        if(!active || !(__instance._profileData is GetProfileDataParams profile))return;
        if(profile.Role==WildSpawnType.pmcUSEC || profile.Role==WildSpawnType.pmcBEAR)
        {
            // The leader and escort can arrive as separate BotCreationData objects.
            bool partner = !active.placed.Add(__0);
            if (partner) SeparatePartner(ref __0);
            PassageClimate.Log.LogInfo($"PASSAZH squad {profile.Role} partner={partner} at {__0}");
            return;
        }
        if(!IsBoss(profile.Role))return;
        bool upper=profile.Role==WildSpawnType.bossKilla;
        var choices=upper?Upper:Lower;
        int start=UnityEngine.Random.Range(0,choices.Length);
        __0=choices[0];
        for(int i=0;i<choices.Length;i++) {
            if(!Sample(choices[(start+i)%choices.Length],upper,out var point)) continue;
            __0=point;
            break;
        }
        PassageClimate.Log.LogInfo($"PASSAZH BOSSES placing {profile.Role} at {__0}");
    }

    static bool Sample(V seed,bool upper,out V point)
    {
        point=seed;
        if(!NavMesh.SamplePosition(seed,out var hit,.8f,NavMesh.AllAreas) ||
           Mathf.Abs(seed.y-hit.position.y)>.21f || !Allowed(hit.position,upper))return false;
        point=hit.position+.035f*V.up;
        return !Physics.CheckCapsule(point+.41f*V.up,point+1.53f*V.up,.33f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    }

    static void Track(BotOwner __0)
    {
        if(!active || !__0)return;
        var role=__0.Profile.Info.Settings.Role;
        if(!IsBoss(role))return;
        foreach(var g in active.guards)if(g.Bot==__0)return;
        active.guards.Add(new Guard(__0,role==WildSpawnType.bossKilla));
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
        if(!upper)return p.y>=-3.1f && p.y<=-2.31f;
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

    void LateUpdate()
    {
        ReleaseFirstWaves();
        for(int i=guards.Count-1;i>=0;i--) {
            var g=guards[i];
            if(!g.Bot || !g.Bot.GetPlayer || !g.Bot.GetPlayer.HealthController.IsAlive)guards.RemoveAt(i);
            else if(g.Bot.BotState==EBotState.Active && g.Bot.Mover!=null)g.Tick();
        }
    }

    sealed class Guard
    {
        public readonly BotOwner Bot;
        readonly bool upper;
        readonly V[] anchors;
        readonly NavMeshPath patrol=new NavMeshPath();
        V safe;
        int next;
        float retry;
        public bool NeedsPatrol;

        public Guard(BotOwner bot,bool up) {
            Bot=bot; upper=up; anchors=up?Upper:Lower;
            safe=Allowed(bot.Position,up)?bot.Position:anchors[0];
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
            } else if((here-safe).sqrMagnitude>.36f &&
                      NavMesh.SamplePosition(here,out var hit,.28f,NavMesh.AllAreas) &&
                      Allowed(hit.position,upper))safe=hit.position+.035f*V.up;
            if(!NeedsPatrol || Time.time<retry)return;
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
