using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Core;
using ArenaAnimals.Network;
using ArenaAnimals.LuaBridge;
#if ENABLE_XLUA
using XLua;
#endif
namespace ArenaAnimals.UI
{
    /// <summary>UGUI container and discrete network actions. Chinese presentation/actions are driven by Lua.</summary>
    public sealed class MultiplayerLobbyView:MonoBehaviour
    {
        public static MultiplayerLobbyView Instance{get;private set;}
        private INetService _net;private GameObject _roomPanel,_roomBackdrop,_entryBackdrop,_entryPanel,_disconnectPanel;
        private Text _status,_roomTitle,_roomHint,_address,_readyLabel,_disconnectText;
        private InputField _ipInput;private Button _start,_ready;
        private ISteamLobbyService _steam;private Button _invite;private Text _transportChoice;
        private readonly Text[] _slots=new Text[5];private readonly Image[] _slotColors=new Image[5];private readonly Image[] _slotPortraits=new Image[5];
        private readonly Button[] _mapButtons=new Button[2];
        private ArenaCameraUiFocus _entryFocus;private Image _roomBackground;private float _roomFade,_refreshTimer,_disconnectUntil;
        public bool IsLobbyVisible=>_roomPanel&&_roomPanel.activeSelf;
        public bool DisconnectNoticeVisible=>_disconnectPanel&&_disconnectPanel.activeSelf;
        public bool LocalReady=>_net.Lobby.GetSlot(_net.LocalEntityId).IsReady;
        public string SlotCaption(int slot)=>slot>=1&&slot<=5?_slots[slot-1].text:"";
#if ENABLE_XLUA
        private LuaFunction _stateFunction,_actionFunction;
#endif
        public void Initialize()
        {
            Instance=this;_net=GameEntry.Instance.NetService;_steam=_net as ISteamLobbyService;
#if ENABLE_XLUA
            if(XLuaManager.Instance.IsLuaActive)
            {var values=XLuaManager.Instance.Env.DoString("return require('UI.UI_MultiplayerLobby')");using(var module=(LuaTable)values[0]){_stateFunction=module.Get<LuaFunction>("OnState");_actionFunction=module.Get<LuaFunction>("OnAction");}}
#endif
            BuildEntry();BuildRoom();BuildDisconnectNotice();
            _net.OnLobbyStateChanged+=OnState;_net.OnLocalSlotAssigned+=OnSlot;_net.OnDisconnected+=OnDisconnect;OnState(_net.Lobby);
            if(_steam!=null)_steam.OnSteamStateChanged+=RefreshSteamPresentation;
            RefreshSteamPresentation();
        }
        private void BuildEntry()
        {
            var panel=ArenaUiPrimitives.Rect("MultiplayerLobbyBar",UIManager.Instance.GetLayerRoot(EUILayer.HUD),new Vector2(1,.5f),new Vector2(-24,18),new Vector2(248,386),new Vector2(1,.5f));_entryPanel=panel.gameObject;
            var pImg=panel.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleGoldCard(pImg,LambStyleUiTheme.PanelCharcoal,true);pImg.raycastTarget=false;
            _entryFocus=panel.gameObject.AddComponent<ArenaCameraUiFocus>();_entryFocus.enabled=false;
            var hdr=ArenaUiPrimitives.Label("NetHeader",panel,new Vector2(0,-9),new Vector2(248,26),18,"玩法大厅 · 匹配 / 开黑");hdr.color=LambStyleUiTheme.GoldAccent;
            _status=ArenaUiPrimitives.Label("NetStatus",panel,new Vector2(8,-36),new Vector2(232,26),13);_status.color=LambStyleUiTheme.MutedText;
            var hubBtn=ArenaUiPrimitives.Button("OpenModeHubBtn",panel,new Vector2(12,-68),new Vector2(224,42),"选模式 · 匹配 / 开黑");LambStyleUiTheme.StyleButton(hubBtn,LambStyleUiTheme.CrimsonAccent,LambStyleUiTheme.WarmText);hubBtn.GetComponentInChildren<Text>().fontSize=17;hubBtn.onClick.AddListener(()=>GameModeHubView.Instance?.Open());
            var soloBtn=AddButton("SoloBtn",panel,"单人 5 动物极速乱斗",new Vector2(12,-118),new Vector2(224,34),"solo");LambStyleUiTheme.StyleButton(soloBtn,LambStyleUiTheme.PanelWarm,LambStyleUiTheme.WarmText);soloBtn.GetComponentInChildren<Text>().fontSize=15;
            var host=AddButton("HostBtn",panel,"创建开黑房间（房主）",new Vector2(12,-158),new Vector2(224,34),"host");LambStyleUiTheme.StyleButton(host,LambStyleUiTheme.PanelWarm,LambStyleUiTheme.GoldAccent);host.GetComponentInChildren<Text>().fontSize=15;
            var field=ArenaUiPrimitives.Rect("IpField",panel,new Vector2(0,1),new Vector2(12,-200),new Vector2(148,34),new Vector2(0,1));var bg=ArenaUiPrimitives.Panel(field,LambStyleUiTheme.TrackBg,true);
            var text=ArenaUiPrimitives.Label("IpText",field,new Vector2(6,0),new Vector2(136,34),14);text.alignment=TextAnchor.MiddleLeft;
            _ipInput=field.gameObject.AddComponent<InputField>();_ipInput.targetGraphic=bg;_ipInput.textComponent=text;_ipInput.text="127.0.0.1";field.gameObject.AddComponent<ArenaCameraUiFocusOnSelect>();
            var join=AddButton("JoinBtn",panel,"加入",new Vector2(166,-200),new Vector2(70,34),"join");join.GetComponentInChildren<Text>().fontSize=15;LambStyleUiTheme.StyleButton(join,LambStyleUiTheme.TealAccent,LambStyleUiTheme.DarkText);
            var choice=AddButton("TransportChoice",panel,"",new Vector2(12,-242),new Vector2(224,30),"transport");_transportChoice=choice.GetComponentInChildren<Text>();_transportChoice.fontSize=14;
#if !ENABLE_MIRROR
            host.interactable=join.interactable=false;ArenaUiPrimitives.Label("NetTip",panel,new Vector2(6,-278),new Vector2(236,22),12,"需启用 ENABLE_MIRROR");
#else
            var tip=ArenaUiPrimitives.Label("NetTip",panel,new Vector2(6,-278),new Vector2(236,22),12,"填 IP 或 Steam 房间码直接加入");tip.color=LambStyleUiTheme.MutedText;
#endif
            LambStyleUiTheme.AddDiamondDivider(panel,new Vector2(18,-310),212f);
            var wardrobe=ArenaUiPrimitives.Button("EntryWardrobe",panel,new Vector2(12,-332),new Vector2(224,38),"搞笑衣帽间");LambStyleUiTheme.StyleButton(wardrobe,LambStyleUiTheme.GoldAccent,LambStyleUiTheme.DarkText);wardrobe.GetComponentInChildren<Text>().fontSize=16;wardrobe.onClick.AddListener(()=>WardrobeView.Instance?.Open());
        }
        private void BuildRoom()
        {
            var backdrop=ArenaUiPrimitives.Rect("LobbyFullScreenBackdrop",UIManager.Instance.GetLayerRoot(EUILayer.Window),Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero);backdrop.anchorMax=Vector2.one;backdrop.offsetMin=backdrop.offsetMax=Vector2.zero;_roomBackground=ArenaUiPrimitives.Panel(backdrop,new Color(.05f,.04f,.036f,1),true);_roomBackdrop=backdrop.gameObject;
            var panel=ArenaUiPrimitives.Rect("MultiplayerReadyLobby",backdrop,new Vector2(.5f,.5f),Vector2.zero,new Vector2(1480,690),new Vector2(.5f,.5f));_roomPanel=panel.gameObject;
            var rImg=panel.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleGoldCard(rImg,LambStyleUiTheme.PanelCharcoal,true);rImg.raycastTarget=true;panel.gameObject.AddComponent<ArenaCameraUiFocus>();
            _roomTitle=ArenaUiPrimitives.Label("LobbyTitle",panel,new Vector2(34,-20),new Vector2(1412,48),34,"恶搞道具大乱斗 · 好友开黑房间");_roomTitle.color=LambStyleUiTheme.GoldAccent;
            _address=ArenaUiPrimitives.Label("RoomAddress",panel,new Vector2(34,-72),new Vector2(1412,30),18);_address.color=LambStyleUiTheme.ParchmentCream;
            LambStyleUiTheme.AddDiamondDivider(panel,new Vector2(34,-108),1412f);
            for(int i=0;i<5;i++)
            {
                var slot=ArenaUiPrimitives.Rect("LobbySlot_"+(i+1),panel,new Vector2(0,1),new Vector2(32+i*224,-134),new Vector2(210,236),new Vector2(0,1));
                var slotBg=slot.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleGoldCard(slotBg,LambStyleUiTheme.SlotIdle,true);slotBg.raycastTarget=false;_slotColors[i]=slotBg;
                var frame=ArenaUiPrimitives.Rect("SlotPortraitFrame",slot,new Vector2(.5f,1),new Vector2(0,-12),new Vector2(106,106),new Vector2(.5f,1));
                var fImg=frame.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleCircleBadge(fImg,LambStyleUiTheme.PanelDeep,false);fImg.raycastTarget=false;
                var prt=ArenaUiPrimitives.Rect("SlotPortrait",frame,new Vector2(.5f,.5f),Vector2.zero,new Vector2(92,92),new Vector2(.5f,.5f));
                var pimg=prt.gameObject.AddComponent<Image>();pimg.preserveAspect=true;pimg.raycastTarget=false;pimg.sprite=LambStyleUiTheme.GetAnimalPortrait(1001+i);_slotPortraits[i]=pimg;
                _slots[i]=ArenaUiPrimitives.Label("SlotText",slot,new Vector2(8,-122),new Vector2(194,108),16);
            }
            var pickHdr=ArenaUiPrimitives.Label("PickTitle",panel,new Vector2(32,-384),new Vector2(1110,32),20,"选择你的出战动物 · 支持好友同选角色");pickHdr.alignment=TextAnchor.MiddleLeft;pickHdr.color=LambStyleUiTheme.GoldSoft;
            string[] animals={"黑帮大熊猫","嘴硬柴柴","冰河松鼠","圆头耄耋","篮球鸡哥"};
            for(int i=0;i<5;i++){var btn=AddButton("Pick_"+(1001+i),panel,animals[i],new Vector2(32+i*224,-424),new Vector2(210,60),"pick",1001+i);var iconRt=ArenaUiPrimitives.Rect("PickIcon",btn.transform,new Vector2(0,.5f),new Vector2(8,0),new Vector2(46,46),new Vector2(0,.5f));var iconImg=iconRt.gameObject.AddComponent<Image>();iconImg.preserveAspect=true;iconImg.raycastTarget=false;iconImg.sprite=LambStyleUiTheme.GetAnimalPortrait(1001+i);var lbl=btn.GetComponentInChildren<Text>();if(lbl){lbl.rectTransform.anchoredPosition=new Vector2(24,0);lbl.rectTransform.sizeDelta=new Vector2(178,60);lbl.fontSize=18;}}
            // 右侧房主设置抽屉框
            var drawer=ArenaUiPrimitives.Rect("HostControlDrawer",panel,new Vector2(0,1),new Vector2(1162,-134),new Vector2(286,476),new Vector2(0,1));
            var dImg=drawer.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleCard(dImg,LambStyleUiTheme.PanelDeep,false);dImg.raycastTarget=false;
            var hostArea=ArenaUiPrimitives.Label("HostArea",panel,new Vector2(1176,-146),new Vector2(258,32),21,"房主与开黑操作");hostArea.color=LambStyleUiTheme.GoldAccent;
            _mapButtons[0]=AddButton("ClassicMap",panel,"经典圆盘",new Vector2(1176,-188),new Vector2(258,42),"map",1);_mapButtons[1]=AddButton("DeskMap",panel,"魔鬼学习桌",new Vector2(1176,-240),new Vector2(258,42),"map",2);
            AddButton("CopyAddress",panel,"复制房间连接码",new Vector2(1176,-302),new Vector2(258,42),"copy");
            _invite=AddButton("InviteSteamFriends",panel,"邀请 Steam 好友",new Vector2(1176,-354),new Vector2(258,40),"invite");LambStyleUiTheme.StyleButton(_invite,LambStyleUiTheme.TealAccent,LambStyleUiTheme.DarkText);
            _start=AddButton("StartBrawl",panel,"开始大乱斗",new Vector2(1176,-414),new Vector2(258,58),"start");LambStyleUiTheme.StyleButton(_start,LambStyleUiTheme.CrimsonAccent,LambStyleUiTheme.WarmText);_start.GetComponentInChildren<Text>().fontSize=22;_ready=AddButton("Ready",panel,"准备",new Vector2(1176,-414),new Vector2(258,58),"ready");LambStyleUiTheme.StyleButton(_ready,LambStyleUiTheme.GoldAccent,LambStyleUiTheme.DarkText);_ready.GetComponentInChildren<Text>().fontSize=22;_readyLabel=_ready.GetComponentInChildren<Text>();
            AddButton("LeaveRoom",panel,"离开房间 · 返回单人",new Vector2(1176,-546),new Vector2(258,44),"solo");
            var hintBox=ArenaUiPrimitives.Rect("LobbyHintBox",panel,new Vector2(0,1),new Vector2(32,-506),new Vector2(1106,104),new Vector2(0,1));
            var hbImg=hintBox.gameObject.AddComponent<Image>();LambStyleUiTheme.StyleCard(hbImg,LambStyleUiTheme.PanelDeep,false);hbImg.raycastTarget=false;
            _roomHint=ArenaUiPrimitives.Label("LobbyHint",panel,new Vector2(46,-512),new Vector2(1078,92),19);_roomHint.alignment=TextAnchor.MiddleLeft;_roomHint.color=LambStyleUiTheme.ParchmentCream;
            var wardrobe=ArenaUiPrimitives.Button("LobbyWardrobe",panel,new Vector2(32,-626),new Vector2(260,42),"搞笑衣帽间");LambStyleUiTheme.StyleButton(wardrobe,LambStyleUiTheme.GoldAccent,LambStyleUiTheme.DarkText);wardrobe.GetComponentInChildren<Text>().fontSize=18;wardrobe.onClick.AddListener(()=>WardrobeView.Instance?.Open());_roomPanel.SetActive(false);_roomBackdrop.SetActive(false);
        }
        private void BuildDisconnectNotice()
        {
            var entry=ArenaUiPrimitives.Rect("DisconnectedEntryScreen",UIManager.Instance.GetLayerRoot(EUILayer.Window),Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero);entry.anchorMax=Vector2.one;entry.offsetMin=entry.offsetMax=Vector2.zero;ArenaUiPrimitives.Panel(entry,new Color(.025f,.035f,.05f,.99f),true);_entryBackdrop=entry.gameObject;
            var title=ArenaUiPrimitives.Rect("EntryTitle",entry,new Vector2(.5f,.5f),new Vector2(0,190),new Vector2(1000,70),new Vector2(.5f,.5f));ArenaUiPrimitives.Label("EntryTitleText",title,Vector2.zero,new Vector2(1000,70),32,"重新选择游戏模式 · 单人或再次加入房间");_entryBackdrop.SetActive(false);
            var panel=ArenaUiPrimitives.Rect("NetworkDisconnectNotice",UIManager.Instance.GetLayerRoot(EUILayer.Toast),new Vector2(.5f,1),new Vector2(0,-120),new Vector2(1080,76),new Vector2(.5f,1));ArenaUiPrimitives.Panel(panel,new Color(.34f,.06f,.07f,.97f));_disconnectPanel=panel.gameObject;
            _disconnectText=ArenaUiPrimitives.Label("DisconnectReason",panel,new Vector2(18,-8),new Vector2(1044,60),23);_disconnectPanel.SetActive(false);
        }
        private Button AddButton(string name,Transform root,string caption,Vector2 pos,Vector2 size,string action,int value=0)
        {var button=ArenaUiPrimitives.Button(name,root,pos,size,caption);button.GetComponentInChildren<Text>().fontSize=18;button.onClick.AddListener(()=>Dispatch(action,value));return button;}
        public void Dispatch(string action,int value=0)
        {
#if ENABLE_XLUA
            if(_actionFunction!=null){_actionFunction.Call(this,action,value);return;}
#endif
            switch(action){case "solo":StartSolo();break;case "host":CreateRoom();break;case "join":JoinRoom();break;case "pick":SendPick(value);break;case "map":SendMap(value);break;case "ready":SendReady(!LocalReady);break;case "start":StartPreparedMatch();break;case "copy":CopyRoomAddress();break;case "return":ReturnToRoom();break;case "invite":InviteSteamFriends();break;case "transport":ToggleTransport();break;}
        }
        private void RestoreEntry(){_entryFocus.enabled=false;_disconnectPanel.SetActive(false);var rect=(RectTransform)_entryPanel.transform;rect.SetParent(UIManager.Instance.GetLayerRoot(EUILayer.HUD),false);rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(1,.5f);rect.anchoredPosition=new Vector2(-24,30);_entryBackdrop.SetActive(false);}
        public void StartSolo(){RestoreEntry();GameEntry.Instance.SwitchToSoloMode();}
        public void CreateRoom(){RestoreEntry();GameEntry.Instance.StartMultiplayerHost();}
        public void JoinRoom(){RestoreEntry();GameEntry.Instance.JoinMultiplayerRoom(string.IsNullOrWhiteSpace(_ipInput.text)?"127.0.0.1":_ipInput.text.Trim());}
        public void JoinRoomWithAddress(string address){RestoreEntry();if(_ipInput)_ipInput.text=string.IsNullOrWhiteSpace(address)?"127.0.0.1":address.Trim();GameEntry.Instance.JoinMultiplayerRoom(string.IsNullOrWhiteSpace(address)?"127.0.0.1":address.Trim());}
        public void SendPick(int id)=>_net.PickLobbyAnimal(id);
        public void SendMap(int id)=>_net.SelectLobbyMap(id);
        public void SendReady(bool ready)=>_net.SetLobbyReady(ready);
        public void StartPreparedMatch(){if(!_net.StartLobbyMatch())_roomHint.text="请等待所有真人玩家准备。";}
        public void ReturnToRoom()=>_net.ReturnToLobby();
        public void CopyRoomAddress(){GUIUtility.systemCopyBuffer=_net.Lobby.RoomCodeOrAddress??"";_roomHint.text=_steam!=null&&_steam.SteamRoomActive?"Steam 房间码已复制；好友可填入加入栏，或接受 Steam 邀请。":"连接地址已复制；本机双开也可填 127.0.0.1。";}
        public void InviteSteamFriends(){if(_steam==null||!_steam.InviteSteamFriends())_roomHint.text="请在 Steam 中启用游戏内覆盖界面；也可复制房间码发给好友。";}
        public void ToggleTransport(){_steam?.SetPreferSteam(!_steam.PreferSteam);RefreshSteamPresentation();}
        private void RefreshSteamPresentation()
        {
            if(_transportChoice)_transportChoice.text=_steam!=null&&_steam.PreferSteam?(_steam.SteamAvailable?"建房：Steam 好友 P2P ▾":"建房：KCP（Steam 未就绪）▾"):"建房：KCP 本机 / 局域网 ▾";
            if(_invite)_invite.interactable=_steam!=null&&_steam.SteamRoomActive&&_net.IsHost&&_net.IsConnected;
        }
        private void OnSlot(int slot)=>OnState(_net.Lobby);
        private void OnState(LobbyState state)
        {
            for(int i=1;i<=5;i++){if(_slotPortraits[i-1]){var spr=LambStyleUiTheme.GetAnimalPortrait(state.GetSlot(i).AnimalConfigId);_slotPortraits[i-1].sprite=spr;_slotPortraits[i-1].enabled=spr!=null;}}
#if ENABLE_XLUA
            if(_stateFunction!=null){_stateFunction.Call(this,state,_net.LocalEntityId,_net.IsHost,_net.IsMultiplayerSession);return;}
#endif
            for(int i=1;i<=5;i++){var s=state.GetSlot(i);SetSlot(i,(i==1?"房主":"槽位 "+i)+"\n"+s.DisplayName+"\n"+(s.AnimalConfigId-1000)+" 号动物\n"+(s.IsReady?"已准备":"未准备"),s.IsHuman,i==_net.LocalEntityId);}
            SetRoomPresentation(_net.IsMultiplayerSession&&state.InLobby,"大乱斗 · 联机准备大厅",state.RoomCodeOrAddress,state.SelectedMapId==2?"魔鬼学习桌":"经典圆盘",_net.IsHost,state.CanStart,LocalReady,"真人准备后开战，空槽自动由 AI 补齐。");
        }
        public void SetSlot(int id,string caption,bool human,bool local)
        {if(id<1||id>5)return;_slots[id-1].text=caption;_slotColors[id-1].color=local?LambStyleUiTheme.SlotLocal:human?LambStyleUiTheme.SlotHuman:LambStyleUiTheme.SlotIdle;}
        public void SetRoomPresentation(bool visible,string title,string address,string map,bool host,bool canStart,bool ready,string hint)
        {
            if(visible&&!_roomPanel.activeSelf){_roomFade=0;var color=_roomBackground.color;color.a=0;_roomBackground.color=color;}
            _roomBackdrop.SetActive(visible);_roomPanel.SetActive(visible);_entryPanel.SetActive(!visible&&!_net.IsMultiplayerSession);_roomTitle.text=title;_address.text="连接地址："+address+"    ·    地图："+map;
            _start.gameObject.SetActive(host);_start.interactable=canStart&&_net.IsConnected;_ready.gameObject.SetActive(!host);_ready.interactable=_net.IsConnected;_readyLabel.text=ready?"取消准备":"准备";for(int i=0;i<2;i++)_mapButtons[i].interactable=host;_roomHint.text=hint;RefreshSteamPresentation();
        }
        private void OnDisconnect(string message){_disconnectText.text=message+"\n已返回入口；可重新加入或开始单人游戏。";_disconnectUntil=Time.unscaledTime+8;_disconnectPanel.SetActive(true);_entryBackdrop.SetActive(true);var rect=(RectTransform)_entryPanel.transform;rect.SetParent(_entryBackdrop.transform,false);rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=Vector2.zero;_entryPanel.SetActive(true);_entryFocus.enabled=true;}
        private void Update(){if(_roomBackdrop.activeSelf&&_roomFade<1){_roomFade=Mathf.MoveTowards(_roomFade,1,Time.unscaledDeltaTime*6);var color=_roomBackground.color;color.a=_roomFade;_roomBackground.color=color;}if(_disconnectPanel.activeSelf&&Time.unscaledTime>=_disconnectUntil)_disconnectPanel.SetActive(false);_refreshTimer-=Time.unscaledDeltaTime;if(_refreshTimer>0)return;_refreshTimer=.25f;if(_status.text!=_net.StatusLabel)_status.text=_net.StatusLabel;}
        public void ReleaseLua()
        {
#if ENABLE_XLUA
            _stateFunction?.Dispose();_actionFunction?.Dispose();_stateFunction=_actionFunction=null;
#endif
        }
        private void OnDestroy(){if(_steam!=null)_steam.OnSteamStateChanged-=RefreshSteamPresentation;if(_net!=null){_net.OnLobbyStateChanged-=OnState;_net.OnLocalSlotAssigned-=OnSlot;_net.OnDisconnected-=OnDisconnect;}ReleaseLua();if(Instance==this)Instance=null;}
    }
}
