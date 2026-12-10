using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.GameMode;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Core
{
    public interface ISteamAchievementSink{void UnlockAchievement(string id);}
    [Serializable]public sealed class ArenaAchievementRecord{public string id;public bool unlocked;public float progress;}
    [Serializable]public sealed class ArenaAchievementSave{public int version=2;public ArenaAchievementRecord[] achievements;public float[] totals;}
    public sealed class ArenaAchievementSystem:MonoBehaviour
    {
        public static ArenaAchievementSystem Instance{get;private set;}
        public static readonly string[] Ids={"chair_master","cat_litter_pro","durian_pass","pinball_king","frisbee_ace","burp_blast","panda_bulldozer","beetle_gatling","chair_slacker","iron_miracle","paint_palette"};
        public static readonly string[] Names={"天下武功，唯有折凳","职业铲屎官","击鼓传榴莲","力大砖飞·桌面台球","纸片飞盘大师","饱嗝震四方","圆滚滚推土机","嘴硬三连","带薪摸鱼王","残血铁胃奇迹","年度调色盘"};
        public static readonly string[] Descriptions={"折凳拍扁或套住一位对手","完整刨完猫砂，埋掉臭气圈","拔下头顶榴莲后反砸命中","一次击飞让对手撞墙三连弹","把扁饼干再次拍成飞盘","消化后的饱嗝震退至少一人","一次肉弹翻滚撞飞两名对手","一轮三次充气，嘴硬到底","一轮安稳摸鱼回复二十点血","濒危时靠残血铁胃回血救命","同一轮被泼上三种水彩颜料"};
        public static readonly float[] Goals={1,1,1,3,1,1,2,3,20,1,3};
        public ArenaAchievementRecord[] Records{get;private set;}
        public readonly float[] LifetimeTotals=new float[11];private readonly float[] _unsavedTotals=new float[11];
        public readonly List<int> NewThisMatch=new(10);
        public string PersistencePath{get;private set;}
        public bool AllowLabMetricsForTests;
        private readonly float[,] _stats=new float[6,11];private readonly float[] _chairHeal=new float[6],_biscuit=new float[6];private int _round,_lastPhase=-1;private ISteamAchievementSink _sink;
        private string _temporaryPath;
        public int UnlockedCount{get{int count=0;for(int i=0;i<Records.Length;i++)if(Records[i].unlocked)count++;return count;}}
        private void Awake()
        {
            Instance=this;PersistencePath=Path.Combine(Application.persistentDataPath,"arena_achievements.json");var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-arenaAchievementTestPath");if(at>=0)PersistencePath=args[at+1];
            Records=new ArenaAchievementRecord[11];for(int i=0;i<11;i++)Records[i]=new ArenaAchievementRecord{id=Ids[i]};Reload();
            _temporaryPath=PersistencePath+".writing-"+Guid.NewGuid().ToString("N");
            EventBus.Instance.Subscribe<AnimalComedyMetricEvent>(OnMetric);EventBus.Instance.Subscribe<CardTriggeredEvent>(OnCard);EventBus.Instance.Subscribe<ArenaMatchLifecycleEvent>(OnMatch);EventBus.Instance.Subscribe<HudSnapshot>(OnHud);
        }
        public void SetSteamSink(ISteamAchievementSink sink){_sink=sink;for(int i=0;i<11;i++)if(Records[i].unlocked)_sink?.UnlockAchievement(Ids[i]);}
        public void Reload()
        {
            if(!File.Exists(PersistencePath))return;
            try{var data=JsonUtility.FromJson<ArenaAchievementSave>(File.ReadAllText(PersistencePath));if(data?.achievements==null)return;foreach(var entry in data.achievements){int i=Array.IndexOf(Ids,entry.id);if(i<0)continue;Records[i].unlocked=entry.unlocked;Records[i].progress=Mathf.Clamp(entry.progress,0,Goals[i]);}if(data.totals!=null)Array.Copy(data.totals,LifetimeTotals,Math.Min(11,data.totals.Length));Array.Clear(_unsavedTotals,0,11);}
            catch(Exception e)when(e is IOException||e is ArgumentException){Debug.Log("[Achievements] Existing save could not be read: "+e.Message);}
        }
        public void Save()
        {
            try
            {
                // Local host/client processes share a profile; merge unlocks and use distinct atomic-write files.
                Directory.CreateDirectory(Path.GetDirectoryName(PersistencePath));using(var lease=new FileStream(PersistencePath+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
                {
                    var totals=new float[11];
                    if(File.Exists(PersistencePath)){var old=JsonUtility.FromJson<ArenaAchievementSave>(File.ReadAllText(PersistencePath));if(old?.achievements!=null)foreach(var entry in old.achievements){int i=Array.IndexOf(Ids,entry.id);if(i<0)continue;Records[i].unlocked|=entry.unlocked;Records[i].progress=Mathf.Max(Records[i].progress,Mathf.Clamp(entry.progress,0,Goals[i]));}if(old?.totals!=null)Array.Copy(old.totals,totals,Math.Min(11,old.totals.Length));}
                    for(int i=0;i<11;i++)totals[i]+=_unsavedTotals[i];
                    File.WriteAllText(_temporaryPath,JsonUtility.ToJson(new ArenaAchievementSave{achievements=Records,totals=totals},true));
                    if(File.Exists(PersistencePath))File.Replace(_temporaryPath,PersistencePath,PersistencePath+".bak");else File.Move(_temporaryPath,PersistencePath);Array.Copy(totals,LifetimeTotals,11);Array.Clear(_unsavedTotals,0,11);
                }
            }
            catch(Exception e)when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException){Debug.Log("[Achievements] Save deferred until the next discrete save point: "+e.Message);}
        }
        private void ResetMatch(){Array.Clear(_stats,0,_stats.Length);Array.Clear(_chairHeal,0,_chairHeal.Length);Array.Clear(_biscuit,0,_biscuit.Length);NewThisMatch.Clear();_round=0;}
        private void OnMatch(ArenaMatchLifecycleEvent e){if(e.Starting)ResetMatch();else Save();}
        private void OnHud(HudSnapshot h)
        {
            if(h.Round!=_round){_round=h.Round;Array.Clear(_chairHeal,0,_chairHeal.Length);}
            if(!ArenaWorld.IsAuthoritative&&h.Round==1&&h.Phase==(int)EMatchPhase.CardDraft&&_lastPhase==(int)EMatchPhase.MatchSummary)ResetMatch();
            if(h.Phase==(int)EMatchPhase.MatchSummary&&_lastPhase!=h.Phase)Save();_lastPhase=h.Phase;
        }
        private void OnCard(CardTriggeredEvent e){if(e.CardId==3009&&!e.TextOnly&&!string.IsNullOrEmpty(e.ShortText)&&e.ShortText.StartsWith("残血",StringComparison.Ordinal))OnMetric(new AnimalComedyMetricEvent{EntityId=e.EntityId,Kind=EComedyMetric.IronMiracle,Value=1});}
        private void OnMetric(AnimalComedyMetricEvent e)
        {
            if((ComedyLabController.IsActive&&!AllowLabMetricsForTests)||e.EntityId<1||e.EntityId>5)return;
            int index=e.Kind switch{EComedyMetric.ChairFlatten=>0,EComedyMetric.ChairFrame=>0,EComedyMetric.CatBuried=>1,EComedyMetric.DurianRebound=>2,EComedyMetric.WallBounce=>3,EComedyMetric.Frisbee=>4,EComedyMetric.BurpHit=>5,EComedyMetric.PandaRollHit=>6,EComedyMetric.BeetleRapidPush=>7,EComedyMetric.ChairHeal=>8,EComedyMetric.IronMiracle=>9,EComedyMetric.PaintPalette=>10,_=>-1};
            if(e.Kind==EComedyMetric.ChairInterrupted){_chairHeal[e.EntityId]=0;return;}if(index<0)return;
            _stats[e.EntityId,index]+=index==3||index==6||index==7?1:Mathf.Max(0,e.Value);if(e.Kind==EComedyMetric.ChairFlatten&&e.TargetId>0&&e.TargetId<6)_biscuit[e.TargetId]++;
            float progress=e.Value;if(index==8){_chairHeal[e.EntityId]+=e.Value;progress=_chairHeal[e.EntityId];}
            if(e.EntityId!=(GameEntry.Instance?.NetService?.LocalEntityId??1))return;
            float increment=index==3||index==6||index==7?1:Mathf.Max(0,e.Value);LifetimeTotals[index]+=increment;_unsavedTotals[index]+=increment;
            var record=Records[index];if(record.unlocked)return;float prior=record.progress;record.progress=Mathf.Max(record.progress,Mathf.Min(Goals[index],progress));bool unlocked=record.progress>=Goals[index];if(prior==record.progress&&!unlocked)return;
            if(unlocked){record.unlocked=true;NewThisMatch.Add(index);Save();_sink?.UnlockAchievement(record.id);}EventBus.Instance.Publish(new AchievementChangedEvent{Index=index,Unlocked=unlocked,UnlockedCount=UnlockedCount});
        }
        public int AwardIndex(int entityId)
        {
            if(entityId<1||entityId>5)return -1;if(_biscuit[entityId]>0)return 10;
            int best=-1;float score=0;for(int i=0;i<11;i++){float value=_stats[entityId,i]/Goals[i];if(value>score){score=value;best=i;}}return best==10?11:best;
        }
        public static string AwardTitle(int index)=>index==11?Names[10]:index==10?"年度扁饼干":index>=0&&index<10?Names[index]:"热心气氛组";
        private void OnDestroy(){EventBus.Instance.Unsubscribe<AnimalComedyMetricEvent>(OnMetric);EventBus.Instance.Unsubscribe<CardTriggeredEvent>(OnCard);EventBus.Instance.Unsubscribe<ArenaMatchLifecycleEvent>(OnMatch);EventBus.Instance.Unsubscribe<HudSnapshot>(OnHud);if(Instance==this)Instance=null;}
    }
}
