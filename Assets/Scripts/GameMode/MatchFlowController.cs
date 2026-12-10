using System;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Network;

namespace ArenaAnimals.GameMode
{
    public sealed class MatchFlowController : MonoBehaviour
    {
        public EMatchPhase CurrentPhase { get; private set; } = EMatchPhase.Boot;
        public float PhaseTimer { get; private set; }
        public int CurrentRound { get; private set; }
        public int WinnerId { get; private set; }
        public int DraftId { get; private set; }
        public bool IsSolo { get; private set; }
        public int TotalRounds => GameEntry.LegacyValidation ? 1 : ArenaSessionTuning.Current.TotalRounds;
        public readonly int[] Scores = new int[6], Ranks = new int[6], OfferedCards = new int[3], PreviousCards = new int[3];
        private readonly int[,] _builds=new int[6,3];
        private readonly bool[] _granted=new bool[6];
        public int RerollsRemaining{get;private set;}
        private bool _loserProtection;
        private INetService _net;
        private int _eliminations;
        private float _draftPublish;
        private bool _finalized;
        public void Initialize(INetService net)
        {
            _net = net; CurrentPhase = EMatchPhase.Lobby;
            net.OnCardDraftSubmitted += OnCardsSubmitted;
            EventBus.Instance.Subscribe<AnimalEliminatedEvent>(OnEliminated);
        }
        public void StartNewMatch(bool isSolo)
        {
            if (!_net.IsHost) return;
            IsSolo=isSolo;
            EventBus.Instance.Publish(new ArenaMatchLifecycleEvent{Starting=true,Round=1});
            Array.Clear(Scores, 0, Scores.Length); Array.Clear(PreviousCards, 0, PreviousCards.Length);
            Array.Clear(_builds,0,_builds.Length);_loserProtection=false;
            CurrentRound = 1; BeginRound();
        }
        public void EnterLobby()
        {
            CurrentPhase=EMatchPhase.Lobby;PhaseTimer=0;CurrentRound=0;WinnerId=0;DraftId++;
            _eliminations=0;_finalized=false;_loserProtection=false;RerollsRemaining=0;
            Array.Clear(Scores,0,Scores.Length);Array.Clear(Ranks,0,Ranks.Length);
            Array.Clear(_builds,0,_builds.Length);Array.Clear(_granted,0,_granted.Length);
            Array.Clear(OfferedCards,0,OfferedCards.Length);Array.Clear(PreviousCards,0,PreviousCards.Length);
            PublishDraft();
        }
        private void BeginRound()
        {
            Array.Clear(Ranks, 0, Ranks.Length); Array.Clear(OfferedCards, 0, OfferedCards.Length);
            WinnerId = _eliminations = 0; _finalized = false;
            Array.Clear(_granted,0,_granted.Length);RerollsRemaining=CurrentRound>1&&_loserProtection?1:0;
            CurrentPhase = EMatchPhase.CardDraft; DraftId++;
            PhaseTimer = ArenaSessionTuning.Current.DraftDuration;
            ArenaWorld.Instance.PrepareRound();
            if(ItemBattleRules.Enabled)Array.Clear(_builds,0,_builds.Length);
            foreach(var actor in ArenaWorld.Instance.Animals)ArenaWorldApi.EquipActorCards(actor.EntityId,_builds[actor.EntityId,0],_builds[actor.EntityId,1],_builds[actor.EntityId,2]);
            for(int i=0;i<3;i++)PreviousCards[i]=_builds[1,i];
            if (GameEntry.LegacyValidation || !XLuaManager.Instance.IsLuaActive) { EnterCombat(); return; }
            XLuaManager.Instance.PrepareDraft(); PublishDraft();
        }
        public bool SetDraftOffer(int[] ids)
        {
            if (!_net.IsHost || CurrentPhase != EMatchPhase.CardDraft || ids == null || ids.Length != 3) return false;
            for (int i = 0; i < ids.Length; i++)
            {
                if (!ArenaWorldApi.IsAllowedCard(ids[i])) return false;
                if(ItemBattleRules.Enabled&&!ItemBattleRules.IsDraftProp(ids[i]))return false;
                for (int j = 0; j < i; j++) if (ids[j] == ids[i]) return false;
            }
            Array.Copy(ids, OfferedCards, 3); return true;
        }
        private void OnCardsSubmitted(CardDraftSelectionPacket packet)
        {
            if (!_net.IsHost || CurrentPhase != EMatchPhase.CardDraft || !_net.IsHumanSlot(packet.EntityId) || packet.DraftId != DraftId) return;
            var ids = packet.SelectedCardIds;
            if(ids==null||ids.Length!=1||Array.IndexOf(OfferedCards,ids[0])<0||!GrantDraftCard(packet.EntityId,ids[0]))return;
            if (AllHumanSlotsGranted()) EnterCombat();
        }
        private bool AllHumanSlotsGranted()
        {
            if (!ArenaWorld.Instance) return true;
            foreach (var actor in ArenaWorld.Instance.Animals)
            {
                if (_net.IsHumanSlot(actor.EntityId) && !_granted[actor.EntityId]) return false;
            }
            return true;
        }
        public bool GrantDraftCard(int entityId,int cardId)
        {
            if(!_net.IsHost||CurrentPhase!=EMatchPhase.CardDraft||entityId<1||entityId>ArenaWorld.Instance.Animals.Count||_granted[entityId]||!ArenaWorldApi.IsAllowedCard(cardId))return false;
            if(ItemBattleRules.Enabled&&!ItemBattleRules.IsDraftProp(cardId))return false;
            int slot=ItemBattleRules.Enabled?0:Mathf.Clamp(CurrentRound-1,0,2);_builds[entityId,slot]=cardId;
            if(!ArenaWorldApi.EquipActorCards(entityId,_builds[entityId,0],_builds[entityId,1],_builds[entityId,2]))return false;
            _granted[entityId]=true;if(entityId==1)for(int i=0;i<3;i++)PreviousCards[i]=_builds[1,i];return true;
        }
        public bool TryUseDraftReroll(int draftId)
        {if(!_net.IsHost||CurrentPhase!=EMatchPhase.CardDraft||DraftId!=draftId||RerollsRemaining<=0)return false;RerollsRemaining--;DraftId++;return true;}
        private void EnterCombat()
        {
            CurrentPhase = EMatchPhase.Combat; PhaseTimer = ConfigTables.Tuning.RoundDuration;
            ArenaWorld.Instance.SetRoundFrozen(false); ArenaWorld.Instance.ClearInputs(); PublishDraft();
            XLuaManager.Instance.CombatStarted();
        }
        public void Tick(float dt)
        {
            if(ArenaAnimals.Presentation.ComedyLabController.IsActive)return;
            if (!_net.IsHost) return;
            if (CurrentPhase == EMatchPhase.Combat)
            {
                if (ArenaWorld.Instance && ArenaWorld.Instance.IsKoFinishPending) return;
                PhaseTimer = Mathf.Max(0, PhaseTimer - dt);
                if (PhaseTimer <= 0) ArenaWorld.Instance.FinishByHealth();
            }
            else if (CurrentPhase == EMatchPhase.CardDraft)
            {
                PhaseTimer = Mathf.Max(0, PhaseTimer - dt); _draftPublish -= dt;
                if (_draftPublish <= 0) { _draftPublish = .1f; PublishDraft(); }
                if (PhaseTimer <= 0)
                {
                    if (ArenaWorld.Instance)
                    {
                        foreach (var actor in ArenaWorld.Instance.Animals)
                        {
                            if (!_granted[actor.EntityId] && OfferedCards[0] > 0) GrantDraftCard(actor.EntityId, OfferedCards[UnityEngine.Random.Range(0, 3)]);
                        }
                    }
                    XLuaManager.Instance.AutoConfirmDraft();
                    if (CurrentPhase == EMatchPhase.CardDraft) EnterCombat();
                }
            }
            else if (CurrentPhase == EMatchPhase.RoundEnd && !GameEntry.LegacyValidation)
            {
                PhaseTimer = Mathf.Max(0, PhaseTimer - dt); if (PhaseTimer <= 0) AdvanceRound();
            }
        }
        public void AdvanceRound()
        {
            if (!_net.IsHost || CurrentPhase != EMatchPhase.RoundEnd) return;
            if (GameEntry.LegacyValidation) { StartNewMatch(true); return; }
            if (CurrentRound < TotalRounds) { CurrentRound++; BeginRound(); }
        }
        public bool TrySkipSpectatorRound()
        {
            var world=ArenaWorld.Instance;
            if(!_net.IsHost||!IsSolo||CurrentPhase!=EMatchPhase.Combat||!world||!world.LocalPlayer||world.LocalPlayer.IsAlive)return false;
            int alive=0;foreach(var actor in world.Animals)if(actor.IsAlive)alive++;
            if(alive<2)return false;
            world.FinishByHealth();return true;
        }
        private void OnEliminated(AnimalEliminatedEvent e)
        {
            if (CurrentPhase != EMatchPhase.Combat || e.EntityId < 1 || e.EntityId >= Ranks.Length || Ranks[e.EntityId] != 0) return;
            Ranks[e.EntityId] = ArenaWorld.Instance.Animals.Count - _eliminations; _eliminations++;
        }
        public void NotifyRoundFinished(int winnerId)
        {
            if (!_net.IsHost || CurrentPhase != EMatchPhase.Combat || _finalized) return;
            _finalized = true; WinnerId = winnerId;
            if (!GameEntry.LegacyValidation)
            {
                var remaining = ArenaWorld.Instance.Animals.FindAll(a => Ranks[a.EntityId] == 0);
                remaining.Sort((a,b) => { int hp = (b.CurrentHp / b.MaxHp).CompareTo(a.CurrentHp / a.MaxHp); return hp != 0 ? hp : a.EntityId.CompareTo(b.EntityId); });
                int rank = 1;
                foreach (var a in remaining) Ranks[a.EntityId] = rank++;
                var points = ArenaSessionTuning.Current.RankPoints;
                foreach (var a in ArenaWorld.Instance.Animals)
                {
                    int r = Ranks[a.EntityId];
                    if (r > 0 && r <= points.Length) Scores[a.EntityId] += points[r - 1];
                    if (r == 1) WinnerId = a.EntityId;
                }
                int lowest=int.MaxValue;foreach(var a in ArenaWorld.Instance.Animals)lowest=Mathf.Min(lowest,Scores[a.EntityId]);
                _loserProtection=Ranks[1]==ArenaWorld.Instance.Animals.Count||Scores[1]==lowest;
            }
            CurrentPhase = CurrentRound >= TotalRounds && !GameEntry.LegacyValidation ? EMatchPhase.MatchSummary : EMatchPhase.RoundEnd;
            PhaseTimer = CurrentPhase == EMatchPhase.RoundEnd ? ArenaSessionTuning.Current.RoundEndDuration : 0;
            ArenaWorld.Instance.SetRoundFrozen(true); XLuaManager.Instance.RoundEnded(); PublishDraft();
            if(CurrentPhase==EMatchPhase.MatchSummary)EventBus.Instance.Publish(new ArenaMatchLifecycleEvent{Starting=false,Round=CurrentRound});
            if (CurrentPhase == EMatchPhase.MatchSummary || GameEntry.LegacyValidation)
                _net.ReportSteamMatchResult(GameEntry.LegacyValidation ? winnerId == 1 : IsOverallWinner(1), GameEntry.LegacyValidation ? winnerId == 1 : IsOverallWinner(1));
        }
        public bool IsOverallWinner(int id)
        {
            int myScore = id >= 0 && id < Scores.Length ? Scores[id] : 0;
            int myRank = id >= 0 && id < Ranks.Length && Ranks[id] > 0 ? Ranks[id] : 99;
            foreach (var a in ArenaWorld.Instance.Animals)
            {
                if (a.EntityId == id) continue;
                int otherScore = Scores[a.EntityId];
                if (otherScore > myScore) return false;
                if (otherScore == myScore)
                {
                    int otherRank = Ranks[a.EntityId] > 0 ? Ranks[a.EntityId] : 99;
                    if (otherRank < myRank) return false;
                }
            }
            return true;
        }
        public void PublishDraft() => EventBus.Instance.Publish(new DraftSnapshot {
            DraftId = DraftId, Round = CurrentRound, Remaining = PhaseTimer, Active = CurrentPhase == EMatchPhase.CardDraft,
            OfferA = OfferedCards[0], OfferB = OfferedCards[1], OfferC = OfferedCards[2], Rerolls=RerollsRemaining,
            PreviousA = PreviousCards[0], PreviousB = PreviousCards[1], PreviousC = PreviousCards[2]
        });
        public void ApplyRemoteState(WorldSnapshot snapshot)
        {
            if(_net==null||_net.IsHost)return;
            CurrentPhase=snapshot.Phase;CurrentRound=snapshot.Round;WinnerId=snapshot.WinnerId;DraftId=snapshot.DraftId;PhaseTimer=snapshot.PhaseTimer;
            for(int id=1;id<6;id++)Scores[id]=snapshot.Scores.Get(id);
        }
        private void OnDestroy()
        {
            if (_net != null) _net.OnCardDraftSubmitted -= OnCardsSubmitted;
            EventBus.Instance.Unsubscribe<AnimalEliminatedEvent>(OnEliminated);
        }
    }
}
