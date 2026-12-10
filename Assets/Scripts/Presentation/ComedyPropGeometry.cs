using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ArenaAnimals.Core;
using ArenaAnimals.Config;
namespace ArenaAnimals.Presentation
{
    // Shared immutable meshes/materials. Only transforms and property blocks change while playing.
    public static class ComedyPropGeometry
    {
        private static Mesh _durian,_shell,_halfRind,_beetle,_chairCube,_brokenSeat;private static Material _ink;private static Material[] _beetleMaterials,_beetleInk;
        public static Mesh UnitSphere{get{if(!_shell){var temporary=GameObject.CreatePrimitive(PrimitiveType.Sphere);temporary.SetActive(false);_shell=temporary.GetComponent<MeshFilter>().sharedMesh;if(Application.isPlaying)Object.Destroy(temporary);else Object.DestroyImmediate(temporary);}return _shell;}}
        private static Material Ink{get{if(!_ink)_ink=Resources.Load<Material>("ComedyOutline");return _ink;}}
        public static Material OutlineMaterial;
        private static Mesh DurianMesh
        {
            get
            {
                if(_durian)return _durian;
                var vertices=new List<Vector3>(3000);var triangles=new List<int>(6000);
                const int rings=14,segments=24;
                for(int y=0;y<=rings;y++)for(int x=0;x<=segments;x++){float p=y*Mathf.PI/rings,a=x*Mathf.PI*2/segments;vertices.Add(new Vector3(Mathf.Sin(p)*Mathf.Cos(a)*.65f,Mathf.Cos(p)*.79f,Mathf.Sin(p)*Mathf.Sin(a)*.58f));}
                for(int y=0;y<rings;y++)for(int x=0;x<segments;x++){int k=y*(segments+1)+x;triangles.AddRange(new[]{k,k+1,k+segments+1,k+1,k+segments+2,k+segments+1});}
                for(int y=1;y<10;y++)for(int x=0;x<18;x++)
                {
                    float p=y*Mathf.PI/10,a=(x+(y%2)*.5f)*Mathf.PI*2/18;var n=new Vector3(Mathf.Sin(p)*Mathf.Cos(a),Mathf.Cos(p),Mathf.Sin(p)*Mathf.Sin(a));
                    var centre=Vector3.Scale(n,new Vector3(.65f,.79f,.58f));var axis=Vector3.Cross(n,Mathf.Abs(n.y)>.9f?Vector3.right:Vector3.up).normalized;var side=Vector3.Cross(n,axis);
                    int start=vertices.Count;vertices.Add(centre+n*(.14f+.035f*Mathf.Sin(x*5+y)));
                    for(int i=0;i<5;i++){float t=i*Mathf.PI*2/5;vertices.Add(centre+(axis*Mathf.Cos(t)+side*Mathf.Sin(t))*.075f);}
                    for(int i=0;i<5;i++){triangles.Add(start);triangles.Add(start+1+i);triangles.Add(start+1+(i+1)%5);}
                }
                _durian=new Mesh{name="SharedSpikyDurian_162Spikes"};_durian.SetVertices(vertices);_durian.SetTriangles(triangles,0);_durian.RecalculateNormals();_durian.RecalculateBounds();return _durian;
            }
        }
        public static Transform MakeDurian(Transform parent)
        {
            var root=new GameObject("Durian3DVisual").transform;root.SetParent(parent,false);
            var custom=Resources.Load<GameObject>("CustomDurianPrefab");
            if(custom)
            {
                var model=Object.Instantiate(custom,root);foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
                foreach(var b in model.GetComponentsInChildren<Rigidbody>(true)){b.isKinematic=true;b.useGravity=false;b.detectCollisions=false;}
            }
            else
            {
                var fill=MeshNode("SaturatedSpikedFruit",root,DurianMesh,ArenaVisuals.Material(new Color(.77f,.85f,.06f)));fill.localScale=Vector3.one;
                if(!_ink){_ink=OutlineMaterial?OutlineMaterial:Resources.Load<Material>("ComedyOutline");}
                MeshNode("ThickBlackInvertedHull",root,DurianMesh,_ink).localScale=Vector3.one*1.055f;
                Cube(root,"Stem",new Vector3(0,.85f,0),new Vector3(.11f,.3f,.11f),new Color(.28f,.17f,.045f));
            }
            root.localScale=Vector3.one*DurianComedyTuning.Current.DurianVisualScale;return root;
        }
        public static Transform MeshNode(string name,Transform parent,Mesh mesh,Material material)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;return go.transform;}
        public static Transform Cube(Transform parent,string name,Vector3 position,Vector3 size,Color color)
        {return ArenaVisuals.Primitive(name,PrimitiveType.Cube,parent,position,size,color).transform;}
        public static Transform MakeBrokenChair(Transform parent)
        {
            var root=new GameObject("BrokenChairFrame_VisualOnly").transform;root.SetParent(parent,false);
            MeshNode("JaggedOrangeWoodCollar",root,BrokenSeatMesh,ArenaVisuals.Material(new Color(.95f,.43f,.08f)));
            MeshNode("BrokenWoodInk",root,BrokenSeatMesh,Ink).localScale=new Vector3(1.035f,1.15f,1.035f);
            // The inner contour itself has wooden teeth. No intact legs or backrest remain on the victim.
            return root;
        }
        // The live actor and frozen podium use exactly the same neck fit and wobble.
        internal static Vector3 BrokenChairNeckPosition(Transform layeredHead,Transform pose,float height)
            =>layeredHead?layeredHead.position+Vector3.up*.04f:pose.TransformPoint(Vector3.up*height*.56f);
        internal static void FitBrokenChair(Transform frame,Vector3 neck,Quaternion facing,float horizontalScale,float verticalScale,float clock,float shake=0)
        {
            frame.position=neck;
            frame.rotation=facing*Quaternion.Euler(14,0,6+Mathf.Sin(clock*9)*4+Mathf.Sin(clock*48)*shake*20);
            frame.localScale=new Vector3(horizontalScale*1.06f,Mathf.Max(.26f*horizontalScale,verticalScale)*1.06f,horizontalScale*1.06f);
        }
        private static Mesh ChairCube
        {
            get{if(!_chairCube){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.SetActive(false);_chairCube=go.GetComponent<MeshFilter>().sharedMesh;go.GetComponent<Collider>().enabled=false;if(Application.isPlaying)Object.Destroy(go);else Object.DestroyImmediate(go);}return _chairCube;}
        }
        private static Transform ChairBox(Transform parent,string name,Vector3 position,Vector3 scale,Color colour)
        {
            var box=MeshNode(name,parent,ChairCube,ArenaVisuals.Material(colour));box.localPosition=position;box.localScale=scale;
            MeshNode(name+"Ink",box,ChairCube,Ink).localScale=Vector3.one*1.055f;return box;
        }
        private static void ChairBeam(Transform parent,string name,Vector3 from,Vector3 to,float width,Color colour)
        {var offset=to-from;var beam=ChairBox(parent,name,(from+to)*.5f,new Vector3(width,offset.magnitude,width),colour);beam.localRotation=Quaternion.FromToRotation(Vector3.up,offset);}
        public static Transform MakeFoldingChair(Transform parent,bool folded,Vector2 size)
        {
            var root=new GameObject(folded?"ChairFoldedBoard":"ChairStandingOpen").transform;root.SetParent(parent,false);
            var wood=new Color(.95f,.43f,.08f);var edge=new Color(.67f,.27f,.055f);var metal=new Color(.31f,.36f,.43f);float w=size.x,h=size.y;
            if(folded)
            {
                ChairBox(root,"FoldedOrangeSeat",new Vector3(0,h*.50f,0),new Vector3(w*.84f,h*.48f,.09f),wood);
                ChairBox(root,"FoldedOrangeBackrest",new Vector3(0,h*.88f,0),new Vector3(w*.84f,h*.18f,.09f),wood);
                for(int i=0;i<4;i++){float x=(i%2==0?-1:1)*w*.34f,z=i<2?-.055f:.055f;ChairBeam(root,"CollapsedMetalLeg_"+i,new Vector3(x,h*.04f,z),new Vector3(x,h*.96f,z),.045f,metal);}
                ChairBox(root,"FoldedBottomRail",new Vector3(0,h*.08f,0),new Vector3(w*.72f,.045f,.06f),metal);
            }
            else
            {
                ChairBox(root,"OpenOrangeSeat",new Vector3(0,h*.45f,0),new Vector3(w*.84f,h*.065f,w*.57f),wood);
                ChairBox(root,"SeatWoodEdge",new Vector3(0,h*.42f,0),new Vector3(w*.85f,h*.025f,w*.58f),edge);
                ChairBox(root,"OpenOrangeBackrest",new Vector3(0,h*.85f,w*.26f),new Vector3(w*.84f,h*.19f,.09f),wood);
                for(int i=0;i<4;i++){float sx=i%2==0?-1:1,sz=i<2?-1:1;ChairBeam(root,"OpenMetalLeg_"+i,new Vector3(sx*w*.44f,.025f,sz*w*.34f),new Vector3(sx*w*.34f,h*.45f,sz*w*.20f),.055f,metal);}
                for(int side=-1;side<=1;side+=2){ChairBeam(root,"BackrestUpright",new Vector3(side*w*.34f,h*.44f,w*.22f),new Vector3(side*w*.34f,h*.95f,w*.27f),.05f,metal);ChairBeam(root,"SideBrace",new Vector3(side*w*.39f,h*.18f,-w*.28f),new Vector3(side*w*.39f,h*.18f,w*.28f),.045f,metal);}
            }
            return root;
        }
        public static Transform MakeBrokenChairRod(Transform parent,int index)
        {return ChairBox(parent,"SnappedMetalRod_"+index,Vector3.zero,new Vector3(.055f,.25f,.055f),new Color(.31f,.36f,.43f));}
        private static Mesh BrokenSeatMesh
        {
            get
            {
                if(_brokenSeat)return _brokenSeat;const int n=16;var vertices=new Vector3[n*4];var triangles=new int[n*24];int next=0;
                for(int i=0;i<n;i++){float angle=i*Mathf.PI*2/n,cs=Mathf.Cos(angle),sn=Mathf.Sin(angle);float outer=1+.045f*Mathf.Sin(i*2.7f),inner=1+(i%2==0?.13f:-.08f),square=1/Mathf.Max(Mathf.Abs(cs),Mathf.Abs(sn));var edge=new Vector3(cs*.68f*outer*square,0,sn*.48f*outer*square);var hole=new Vector3(cs*.36f*inner,0,sn*.24f*inner);vertices[i]=edge+Vector3.up*.075f;vertices[n+i]=hole+Vector3.up*.075f;vertices[n*2+i]=edge-Vector3.up*.075f;vertices[n*3+i]=hole-Vector3.up*.075f;}
                void Quad(int a,int b,int c,int d){triangles[next++]=a;triangles[next++]=b;triangles[next++]=c;triangles[next++]=a;triangles[next++]=c;triangles[next++]=d;}
                for(int i=0;i<n;i++){int j=(i+1)%n;Quad(i,n+i,n+j,j);Quad(n*2+i,n*2+j,n*3+j,n*3+i);Quad(i,j,n*2+j,n*2+i);Quad(n+i,n*3+i,n*3+j,n+j);}
                _brokenSeat=new Mesh{name="SharedJaggedWoodBoardWithOpenHole"};_brokenSeat.vertices=vertices;_brokenSeat.triangles=triangles;_brokenSeat.RecalculateNormals();_brokenSeat.RecalculateBounds();return _brokenSeat;
            }
        }
        public static Transform MakeCartoonBump(Transform parent)
        {
            var root=new GameObject("CartoonBump_VisualOnly").transform;root.SetParent(parent,false);
            var bump=MeshNode("RosySwelling",root,UnitSphere,ArenaVisuals.Material(new Color(1,.24f,.3f)));bump.localPosition=Vector3.up*.13f;bump.localScale=new Vector3(.21f,.26f,.20f);
            var rim=MeshNode("RosySwellingInk",bump,UnitSphere,Ink);rim.localScale=Vector3.one*1.08f;
            var highlight=MeshNode("SoftPinkHighlight",root,UnitSphere,ArenaVisuals.Material(new Color(1,.58f,.52f)));highlight.localPosition=new Vector3(-.042f,.195f,-.079f);highlight.localScale=new Vector3(.075f,.085f,.02f);
            var resources=Resources.Load<PaperComedyResources>("PaperComedyResources");
            for(int i=0;i<3;i++){var star=new GameObject("BumpStar_"+i).AddComponent<PaperStandeeRenderer>();star.transform.SetParent(root,false);star.PaperMaterial=resources.PaperMaterial;star.QuadMesh=resources.QuadMesh;star.Texture=resources.StarTexture;star.Width=star.Height=.13f;star.EnsureGeometry();star.Renderer.shadowCastingMode=ShadowCastingMode.Off;star.SetAppearance(star.Texture,Color.white,0,Color.white);}
            return root;
        }
        // Shared by live actors, late client snapshots and preserved podium cosmetics.
        // The sphere's bottom is at the root, so growth stays attached to the scalp.
        internal static Vector3 BumpScale(float elapsed,float totalDuration,bool fullyGrown=false)
        {
            float grow=Mathf.Clamp01(elapsed/.48f);
            float spring=Mathf.SmoothStep(0,1,grow)+Mathf.Sin(grow*Mathf.PI*3)*grow*(1-grow)*.22f;
            var scale=fullyGrown?Vector3.one:Vector3.LerpUnclamped(new Vector3(.35f,.05f,.35f),Vector3.one,spring);
            if(fullyGrown||elapsed>=.48f)scale*=1+Mathf.Sin((elapsed-.48f)*13)*.06f;
            float fade=Mathf.SmoothStep(0,1,Mathf.Clamp01((totalDuration-elapsed)/.20f));
            return scale*fade;
        }
        internal static void PoseBumpStar(Transform star,int index,float clock,float elapsed,bool fullyGrown=false)
        {
            if(!star)return;
            float pop=fullyGrown?1:Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-.15f)/.10f));
            float angle=clock*4.2f+index*(Mathf.PI*2/3),sin=Mathf.Sin(angle);
            // A 26-degree tilted ellipse, with fixed angular speed and 120-degree spacing.
            star.localPosition=new Vector3(Mathf.Cos(angle)*.25f,.26f+sin*.066f,sin*.135f);
            star.localRotation=Quaternion.Euler(0,0,Mathf.Sin(angle)*18);
            star.localScale=Vector3.one*pop;
        }
        public static Transform MakeHeadHugPaws(Transform parent,int animalConfigId)
        {
            var root=new GameObject("HeadHugPaws_VisualOnly").transform;root.SetParent(parent,false);
            Color pawColor=animalConfigId switch
            {
                1001=>new Color(.16f,.17f,.2f),   // 熊猫黑爪
                1002=>new Color(.24f,.45f,.22f),  // 屎壳郎绿爪
                1003=>new Color(.48f,.56f,.82f),  // 鼠鼠灰蓝爪
                1004=>new Color(.88f,.52f,.18f),  // 哈基米橘猫爪
                1005=>new Color(.94f,.95f,.98f),  // 海鸥白翅爪
                _=>new Color(.9f,.75f,.55f)
            };
            var mat=ArenaVisuals.Material(pawColor);
            for(int side=-1;side<=1;side+=2)
            {
                var pivot=new GameObject(side<0?"HugPawLeft":"HugPawRight").transform;pivot.SetParent(root,false);
                pivot.localPosition=new Vector3(side*.46f,-.16f,-.05f);
                pivot.localRotation=Quaternion.Euler(0,0,side*26f);
                var arm=MeshNode("Arm",pivot,UnitSphere,mat);arm.localPosition=new Vector3(-side*.04f,.06f,0);arm.localScale=new Vector3(.16f,.36f,.14f);
                MeshNode("ArmInk",arm,UnitSphere,Ink).localScale=Vector3.one*1.12f;
                var hand=MeshNode("Paw",pivot,UnitSphere,mat);hand.localPosition=new Vector3(-side*.14f,.24f,-.02f);hand.localScale=new Vector3(.24f,.2f,.18f);
                MeshNode("PawInk",hand,UnitSphere,Ink).localScale=Vector3.one*1.12f;
            }
            return root;
        }
        public static Transform MakeCarryHoldPaws(Transform parent,int animalConfigId)
        {
            var root=new GameObject("CarryHoldPaws").transform;root.SetParent(parent,false);
            Color color=animalConfigId switch
            {
                1001=>new Color(.16f,.17f,.2f),1002=>new Color(.24f,.45f,.22f),
                1003=>new Color(.48f,.56f,.82f),1004=>new Color(.88f,.52f,.18f),
                1005=>new Color(.94f,.95f,.98f),_=>new Color(.9f,.75f,.55f)
            };
            var material=ArenaVisuals.Material(color);
            for(int side=-1;side<=1;side+=2)
            {
                var paw=new GameObject(side<0?"CarryPawLeft":"CarryPawRight").transform;paw.SetParent(root,false);
                var palm=MeshNode("RoundedPalm",paw,UnitSphere,material);palm.localScale=new Vector3(.24f,.2f,.22f);
                MeshNode("PalmInk",palm,UnitSphere,Ink).localScale=Vector3.one*1.12f;
                for(int toe=0;toe<3;toe++)
                {
                    var tip=MeshNode("RoundedFinger",paw,UnitSphere,material);tip.localPosition=new Vector3((toe-1)*.061f,.065f,-.065f);tip.localScale=new Vector3(.073f,.09f,.09f);
                    MeshNode("FingerInk",tip,UnitSphere,Ink).localScale=Vector3.one*1.1f;
                }
            }
            return root;
        }
        public static Transform MakeForeheadBandage(Transform parent)
        {
            var root=new GameObject("ForeheadCrossBandage_VisualOnly").transform;root.SetParent(parent,false);
            var mat=ArenaVisuals.Material(new Color(1,.73f,.45f));
            for(int i=0;i<2;i++){var strip=MeshNode("SoftPlaster",root,UnitSphere,mat);strip.localScale=new Vector3(.26f,.09f,.035f);strip.localRotation=Quaternion.Euler(0,0,i*90);MeshNode("PlasterInk",strip,UnitSphere,Ink).localScale=Vector3.one*1.09f;}
            var centre=MeshNode("CentrePad",root,UnitSphere,ArenaVisuals.Material(new Color(1,.9f,.7f)));centre.localPosition=Vector3.back*.025f;centre.localScale=new Vector3(.085f,.085f,.02f);return root;
        }
        private static void RoundedPiece(List<Vector3> vertices,List<int> triangles,Vector3 centre,Vector3 radii,bool deform)
        {
            const int rings=10,segments=16;int start=vertices.Count;
            for(int y=0;y<=rings;y++)for(int x=0;x<=segments;x++){float p=y*Mathf.PI/rings,a=x*Mathf.PI*2/segments;var n=new Vector3(Mathf.Sin(p)*Mathf.Cos(a),Mathf.Cos(p),Mathf.Sin(p)*Mathf.Sin(a));float r=deform?1+Mathf.Sin(a*5+p)*Mathf.Sin(p*4)*.06f:1;vertices.Add(centre+Vector3.Scale(n,radii)*r);}
            for(int y=0;y<rings;y++)for(int x=0;x<segments;x++){int k=start+y*(segments+1)+x;triangles.Add(k);triangles.Add(k+1);triangles.Add(k+segments+1);triangles.Add(k+1);triangles.Add(k+segments+2);triangles.Add(k+segments+1);}
        }
        public static Transform MakeBeetleBallVisual(Transform parent)
        {
            var root=new GameObject("BeetleBall3DVisual").transform;root.SetParent(parent,false);var custom=Resources.Load<GameObject>("CustomBeetleBallPrefab");
            if(custom){var model=Object.Instantiate(custom,root);foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;foreach(var b in model.GetComponentsInChildren<Rigidbody>(true)){b.isKinematic=true;b.useGravity=false;b.detectCollisions=false;}}
            else
            {
                if(!_beetle)
                {
                    var vertices=new List<Vector3>();var groups=new[]{new List<int>(),new List<int>(),new List<int>()};RoundedPiece(vertices,groups[0],Vector3.zero,Vector3.one*.49f,true);
                    for(int i=0;i<8;i++){float y=-.7f+i*.2f,a=i*2.4f;var n=new Vector3(Mathf.Cos(a)*Mathf.Sqrt(1-y*y),y,Mathf.Sin(a)*Mathf.Sqrt(1-y*y));RoundedPiece(vertices,groups[1+i%2],n*.455f,new Vector3(.12f+(i%3)*.012f,.105f,.14f),true);}
                    _beetle=new Mesh{name="SharedLumpyCaramelBall_8MudClods"};_beetle.SetVertices(vertices);_beetle.subMeshCount=3;for(int i=0;i<3;i++)_beetle.SetTriangles(groups[i],i);_beetle.RecalculateNormals();_beetle.RecalculateBounds();
                    _beetleMaterials=new[]{ArenaVisuals.Material(new Color(.39f,.21f,.075f)),ArenaVisuals.Material(new Color(.55f,.32f,.12f)),ArenaVisuals.Material(new Color(.25f,.115f,.035f))};_beetleInk=new[]{Ink,Ink,Ink};
                }
                var skin=MeshNode("CaramelMudAndClods",root,_beetle,_beetleMaterials[0]);skin.GetComponent<MeshRenderer>().sharedMaterials=_beetleMaterials;
                var hull=MeshNode("BlackInvertedHull",root,_beetle,Ink);hull.GetComponent<MeshRenderer>().sharedMaterials=_beetleInk;hull.localScale=Vector3.one*1.055f;
                for(int i=0;i<3;i++){var straw=Cube(root,"EmbeddedDryStraw",new Vector3(-.2f+i*.18f,.37f,-.15f+i*.1f),new Vector3(.035f,.38f,.025f),new Color(.87f,.7f,.31f));straw.localRotation=Quaternion.Euler(15+i*18,0,35+i*42);}
                var leaf=MeshNode("TinyGreenLeaf",root,UnitSphere,ArenaVisuals.Material(new Color(.27f,.5f,.12f)));leaf.localPosition=new Vector3(.22f,.37f,-.17f);leaf.localScale=new Vector3(.27f,.035f,.12f);leaf.localRotation=Quaternion.Euler(0,25,18);
            }
            return root;
        }
        public static void MakeBurstRemains(Transform parent)
        {
            if(!_shell){var fruit=GameObject.CreatePrimitive(PrimitiveType.Sphere);fruit.SetActive(false);_shell=fruit.GetComponent<MeshFilter>().sharedMesh;Object.Destroy(fruit);}
            if(!_halfRind)
            {
                var source=DurianMesh.vertices;var sourceTriangles=DurianMesh.triangles;var vertices=new List<Vector3>();var triangles=new List<int>();
                for(int i=0;i<sourceTriangles.Length;i+=3){var a=source[sourceTriangles[i]];var b=source[sourceTriangles[i+1]];var c=source[sourceTriangles[i+2]];if((a.y+b.y+c.y)/3>.001f)continue;int start=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);}
                _halfRind=new Mesh{name="SharedOpenSpikedHalfRind"};_halfRind.SetVertices(vertices);_halfRind.SetTriangles(triangles,0);_halfRind.RecalculateNormals();_halfRind.RecalculateBounds();
            }
            var green=ArenaVisuals.Material(new Color(.58f,.69f,.055f));var yellow=ArenaVisuals.Material(new Color(1,.74f,.12f));
            for(int i=0;i<2;i++){var half=MeshNode("SplitRind",parent,_halfRind,green);half.localPosition=new Vector3(i==0?-.65f:.65f,.52f,0);half.localScale=new Vector3(.82f,.65f,.9f);half.localRotation=Quaternion.Euler(i==0?-14:18,i*35,i==0?-18:18);var flesh=MeshNode("GoldenFruitFlesh",half,_shell,yellow);flesh.localPosition=Vector3.up*.015f;flesh.localScale=new Vector3(1.2f,.14f,1.05f);}
            for(int i=0;i<5;i++){var flesh=MeshNode("GroundPulp",parent,_shell,yellow);flesh.localPosition=new Vector3(Mathf.Sin(i*2.4f)*.65f,.025f,Mathf.Cos(i*2.4f)*.6f);flesh.localScale=new Vector3(.45f,.05f,.32f);}
        }
    }
}
