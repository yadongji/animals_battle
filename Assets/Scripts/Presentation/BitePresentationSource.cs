using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Presentation
{
    [DefaultExecutionOrder(215)]
    public sealed class BitePresentationSource:MonoBehaviour
    {
        private readonly bool[] _visible=new bool[6];
        private void LateUpdate()=>TickPresentation();
        internal void TickPresentation()
        {
            var world=ArenaWorld.Instance;
            for(int id=1;id<6;id++)
            {
                AnimalEntity target=null;if(world&&world.InCombat)for(int i=0;i<world.Animals.Count;i++)if(world.Animals[i].EntityId==id){target=world.Animals[i];break;}
                var biter=target&&target.IsAlive?AnimalBeetlePassiveComp.FindBiter(target):null;
                if(!biter){if(_visible[id]){_visible[id]=false;EventBus.Instance.Publish(new BiteEscapePromptSnapshot{EntityId=id});}continue;}
                _visible[id]=true;var paper=target.VisualRig.PaperVisual;
                var head=paper&&paper.isActiveAndEnabled?paper.ComedyHeadPosition:target.VisualRig.HeadAnchor.position;
                EventBus.Instance.Publish(new BiteEscapePromptSnapshot{EntityId=id,BiterId=biter.GetComponent<AnimalEntity>().EntityId,Visible=true,Clicks=biter.BiteEscapeClicks,Required=biter.BiteEscapeRequired,HeadPosition=head});
            }
        }
    }
}
