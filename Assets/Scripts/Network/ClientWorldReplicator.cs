using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Network
{
    /// <summary>
    /// 纯客户端表现同步器：
    /// 当 !ArenaWorld.IsAuthoritative（远端联机客户端）时接管画面表现——
    /// 绝不运行权威物理/AI/伤害计算，仅消费 Host 广播的 WorldSnapshot 与 CombatCuePacket，
    /// 进行平滑位置插值、道具同步、奶酪变形、头顶血条/蓄力条、休息席入座与 LoL 表情同步。
    /// </summary>
    public sealed class ClientWorldReplicator : MonoBehaviour
    {
        public static ClientWorldReplicator Instance { get; private set; }

        [Range(4f, 35f)] public float PositionLerpSpeed = 18f;
        [Range(4f, 35f)] public float RotationLerpSpeed = 20f;

        public uint LastAppliedTick { get; private set; }
        public int ReplicatedAnimalCount => _proxies.Count;
        public int ReplicatedItemCount => _items.Count;
        public void SetPresentationActive(bool active){if(_clientRoot)_clientRoot.gameObject.SetActive(active);}

        private sealed class ProxyActor
        {
            public AnimalEntity Entity;
            public Vector3 TargetPos;
            public Quaternion TargetRot;
            public int AnimalConfigId;
            public int LastMorphId;
            public bool LastResting;
        }

        private sealed class ProxyItem
        {
            public ThrowableItemBase Item;
            public PaperWeaponOrbit Paper;
            public Vector3 TargetPos;
            public Quaternion TargetRot;
            public int HeldBy;
        }

        private readonly Dictionary<int, ProxyActor> _proxies = new();
        private readonly Dictionary<int, ProxyItem> _items = new();
        private readonly HashSet<int> _seenItems = new();
        private readonly List<int> _removeIds=new(32);
        private readonly Dictionary<int,SmellZone> _zones=new();private readonly HashSet<int> _seenZones=new();
        private sealed class BallProxy{public Transform Root;public Vector3 Target;public Quaternion Rotation;public float Size;public BeetleBallVisual Visual;}
        private readonly Dictionary<int,BallProxy> _balls=new();private readonly HashSet<int> _seenBalls=new();
        public int ReplicatedBallCount=>_balls.Count;
        private Transform _clientRoot;
        private Transform _clientCharacters,_clientInteractables;
        private ItemBattleWorldController _activeProps;
        private int _roundId;
        private INetService _boundNet;

        public void Initialize(INetService netService)
        {
            Instance = this;
            RebindNetService(netService);
        }

        public void RebindNetService(INetService netService)
        {
            if (_boundNet != null)
            {
                _boundNet.OnClientReceiveSnapshot -= OnSnapshot;
                _boundNet.OnCombatCueReceived -= OnCombatCue;
                _boundNet.OnEmoteBroadcastReceived -= OnEmoteBroadcast;
            }
            _boundNet = netService;
            if (_boundNet != null)
            {
                _boundNet.OnClientReceiveSnapshot += OnSnapshot;
                _boundNet.OnCombatCueReceived += OnCombatCue;
                _boundNet.OnEmoteBroadcastReceived += OnEmoteBroadcast;
            }
        }

        public void ClearAll()
        {
            LastAppliedTick=0;_roundId=0;
            _proxies.Clear();
            _zones.Clear();
            _balls.Clear();
            _items.Clear();
            if (_clientRoot)
            {
                _clientRoot.gameObject.SetActive(false);
                Destroy(_clientRoot.gameObject);
                _clientRoot = null;
            }
            _clientCharacters=_clientInteractables=null;_remoteChair=null;_activeProps=null;
        }

        private RestChairInteractable _remoteChair;
        public AnimalEntity GetProxy(int entityId) => _proxies.TryGetValue(entityId, out var p) ? p.Entity : null;

        /// <summary>供单元测试或远端快照直接喂入 WorldSnapshot 进行客户端状态插值驱动。</summary>
        public void ApplySnapshotExternal(WorldSnapshot snapshot) => OnSnapshot(snapshot);

        private void OnSnapshot(WorldSnapshot snapshot)
        {
            // Host 本地直接由权威物理驱动，不重复创建客户端代理
            if (ArenaWorld.IsAuthoritative) return;
            if (snapshot.Entities == null || snapshot.Entities.Count == 0) return;

            LastAppliedTick = snapshot.Tick;
            ArenaMapManager.Instance?.ApplyRemote(snapshot.MapId,snapshot.StudyDesk);
            EnsureRoot();
            if((ItemBattleRules.Enabled||snapshot.ActiveProps.Count>0)&&!_activeProps)_activeProps=ItemBattleWorldController.Create(_clientInteractables,true);
            if(_activeProps)_activeProps.ApplyRemote(snapshot.ActiveProps);
            if(!_remoteChair)_remoteChair=RestChairInteractable.Create(_clientInteractables,snapshot.ArenaRadius>1?snapshot.ArenaRadius:14);_remoteChair.ApplyRemoteDestroyed(snapshot.ChairDestroyedRemaining);if(snapshot.ChairPosition.sqrMagnitude>.001f)_remoteChair.transform.position=snapshot.ChairPosition;
            GameEntry.Instance.Match.ApplyRemoteState(snapshot);
            for(int id=1;id<6;id++)GameEntry.Instance.Match.Scores[id]=snapshot.Scores.Get(id);

            if (snapshot.ArenaRadius > 1f)
            {
                var boundary = ArenaBoundaryComp.Ensure(snapshot.ArenaRadius);
                boundary.SetRadius(snapshot.ArenaRadius);
                RestBench.Ensure(ArenaWorld.Instance && ArenaWorld.Instance.Map != null ? ArenaWorld.Instance.Map.disc_radius : snapshot.ArenaRadius);
            }

            if (snapshot.DraftId != _roundId && snapshot.DraftId > 0)
            {
                _roundId = snapshot.DraftId;
                EventBus.Instance.Publish(new WorldPresentationResetEvent { RoundId = _roundId });
            }

            int localId = _boundNet != null ? _boundNet.LocalEntityId : 1;
            int aliveCount = 0;

            for (int i = 0; i < snapshot.Entities.Count; i++)
            {
                var snap = snapshot.Entities[i];
                if (snap.Hp > 0 && !snap.IsRestingSpectator) aliveCount++;

                if (!_proxies.TryGetValue(snap.EntityId, out var proxy) || !proxy.Entity || proxy.AnimalConfigId != snap.AnimalConfigId)
                {
                    proxy = SpawnClientProxy(snap);
                    _proxies[snap.EntityId] = proxy;
                }

                proxy.TargetPos = snap.Position;
                proxy.TargetRot = snap.Rotation;
                var previousStatus=proxy.Entity.CurrentStatus;
                proxy.Entity.SyncFromRemoteSnapshot(snap);
                proxy.Entity.Stains?.ApplySnapshot(snap.StainMask,snap.EraseRemaining);proxy.Entity.StudyStatus?.ApplyRemote(snap.WeakRemaining);proxy.Entity.ApplyBossAccessorySnapshot(snap.BossState);
                if(proxy.Entity.ComedyProps)proxy.Entity.ComedyProps.SetBrokenChairRemaining(snap.BrokenChairRemaining);
                if(proxy.Entity.ComedyProps)proxy.Entity.ComedyProps.SetBandageRemaining(snap.BandageRemaining);
                if(previousStatus!=snap.Status)EventBus.Instance.Publish(new AnimalStatusEvent{EntityId=snap.EntityId,Status=snap.Status});

                if (snap.FoodMorphItemId > 0 && snap.FoodMorphItemId != proxy.LastMorphId)
                {
                    proxy.LastMorphId = snap.FoodMorphItemId;
                    EventBus.Instance.Publish(new FoodMorphEvent { EntityId = snap.EntityId, FoodId = snap.FoodMorphItemId, Duration = Mathf.Max(.2f, snap.FoodMorphRemaining) });
                }
                else if (snap.FoodMorphItemId == 0)
                {
                    proxy.LastMorphId = 0;
                }

                if (snap.IsRestingSpectator && !proxy.LastResting && RestBench.Instance && snap.RestSeatIndex >= 0 && snap.RestSeatIndex < RestBench.Instance.Seats.Length)
                {
                    proxy.LastResting = true;
                    proxy.Entity.EnterRestSeat(snap.RestSeatIndex, RestBench.Instance.Seats[snap.RestSeatIndex]);
                }
                else if (!snap.IsRestingSpectator)
                {
                    proxy.LastResting = false;
                }

                var headPos = proxy.Entity.VisualRig && proxy.Entity.VisualRig.HeadAnchor
                    ? proxy.Entity.VisualRig.HeadAnchor.position
                    : proxy.Entity.transform.position + Vector3.up * 1.6f;

                EventBus.Instance.Publish(new WorldActorPresentationEvent
                {
                    EntityId = snap.EntityId,
                    RoundId = _roundId,
                    Name = ConfigTables.Animals.TryGetValue(snap.AnimalConfigId, out var cfg) ? cfg.display_name : "动物",
                    Hp = snap.Hp,
                    MaxHp = snap.MaxHp > 0 ? snap.MaxHp : (cfg != null ? cfg.max_hp : 100f),
                    HeadPosition = headPos,
                    Alive = snap.Hp > 0 && !snap.IsRestingSpectator,
                    LastHpBadge = snap.Hp <= 1.01f && (snap.CardA == 3001 || snap.CardB == 3001 || snap.CardC == 3001),
                    ChargeActive = snap.IsCharging,
                    Charge = snap.Charge,
                    ChargeCap = snap.ChargeCap,
                    StoredNuts=snap.StoredNuts,
                    ChargeTier = snap.Charge > .8f ? 3 : snap.Charge > .35f ? 2 : 1
                });

                if (snap.EntityId == localId)
                {
                    EventBus.Instance.Publish(new HudSnapshot
                    {
                        HeldItemId=LocalHeldItemId(snapshot.Items,localId),IsCarrying=snap.CarriedOpponentId>0,AnimalConfigId = snap.AnimalConfigId,
                        LocalRestingChair=snap.IsRestingChair,LocalLifted=snap.IsCarried,LocalPddWindow=snap.PddLockRemaining,BuffRemaining=snap.CarnivalBuffRemaining,ThreatActive=HasRapidBall(snapshot.BeetleBalls)||HasInflatedDog(snapshot.Entities),LocalPosition=snap.Position,
                        Hp = snap.Hp,
                        MaxHp = snap.MaxHp > 0 ? snap.MaxHp : 100f,
                        Stamina = snap.Stamina,
                        Gauge = snap.SpecialGauge,
                        Remaining = snapshot.PhaseTimer,
                        Alive = aliveCount,
                        Total = snapshot.Entities.Count,
                        Status = snap.IsRestingSpectator ? 10 : (int)snap.Status,
                        Phase = (int)snapshot.Phase,
                        WinnerId = snapshot.WinnerId,
                        Round = Mathf.Max(1, snapshot.Round),
                        TotalRounds = Mathf.Max(1, snapshot.TotalRounds),
                        ArenaRadius = snapshot.ArenaRadius,
                        CardA = snap.CardA,
                        CardB = snap.CardB,
                        CardC = snap.CardC,
                        OverloadStacks = snap.OverloadStacks
                        ,LocalPoints=snapshot.Scores.Get(localId),Score1=snapshot.Scores.A,Score2=snapshot.Scores.B,Score3=snapshot.Scores.C,Score4=snapshot.Scores.D,Score5=snapshot.Scores.E
                    });
                }
            }

            for(int i=0;i<snapshot.Entities.Count;i++)
            {
                var state=snapshot.Entities[i];var actor=GetProxy(state.EntityId);
                if(actor&&actor.Beetle)actor.Beetle.ApplyRemoteBite(GetProxy(state.BiteTargetId),state.BiteRemaining,state.BiteEscapeClicks,state.BiteEscapeRequired);
                if(actor&&actor.ComedyProps){actor.ComedyProps.SetRemoteHeldItem(null);actor.ComedyProps.SetRemoteCarriedOpponent(GetProxy(state.CarriedOpponentId));}
            }
            SyncItems(snapshot.Items);
            SyncZones(snapshot.SmellZones);
            SyncBalls(snapshot.BeetleBalls);
            SyncArenaWorldLocalProxy(localId);
            MatchPodiumPresenter.Instance?.ApplyRemote(snapshot.Remains,snapshot.Scores);
        }

        private void SyncArenaWorldLocalProxy(int localId)
        {
            var world = ArenaWorld.Instance;
            if (!world) return;
            world.Animals.Clear();
            foreach (var kv in _proxies)
            {
                if (kv.Value.Entity) world.Animals.Add(kv.Value.Entity);
            }
            world.Animals.Sort((a, b) => a.EntityId.CompareTo(b.EntityId));
            var localProxy = GetProxy(localId);
            if (localProxy)
            {
                var cam = Camera.main ? Camera.main.GetComponent<ArenaThirdPersonCamera>() : null;
                if (cam && (!SpectatorController.Instance || !SpectatorController.Instance.IsSpectating))
                {
                    cam.SetSpectateTarget(localProxy);
                }
            }
        }
        private static bool HasInflatedDog(List<EntitySnapshot> actors){if(actors!=null)for(int i=0;i<actors.Count;i++)if(actors[i].ShibaInflate>0)return true;return false;}
        private static bool HasRapidBall(List<BeetleBallSnapshot> balls){if(balls!=null)for(int i=0;i<balls.Count;i++)if(balls[i].Rapid)return true;return false;}

        private void SyncItems(List<ItemSnapshot> items)
        {
            _seenItems.Clear();
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    var snap = items[i];
                    _seenItems.Add(snap.ItemRuntimeId);
                    if (!_items.TryGetValue(snap.ItemRuntimeId, out var proxy) || !proxy.Item)
                    {
                        var created = ArenaFactory.CreateItem(snap.ItemConfigId, snap.Position);
                        if (created)
                        {
                            created.transform.SetParent(_clientInteractables);
                            if (created.Body) created.Body.isKinematic = true;
                            foreach (var c in created.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                            proxy = new ProxyItem { Item = created, Paper=created.GetComponent<PaperWeaponOrbit>(), TargetPos = snap.Position, TargetRot = snap.Rotation, HeldBy = snap.HeldByEntityId };
                            _items[snap.ItemRuntimeId] = proxy;
                        }
                    }
                    else
                    {
                        proxy.TargetPos = snap.Position;
                        proxy.TargetRot = snap.Rotation;
                        proxy.HeldBy = snap.HeldByEntityId;
                    }
                    if(proxy?.Item is DurianItem durian){_proxies.TryGetValue(snap.PinnedToEntityId,out var pinned);durian.ApplyRemoteState(pinned?.Entity,snap.Durability,snap.HeadUnlockRemaining);durian.ApplyRemotePinnedAge(snap.HeadPinnedAge>0?snap.HeadPinnedAge:Mathf.Max(0,DurianComedyTuning.Current.HeadUnlockDelay-snap.HeadUnlockRemaining));durian.ApplyRemoteMotion(snap.HeldByEntityId>0,snap.IsFlying);}
                    if(proxy!=null)
                    {
                        var holder=snap.PinnedToEntityId==0?GetProxy(snap.HeldByEntityId):null;
                        proxy.Item.ApplyRemoteInteractionState(holder,snap.IsFlying);
                        if(proxy.Item is MagneticBalloonItem balloon)balloon.ApplyRemote(snap.BalloonArmed,snap.BalloonFuse,snap.BalloonWarning);
                        if(proxy.Item is BasketballWeapon ball)ball.ApplyRemoteMotion(holder,snap.IsFlying,snap.BasketballBounces);if(proxy.Item is LaserPointerItem laser)laser.ApplyRemote(snap.IsLaserActive,snap.LaserPoint,holder);
                        if(proxy.Paper)proxy.Paper.ApplyRemotePresentation(holder,snap.IsFlying);
                        if(holder&&holder.ComedyProps)holder.ComedyProps.SetRemoteHeldItem(proxy.Item);
                    }
                }
            }

            var toRemove = _removeIds;toRemove.Clear();
            foreach (var kv in _items)
            {
                if (!_seenItems.Contains(kv.Key))
                {
                    if (kv.Value.Item) Destroy(kv.Value.Item.gameObject);
                    toRemove.Add(kv.Key);
                }
            }
            for (int i = 0; i < toRemove.Count; i++) _items.Remove(toRemove[i]);
        }
        private void SyncZones(List<SmellZoneSnapshot> zones)
        {
            _seenZones.Clear();if(zones!=null)foreach(var snap in zones){_seenZones.Add(snap.RuntimeId);if(!_zones.TryGetValue(snap.RuntimeId,out var zone)||!zone){zone=SmellZone.CreatePreview(snap.Position,snap.Remaining);zone.transform.SetParent(_clientInteractables);_zones[snap.RuntimeId]=zone;}zone.SetProxyRemaining(snap.Remaining);}
            _removeIds.Clear();foreach(var kv in _zones)if(!_seenZones.Contains(kv.Key)){if(kv.Value){kv.Value.gameObject.SetActive(false);Destroy(kv.Value.gameObject);}_removeIds.Add(kv.Key);}foreach(int id in _removeIds)_zones.Remove(id);
        }
        private static int LocalHeldItemId(List<ItemSnapshot> items,int id){if(items!=null)for(int i=0;i<items.Count;i++)if(items[i].HeldByEntityId==id)return items[i].ItemConfigId;return 0;} private void SyncBalls(List<BeetleBallSnapshot> balls)
        {
            _seenBalls.Clear();if(balls!=null)foreach(var snap in balls)
            {
                _seenBalls.Add(snap.RuntimeId);if(!_balls.TryGetValue(snap.RuntimeId,out var proxy)||!proxy.Root)
                {
                    var go=new GameObject("BeetleBall_VisualProxy");ArenaSceneLayers.StampInteractable(go);go.transform.SetParent(_clientInteractables,false);var visual=go.AddComponent<BeetleBallVisual>();visual.Initialize(null);
                    proxy=new BallProxy{Root=go.transform,Visual=visual};proxy.Root.position=snap.Position;_balls[snap.RuntimeId]=proxy;
                }
                proxy.Target=snap.Position;proxy.Rotation=snap.Rotation;proxy.Size=snap.Size;
                proxy.Visual.SetRapid(snap.Rapid);
            }
            _removeIds.Clear();foreach(var kv in _balls)if(!_seenBalls.Contains(kv.Key)){if(kv.Value.Root)Destroy(kv.Value.Root.gameObject);_removeIds.Add(kv.Key);}foreach(int id in _removeIds)_balls.Remove(id);
        }

        private ProxyActor SpawnClientProxy(EntitySnapshot snap)
        {
            if (_proxies.TryGetValue(snap.EntityId, out var old) && old.Entity) Destroy(old.Entity.gameObject);
            var animal = ArenaFactory.CreateAnimal(snap.EntityId, snap.AnimalConfigId, snap.Position, _clientCharacters);
            if(animal.ActiveProp&&animal.ActiveProp.Presentation)animal.ActiveProp.Presentation.transform.SetParent(_clientInteractables,false);
            if (animal.Body)
            {
                animal.Body.isKinematic = true;
                animal.Body.useGravity = false;
            }
            foreach (var col in animal.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            return new ProxyActor { Entity = animal, TargetPos = snap.Position, TargetRot = snap.Rotation, AnimalConfigId = snap.AnimalConfigId };
        }

        private void OnEmoteBroadcast(EmoteBroadcastPacket packet)
        {
            if (ArenaWorld.IsAuthoritative) return;
            EventBus.Instance.Publish(new AnimalEmoteEvent { EntityId = packet.EntityId, EmoteId = packet.EmoteId });
        }

        private void OnCombatCue(CombatCuePacket cue)
        {
            if (ArenaWorld.IsAuthoritative) return;
            switch (cue.CueType)
            {
                case ECombatCueType.HitFeedback:
                    EventBus.Instance.Publish(new HitFeedbackEvent
                    {
                        TargetId = cue.EntityId,
                        AttackerId = cue.OtherEntityId,
                        Kind = (EHitFeedbackKind)cue.IntA,
                        ComboIndex = cue.IntB,
                        Damage = cue.FloatA,
                        TargetHealing = cue.FloatB,
                        PhysicalContact = cue.BoolA,
                        Position = cue.Position,
                        Direction = cue.Direction
                    });
                    break;
                case ECombatCueType.AttackSwing:
                    EventBus.Instance.Publish(new AnimalAttackEvent
                    {
                        EntityId = cue.EntityId,
                        ComboIndex = cue.IntA,
                        Reach = cue.FloatA,
                        IsWeapon = cue.BoolA,
                        AttackDirection = cue.Direction
                    });
                    break;
                case ECombatCueType.CardTriggered:
                    EventBus.Instance.Publish(new CardTriggeredEvent
                    {
                        EntityId = cue.EntityId,
                        CardId = cue.IntA,
                        OriginEntityId = cue.OtherEntityId,
                        ShortText = cue.Text,
                        TextOnly = cue.BoolA
                    });
                    break;
                case ECombatCueType.AbilityReaction:
                    if(cue.IntA==AnimalPandaPassiveComp.SpinCueKind){var actor=GetProxy(cue.EntityId);if(actor&&actor.Panda)actor.Panda.ApplySpinCue(cue.IntB,cue.FloatA);}
                    EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=cue.EntityId,Kind=cue.IntA,Duration=cue.FloatA,Position=cue.Position,Text=cue.Text});
                    break;
                case ECombatCueType.CosmeticBreak: var cosmeticActor=GetProxy(cue.EntityId);if(cosmeticActor&&cosmeticActor.Hat){var value=CosmeticLoadout.FromPacked(unchecked((uint)cue.IntA));cosmeticActor.Hat.ApplyLoadout(value,cue.BoolA,cue.Direction);EventBus.Instance.Publish(new CosmeticAppearanceEvent{EntityId=cue.EntityId,Loadout=value,PlayBreak=cue.BoolA,Direction=cue.Direction});}break; case ECombatCueType.ComedyMetric:
                    EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=cue.EntityId,TargetId=cue.OtherEntityId,Kind=(EComedyMetric)cue.IntA,Value=cue.FloatA});break;
                case ECombatCueType.FoodMorph:
                    EventBus.Instance.Publish(new FoodMorphEvent { EntityId = cue.EntityId, FoodId = cue.IntA, Duration = cue.FloatA });
                    break;
                case ECombatCueType.DraftOffer:
                    EventBus.Instance.Publish(new DraftSnapshot
                    {
                        DraftId = cue.EntityId,
                        Round = cue.OtherEntityId,
                        OfferA = cue.IntA,
                        OfferB = cue.IntB,
                        OfferC = cue.IntC,
                        Remaining = cue.FloatA,
                        Active = cue.BoolA,
                        Rerolls = Mathf.RoundToInt(cue.FloatB)
                    });
                    break;
                case ECombatCueType.RoundReset:
                    _roundId = cue.EntityId;
                    EventBus.Instance.Publish(new WorldPresentationResetEvent { RoundId = _roundId });
                    break;
            }
        }

        private void LateUpdate()
        {
            if (ArenaWorld.IsAuthoritative) return;
            float posLerp = 1f - Mathf.Exp(-PositionLerpSpeed * Time.deltaTime);
            float rotLerp = 1f - Mathf.Exp(-RotationLerpSpeed * Time.deltaTime);

            foreach (var kv in _proxies)
            {
                var p = kv.Value;
                if (!p.Entity || p.LastResting) continue;
                p.Entity.transform.position = Vector3.Lerp(p.Entity.transform.position, p.TargetPos, posLerp);
                p.Entity.transform.rotation = Quaternion.Slerp(p.Entity.transform.rotation, p.TargetRot, rotLerp);
            }

            foreach (var kv in _items)
            {
                var itemProxy = kv.Value;
                if (!itemProxy.Item) continue;
                if(itemProxy.Item is DurianItem {PinnedTo:not null})continue;
                if (itemProxy.HeldBy > 0 && _proxies.TryGetValue(itemProxy.HeldBy, out var holder) && holder.Entity && holder.Entity.VisualRig)
                {
                    if(itemProxy.Item is DurianItem heldDurian)heldDurian.SetPresentationHolder(holder.Entity);
                    holder.Entity.VisualRig.RefreshAnchors();itemProxy.Item.transform.SetPositionAndRotation(holder.Entity.VisualRig.HandAnchor.position, holder.Entity.VisualRig.HandAnchor.rotation);
                }
                else
                {
                    itemProxy.Item.transform.position = Vector3.Lerp(itemProxy.Item.transform.position, itemProxy.TargetPos, posLerp);
                    itemProxy.Item.transform.rotation = Quaternion.Slerp(itemProxy.Item.transform.rotation, itemProxy.TargetRot, rotLerp);
                }
            }
            foreach(var kv in _balls){var ball=kv.Value;if(!ball.Root)continue;ball.Root.position=Vector3.Lerp(ball.Root.position,ball.Target,posLerp);ball.Root.rotation=Quaternion.Slerp(ball.Root.rotation,ball.Rotation,rotLerp);ball.Root.localScale=Vector3.one*(1.3f*ball.Size);}
        }

        private void EnsureRoot()
        {
            if (!_clientRoot)
            {
                _clientRoot=ArenaSceneLayers.CreateRoundScope("客户端同步实体");
                _clientCharacters=ArenaSceneLayers.FindOrCreateContainer(_clientRoot,ArenaSceneLayers.Characters);
                _clientInteractables=ArenaSceneLayers.FindOrCreateContainer(_clientRoot,ArenaSceneLayers.Interactables);
            }
        }

        private void OnDestroy()
        {
            RebindNetService(null);
            if (Instance == this) Instance = null;
        }
    }
}
