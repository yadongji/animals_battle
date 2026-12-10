using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Tests
{
    // Three real timed rounds: AI, Lua cards, pickups and PhysX run without scripted eliminations.
    public sealed class P0ASessionSoakCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;private bool _active;
        private void OnLog(string text,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-arenaP0ASoak");if(index<0)yield break;
            _output=index+1<args.Length?args[index+1]:Application.persistentDataPath;Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;_active=true;
            yield return null;GetComponent<ArenaPlayerInput>().enabled=false;
            var tuning=ArenaSessionTuning.Current;tuning.DraftDuration=1.5f;tuning.RoundEndDuration=.5f;
            ConfigTables.Tuning.RoundDuration=20;Time.timeScale=3;
            var world=ArenaWorld.Instance;world.StartRound(1001,4);var match=GameEntry.Instance.Match;
            var species=new HashSet<int>();foreach(var actor in world.Animals)species.Add(actor.AnimalConfigId);
            if(species.Count!=5){Finish(false,"Progressive soak requires all five distinct production animals");yield break;}
            _checks.Add("Five unique production species participate in all three autonomous rounds");
            int previous=-1;var phases=new HashSet<string>();float deadline=Time.realtimeSinceStartup+55;
            while(match.CurrentPhase!=EMatchPhase.MatchSummary&&Time.realtimeSinceStartup<deadline)
            {
                string state=match.CurrentRound+":"+match.CurrentPhase;
                if(phases.Add(state))_checks.Add(state+" alive="+world.Animals.FindAll(a=>a.IsAlive).Count);
                if(match.CurrentPhase==EMatchPhase.Combat&&previous!=match.CurrentRound)
                {
                    previous=match.CurrentRound;
                    foreach(var a in world.Animals)if(a.EquippedCardIds.Count!=match.CurrentRound){Finish(false,"Actor missing cumulative native Lua picks for this round");yield break;}
                    _checks.Add("Round "+previous+" all five actors retain one additional pick per round");
                }
                yield return null;
            }
            if(match.CurrentPhase!=EMatchPhase.MatchSummary){Finish(false,"Timed AI session failed to reach summary");yield break;}
            int total=0;foreach(int score in match.Scores)total+=score;
            if(match.CurrentRound!=3||total!=33){Finish(false,"Three-round ranking score total must equal 33");yield break;}
            _checks.Add("Three autonomous rounds finish with a total of 33 ranking points");
            if(_warnings.Count>0){Finish(false,"Runtime produced warnings/errors");yield break;}
            _checks.Add("No warnings/errors during native Lua and AI physics soak");Finish(true,"");
        }
        private void Finish(bool passed,string error)
        {
            Time.timeScale=1;Application.logMessageReceived-=OnLog;_active=false;
            File.WriteAllText(Path.Combine(_output,"p0a-soak-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);
        }
        private void OnDestroy(){if(_active){Application.logMessageReceived-=OnLog;Time.timeScale=1;}}
    }
}
