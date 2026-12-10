using System.Collections.Generic;
using UnityEngine;
namespace ArenaAnimals.Presentation
{
    public static class ChaosPropGeometry
    {
        private static readonly Dictionary<Color,Material> Materials=new();
        public static Material Flat(Color color){if(!Materials.TryGetValue(color,out var m)){m=PandaRollGeometry.Flat(color);Materials.Add(color,m);}return m;}
        public static Transform Ellipsoid(string name,Transform parent,Vector3 pos,Vector3 scale,Color color)
        {
            var t=ComedyPropGeometry.MeshNode(name,parent,ComedyPropGeometry.UnitSphere,Flat(color)).transform;
            t.localPosition=pos;t.localScale=scale;
            var outline=ComedyPropGeometry.MeshNode("Ink",t,ComedyPropGeometry.UnitSphere,Resources.Load<Material>("ComedyOutline"));outline.transform.localScale=Vector3.one*1.075f;
            return t;
        }
        public static Transform MakeBalloon(Transform parent)
        {
            var root=new GameObject("MagneticBalloon_Cel").transform;root.SetParent(parent,false);
            Ellipsoid("RedBalloon",root,Vector3.up*.25f,new Vector3(.76f,.96f,.76f),new Color(1,.08f,.09f));
            Ellipsoid("WhiteGlint",root,new Vector3(-.17f,.49f,-.32f),new Vector3(.13f,.25f,.04f),Color.white);
            Ellipsoid("Knot",root,Vector3.down*.26f,new Vector3(.16f,.15f,.16f),new Color(.7f,.02f,.02f));
            var line=ArenaAnimals.Core.ArenaVisuals.Line("BalloonString",root,Color.white,.018f);line.useWorldSpace=false;line.positionCount=4;
            line.SetPosition(0,new Vector3(0,-.28f,0));line.SetPosition(1,new Vector3(.06f,-.44f,0));line.SetPosition(2,new Vector3(-.04f,-.58f,0));line.SetPosition(3,new Vector3(0,-.72f,0));
            return root;
        }
        public static Transform MakeHeadPlunger(Transform parent,string name="PlungerHead_VisualOnly")
        {
            var root=new GameObject(name).transform;root.SetParent(parent,false);
            Ellipsoid("CupRim_HeadContact",root,Vector3.up*.025f,new Vector3(.49f,.08f,.49f),new Color(.6f,.02f,.03f));
            Ellipsoid("RedRubberCup",root,Vector3.up*.10f,new Vector3(.43f,.22f,.43f),new Color(.88f,.04f,.06f));
            var pivot=new GameObject("HandleSpringPivot").transform;pivot.SetParent(root,false);pivot.localPosition=Vector3.up*.20f;
            Ellipsoid("WoodHandle",pivot,Vector3.up*.43f,new Vector3(.085f,.88f,.085f),new Color(.65f,.35f,.12f));return root;
        }
        public static Transform MakePlunger(Transform parent,string name="Plunger_Cel")
        {
            var root=new GameObject(name).transform;root.SetParent(parent,false);
            // The cup's open face is local -Z; the handle protrudes towards +Z.
            Ellipsoid("RedRubberCup",root,Vector3.zero,new Vector3(.43f,.43f,.24f),new Color(.88f,.04f,.06f));
            Ellipsoid("CupRim",root,Vector3.back*.075f,new Vector3(.49f,.49f,.10f),new Color(.6f,.02f,.03f));
            Ellipsoid("WoodHandle",root,Vector3.forward*.47f,new Vector3(.085f,.085f,.88f),new Color(.65f,.35f,.12f));
            return root;
        }
    }
}
