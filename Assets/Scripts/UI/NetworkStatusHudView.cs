using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Network;
namespace ArenaAnimals.UI
{
    public sealed class NetworkStatusHudView:MonoBehaviour
    {
        private INetService _net;private GameObject _panel;private Text _role,_ping;
        private readonly string[] _pingLabels=new string[2002],_roles=new string[12];
        private int _lastPing=-1,_lastRole=-1;private bool _visible;
        public bool IsVisible=>_visible;
        public string DisplayedPing=>_ping?_ping.text:"";
        public void Initialize(INetService net)
        {
            _net=net;for(int i=0;i<=2000;i++)_pingLabels[i]="Ping "+i+" ms";_pingLabels[2001]="Ping >2000 ms";
            for(int role=0;role<2;role++)for(int count=0;count<=5;count++)_roles[role*6+count]=(role==0?"房主":"客机")+" · 真人 "+count+"/5 ·";
            var panel=ArenaUiPrimitives.Rect("NetworkStatusHUD",UIManager.Instance.GetLayerRoot(EUILayer.HUD),Vector2.one,new Vector2(-28,-153),new Vector2(420,34),Vector2.one);_panel=panel.gameObject;ArenaUiPrimitives.Panel(panel,new Color(.025f,.04f,.06f,.88f));_role=ArenaUiPrimitives.Label("RoleHumans",panel,new Vector2(8,0),new Vector2(250,34),17);_ping=ArenaUiPrimitives.Label("PingMs",panel,new Vector2(260,0),new Vector2(150,34),17);_panel.SetActive(false);
        }
        public void TickPresentation()
        {
            bool visible=_net.IsMultiplayerSession&&_net.IsConnected;if(_visible!=visible){_visible=visible;_panel.SetActive(visible);}if(!visible)return;
            int role=(_net.IsHost?0:6)+Mathf.Clamp(_net.ConnectedHumanCount,0,5),ping=Mathf.Clamp(_net.CurrentPingMs,0,2001);
            if(role!=_lastRole){_lastRole=role;_role.text=_roles[role];}if(ping!=_lastPing){_lastPing=ping;_ping.text=_pingLabels[ping];_ping.color=ping<60?new Color(.3f,1,.55f):ping<=140?new Color(1,.83f,.25f):new Color(1,.28f,.25f);}
        }
        private void Update()=>TickPresentation();
    }
}
