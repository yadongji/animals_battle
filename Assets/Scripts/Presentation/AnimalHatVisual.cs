using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Network;
namespace ArenaAnimals.Presentation
{
    [DefaultExecutionOrder(190)]
    public sealed class AnimalHatVisual:MonoBehaviour
    {
        private AnimalEntity _owner;private Transform _root;private PaperBillboardVisual _paper;private static Mesh _crown;
        private readonly Transform[] _mounts=new Transform[4],_ghosts=new Transform[4];
        private readonly PaperStandeeRenderer[] _art=new PaperStandeeRenderer[4],_ghostArt=new PaperStandeeRenderer[4];
        private readonly WardrobeAccessoryArt[] _entries=new WardrobeAccessoryArt[4];
        private readonly Vector3[] _origins=new Vector3[4],_velocities=new Vector3[4];
        private readonly Quaternion[] _rotations=new Quaternion[4];private readonly float[] _flight=new float[4];
        private CosmeticLoadout _loadout;
        public CosmeticLoadout Loadout=>_loadout;
        public byte HatId=>CosmeticLoadout.Id(_loadout.HeadTopSlot);
        public bool IsVisible=>_mounts[0]&&_mounts[0].gameObject.activeInHierarchy;
        public float Clearance=>HatId>0&&CosmeticLoadout.Damage(_loadout.HeadTopSlot)!=2?.22f*_owner.VisualRig.TotalVisualScale:0;
        public void Initialize(AnimalEntity owner){_owner=owner;_paper=owner.GetComponentInChildren<PaperBillboardVisual>();}
        private void OnEnable()=>EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnRoundReset);
        private void OnDisable()=>EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnRoundReset);
        private void OnRoundReset(WorldPresentationResetEvent e){SetLoadout(_loadout.Selection);for(int i=0;i<4;i++)if(_ghosts[i])_ghosts[i].gameObject.SetActive(false);}
        public void SetHat(byte id){var value=_loadout;value.HeadTopSlot=id<=4?id:(byte)0;SetLoadout(value);}
        public void SetLoadout(CosmeticLoadout loadout)=>ApplyLoadout(loadout,false,Vector3.zero);
        public void EquipSelection(CosmeticLoadout selection)
        {
            for(int i=0;i<4;i++){var slot=(ECosmeticSlot)i;byte old=_loadout.Get(slot);if(CosmeticLoadout.Id(old)==selection.Get(slot))selection.Set(slot,old);}
            SetLoadout(selection);
        }
        public void ApplySnapshot(CosmeticLoadout loadout)
        {
            // Reliable break cues can overtake an older unreliable snapshot. A slot is
            // repaired only by changing its selected ID or by creating next-round actors.
            for(int i=0;i<4;i++){var slot=(ECosmeticSlot)i;byte old=_loadout.Get(slot),next=loadout.Get(slot);if(CosmeticLoadout.Id(old)==CosmeticLoadout.Id(next)&&CosmeticLoadout.Damage(old)>CosmeticLoadout.Damage(next))loadout.Set(slot,old);}
            SetLoadout(loadout);
        }
        public void ApplyLoadout(CosmeticLoadout loadout,bool playBreak,Vector3 direction)
        {
            if(_loadout.Equals(loadout)&&!playBreak)return;
            var old=_loadout;_loadout=loadout;
            if(!_root){_root=new GameObject("WardrobeHatRoot").transform;_root.SetParent(transform,false);}
            for(int i=0;i<4;i++)
            {
                var slot=(ECosmeticSlot)i;byte raw=loadout.Get(slot),id=CosmeticLoadout.Id(raw);var entry=WardrobeAccessoryCatalog.Current.Find(slot,id);
                if(entry==null){_entries[i]=null;_loadout.Set(slot,0);if(_mounts[i])_mounts[i].gameObject.SetActive(false);if(_ghosts[i])_ghosts[i].gameObject.SetActive(false);continue;}
                if(!_mounts[i])
                {
                    _mounts[i]=new GameObject(slot.ToString()).transform;_mounts[i].SetParent(_root,false);
                    _art[i]=MakeArt(_mounts[i],entry,_paper);
                    _ghosts[i]=new GameObject("FlyingAccessory_"+slot).transform;_ghosts[i].SetParent(_root,false);_ghostArt[i]=MakeArt(_ghosts[i],entry,_paper);_ghosts[i].gameObject.SetActive(false);
                }
                _entries[i]=entry;_art[i].Width=_ghostArt[i].Width=entry.Size.x;_art[i].Height=_ghostArt[i].Height=entry.Size.y;_art[i].EnsureGeometry();_ghostArt[i].EnsureGeometry();var damaged=CosmeticLoadout.Damage(raw);var texture=damaged>0&&entry.BrokenTexture?entry.BrokenTexture:entry.Texture;
                _art[i].SetAppearance(texture,Color.white,0,Color.white);_ghostArt[i].SetAppearance(texture,Color.white,0,Color.white);
                if(playBreak&&damaged==2&&(CosmeticLoadout.Damage(old.Get(slot))==0||!_ghosts[i].gameObject.activeSelf))LaunchGhost(i,direction);
            }
            TickPresentation(0);
        }
        private static PaperStandeeRenderer MakeArt(Transform parent,WardrobeAccessoryArt entry,PaperBillboardVisual paper)
        {
            var art=parent.gameObject.AddComponent<PaperStandeeRenderer>();art.PaperMaterial=paper?paper.PaperMaterial:null;art.QuadMesh=paper?paper.QuadMesh:null;art.Texture=entry.Texture;art.Width=entry.Size.x;art.Height=entry.Size.y;art.EnsureGeometry();art.SetAppearance(entry.Texture,Color.white,0,Color.white);return art;
        }
        public bool BreakAccessories(Vector3 direction)
        {
            if(!ArenaWorld.IsAuthoritative)return false;var value=_loadout;bool changed=false;
            for(int i=0;i<4;i++){byte raw=value.Get((ECosmeticSlot)i);if(CosmeticLoadout.Id(raw)==0||CosmeticLoadout.Damage(raw)!=0)continue;var entry=WardrobeAccessoryCatalog.Current.Find((ECosmeticSlot)i,CosmeticLoadout.Id(raw));if(entry==null)continue;value.Set((ECosmeticSlot)i,(byte)(raw|((entry.BreakMode==1?2:1)<<6)));changed=true;}
            if(!changed)return false;TickPresentation(0);ApplyLoadout(value,true,direction);
            EventBus.Instance.Publish(new CosmeticAppearanceEvent{EntityId=_owner.EntityId,Loadout=_loadout,Direction=direction,PlayBreak=true});
            return true;
        }
        private void LaunchGhost(int i,Vector3 direction)
        {
            _origins[i]=_mounts[i].position;_rotations[i]=_mounts[i].rotation;
            Vector3 side=_paper?_paper.PoseRoot.right:transform.right;direction=Vector3.ProjectOnPlane(direction,Vector3.up);
            _velocities[i]=direction.normalized*1.3f+side*((i%2==0?-1:1)*1.5f)+Vector3.up*(2.7f+i*.2f);_flight[i]=0;
            _ghosts[i].SetPositionAndRotation(_origins[i],_rotations[i]);_ghosts[i].localScale=Vector3.one*_owner.VisualRig.TotalVisualScale;_ghosts[i].gameObject.SetActive(true);
        }
        private void LateUpdate()=>TickPresentation(Time.deltaTime);
        internal void TickPresentation(float dt)
        {
            if(!_root)return;if(!_paper)_paper=_owner.GetComponentInChildren<PaperBillboardVisual>();bool rolling=_paper&&_paper.IsPandaRollVisual;
            bool paperActive=_paper&&_paper.isActiveAndEnabled&&!_paper.Uses3DModel;
            bool catRest=paperActive&&_paper.IsCatRestBallVisible;
            var layered=paperActive?_paper.LayeredRig:null;bool hasRig=layered&&layered.IsActive&&!catRest;
            var pose=catRest?_paper.CatRestVisual.Standee.transform:paperActive?_paper.PoseRoot:_owner.VisualRig.VisualRoot;
            var head=hasRig?layered.Head:pose;var belly=hasRig?layered.Belly:pose;
            float height=catRest?_paper.CatRestVisual.Height:paperActive?_paper.Height:Mathf.Max(.2f,pose.InverseTransformPoint(_owner.VisualRig.HeadTopPosition).y);
            float headHeight=hasRig?layered.PartRenderer(0).Height:height;
            float bodyHeight=hasRig?layered.PartRenderer(1).Height:height;
            var top=_owner.VisualRig.HeadAttachMount;
            for(int i=0;i<4;i++)
            {
                if(!_mounts[i])continue;byte raw=_loadout.Get((ECosmeticSlot)i),damage=CosmeticLoadout.Damage(raw);bool visible=CosmeticLoadout.Id(raw)>0&&damage!=2&&!rolling;
                if(_mounts[i].gameObject.activeSelf!=visible)_mounts[i].gameObject.SetActive(visible);
                var entry=_entries[i];if(entry==null)continue;Transform parent=i==0?top:i==1?head:belly;
                if(_mounts[i].parent!=parent)_mounts[i].SetParent(parent,false);
                float factor=height/1.7f;
                _mounts[i].localPosition=SlotPosition(i,headHeight,bodyHeight,hasRig,factor)+new Vector3(entry.Offset.x,entry.Offset.y,0)*factor;
                if(catRest&&(i==1||i==2)){var uv=layered&&layered.Parts?layered.Parts.RestHeadAttachUV:new Vector2(.36f,.70f);_mounts[i].localPosition+=new Vector3((uv.x-.5f)*_paper.CatRestVisual.Width,(i==1?uv.y-.16f:.28f)*height-_mounts[i].localPosition.y,0);}
                _mounts[i].localRotation=Quaternion.Euler(0,0,damage==1?entry.CrookedAngle:0);
                _mounts[i].localScale=Vector3.one*factor;
                if(_ghosts[i].gameObject.activeSelf)
                {
                    float age=_flight[i]+=Mathf.Max(0,dt);if(age>=.85f){_ghosts[i].gameObject.SetActive(false);continue;}
                    _ghosts[i].position=_origins[i]+_velocities[i]*age+Vector3.down*(4.5f*age*age);
                    _ghosts[i].rotation=_rotations[i]*Quaternion.Euler(age*160,age*220,age*310);
                    var tint=Color.white;tint.a=Mathf.Clamp01((.85f-age)/.25f);_ghostArt[i].SetAppearance(_art[i].CurrentTexture,tint,0,Color.white);
                }
            }
        }
        private static Vector3 SlotPosition(int i,float head,float belly,bool layered,float factor)=>i switch
        {0=>new Vector3(0,.012f,-.03f),1=>new Vector3(0,head*(layered?.48f:.72f),-.04f),2=>new Vector3(0,belly*(layered?.78f:.49f),-.04f),_=>new Vector3(-.24f*factor,belly*.32f,.035f)};
        public Transform SlotMount(ECosmeticSlot slot)=>_mounts[(int)slot];
        internal void DetachAttachments(){if(!_root)return;for(int i=0;i<4;i++)if(_mounts[i])_mounts[i].SetParent(_root,true);}
        public static Transform CreateFrozenLoadout(Transform pose,CosmeticLoadout loadout,LayeredPaperPartSet parts,Vector2 factor,float width,float height,Material material,Mesh mesh)
        {
            var root=new GameObject("FrozenWardrobe").transform;root.SetParent(pose,false);var head=pose.Find("Head");var belly=pose.Find("Belly");var top=AnimalVisualRig.EnsureFrozenHeadMount(pose,parts,factor,height);
            for(int i=0;i<4;i++)
            {
                byte raw=loadout.Get((ECosmeticSlot)i),id=CosmeticLoadout.Id(raw),damage=CosmeticLoadout.Damage(raw);var entry=WardrobeAccessoryCatalog.Current.Find((ECosmeticSlot)i,id);if(entry==null)continue;
                var node=new GameObject(damage==2?"PodiumFallenAccessory_"+(ECosmeticSlot)i:i==0?"PodiumHat_"+id:"PodiumAccessory_"+(ECosmeticSlot)i).transform;node.SetParent(damage==2?pose:i==0?top:i==1&&head?head:i>=2&&belly?belly:pose,false);
                float h=head&&parts?parts.Head.Size.y*factor.y:height,b=belly&&parts?parts.Belly.Size.y*factor.y:height,f=height/1.7f;
                node.localPosition=SlotPosition(i,h,b,head&&belly,f)+new Vector3(entry.Offset.x,entry.Offset.y,0)*f;node.localScale=Vector3.one*f;node.localRotation=Quaternion.Euler(0,0,damage==1?entry.CrookedAngle:0);
                if(damage==2){node.localPosition=new Vector3((i%2==0?1:-1)*width*.43f,.025f,-.10f);node.localRotation=Quaternion.Euler(72,0,-27+i*9);node.localScale*=.8f;}
                var art=MakeArt(node,entry,null);art.PaperMaterial=material;art.QuadMesh=mesh;art.EnsureGeometry();art.SetAppearance(damage>0&&entry.BrokenTexture?entry.BrokenTexture:entry.Texture,Color.white,0,Color.white);
            }
            return root;
        }
        private void OnDestroy(){for(int i=0;i<4;i++)if(_mounts[i])Destroy(_mounts[i].gameObject);}
        public static Transform CreateFrozen(Transform parent,byte id)
        {
            var root=new GameObject("PodiumHat_"+id).transform;root.SetParent(parent,false);
            Color gold=new Color(1,.76f,.13f),black=new Color(.07f,.07f,.1f),pink=new Color(1,.2f,.55f);
            if(id==1)
            {
                if(!_crown){_crown=new Mesh{name="CardboardCrown"};_crown.vertices=new[]{new Vector3(-.31f,0,0),new Vector3(.31f,0,0),new Vector3(-.31f,.25f,0),new Vector3(-.15f,.12f,0),new Vector3(0,.30f,0),new Vector3(.15f,.12f,0),new Vector3(.31f,.25f,0)};_crown.triangles=new[]{0,2,3,0,3,1,3,4,5,3,5,1,1,5,6,3,2,0,1,3,0,5,4,3,1,5,3,6,5,1};_crown.RecalculateNormals();_crown.RecalculateBounds();}
                ComedyPropGeometry.MeshNode("PaperGoldCrown",root,_crown,ChaosPropGeometry.Flat(gold));var ink=ArenaVisuals.Line("CrownInk",root,Color.black,.027f);ink.useWorldSpace=false;ink.positionCount=8;ink.SetPosition(0,new Vector3(-.31f,0,0));ink.SetPosition(1,new Vector3(.31f,0,0));ink.SetPosition(2,new Vector3(.31f,.25f,0));ink.SetPosition(3,new Vector3(.15f,.12f,0));ink.SetPosition(4,new Vector3(0,.30f,0));ink.SetPosition(5,new Vector3(-.15f,.12f,0));ink.SetPosition(6,new Vector3(-.31f,.25f,0));ink.SetPosition(7,new Vector3(-.31f,0,0));
                for(int j=-1;j<=1;j++)ChaosPropGeometry.Ellipsoid("CrownJewel",root,new Vector3(j*.18f,.07f,-.025f),Vector3.one*.06f,j==0?Color.red:Color.cyan);
            }
            else if(id==2)
            {ArenaVisuals.Primitive("MortarBoard",PrimitiveType.Cube,root,new Vector3(0,.08f,0),new Vector3(.62f,.045f,.45f),black).GetComponent<Renderer>().sharedMaterial=ChaosPropGeometry.Flat(black);ChaosPropGeometry.Ellipsoid("CapBase",root,new Vector3(0,.01f,0),new Vector3(.35f,.16f,.30f),black);var cord=ArenaVisuals.Line("GoldTassel",root,gold,.018f);cord.useWorldSpace=false;cord.positionCount=3;cord.SetPosition(0,new Vector3(0,.12f,0));cord.SetPosition(1,new Vector3(.30f,.12f,0));cord.SetPosition(2,new Vector3(.32f,-.08f,0));}
            else if(id==3)
            {var left=ChaosPropGeometry.Ellipsoid("BowLeft",root,new Vector3(-.15f,.10f,0),new Vector3(.32f,.27f,.12f),pink);left.localRotation=Quaternion.Euler(0,0,-20);var right=ChaosPropGeometry.Ellipsoid("BowRight",root,new Vector3(.15f,.1f,0),new Vector3(.32f,.27f,.12f),pink);right.localRotation=Quaternion.Euler(0,0,20);ChaosPropGeometry.Ellipsoid("BowKnot",root,new Vector3(0,.09f,-.03f),Vector3.one*.14f,new Color(.9f,.08f,.3f));}
            else if(id==4)
            {ChaosPropGeometry.Ellipsoid("SaltedFish",root,new Vector3(0,.09f,0),new Vector3(.55f,.19f,.12f),new Color(.6f,.76f,.78f));var tail=ChaosPropGeometry.Ellipsoid("FishTail",root,new Vector3(-.29f,.10f,0),new Vector3(.20f,.28f,.08f),new Color(.3f,.5f,.55f));tail.localRotation=Quaternion.Euler(0,0,20);ChaosPropGeometry.Ellipsoid("FishEye",root,new Vector3(.16f,.12f,-.07f),Vector3.one*.065f,Color.black);}
            return root;
        }
        internal static Vector3 FrozenHeadTop(Transform pose,LayeredPaperPartSet parts,Vector2 factor,float fallbackHeight)
        {
            var head=pose.Find("Head");if(!head||!parts)return pose.TransformPoint(Vector3.up*fallbackHeight*.94f);
            var size=Vector2.Scale(parts.Head.Size,factor);var center=head.TransformPoint(Vector3.up*size.y*.46f);float top=float.NegativeInfinity;
            for(int i=0;i<4;i++)top=Mathf.Max(top,head.TransformPoint(new Vector3(((i&1)==0?-1:1)*size.x*.44f,size.y*((i&2)==0?.1f:parts.HeadCrownY),0)).y);
            return new Vector3(center.x,top,center.z);
        }
    }
}
