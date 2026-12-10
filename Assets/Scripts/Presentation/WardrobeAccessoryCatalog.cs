using System;
using UnityEngine;
using ArenaAnimals.Network;
namespace ArenaAnimals.Presentation
{
    [Serializable]public sealed class WardrobeAccessoryArt
    {
        public ECosmeticSlot Slot;[Range(1,63)]public byte Id=1;
        public Texture2D Texture,BrokenTexture;
        public Vector2 Size=new(.6f,.3f),Offset;
        [Tooltip("0 = crooked, 1 = fly away; encoded in the existing slot byte")]
        [Range(0,1)]public int BreakMode;
        public float CrookedAngle=-24;
    }
    [CreateAssetMenu(menuName="ArenaAnimals/Wardrobe Accessory Catalog")]
    public sealed class WardrobeAccessoryCatalog:ScriptableObject
    {
        public WardrobeAccessoryArt[] Entries=Array.Empty<WardrobeAccessoryArt>();
        private static WardrobeAccessoryCatalog _current;
        public static WardrobeAccessoryCatalog Current
        {
            get{if(!_current){_current=Resources.Load<WardrobeAccessoryCatalog>("WardrobeAccessoryCatalog");if(!_current)_current=CreateInstance<WardrobeAccessoryCatalog>();_current.EnsureDefaults();}return _current;}
        }
        public WardrobeAccessoryArt Find(ECosmeticSlot slot,byte id){for(int i=0;i<Entries.Length;i++)if(Entries[i]!=null&&Entries[i].Slot==slot&&Entries[i].Id==id)return Entries[i];return null;}
        public void EnsureDefaults()
        {
            if(Entries.Length==0){Entries=new WardrobeAccessoryArt[10];int at=0;for(int slot=0;slot<4;slot++)for(byte id=1;id<=(slot==0?4:2);id++)Entries[at++]=new WardrobeAccessoryArt{Slot=(ECosmeticSlot)slot,Id=id,Size=slot==0?new(.63f,.34f):slot==1?new(.68f,.22f):slot==2?new(.48f,.24f):new(.95f,.65f),BreakMode=slot==0||id==2?1:0};}
            foreach(var entry in Entries)if(entry!=null&&!entry.Texture)entry.Texture=MakeSticker(entry.Slot,entry.Id);
        }
        // Setup only: transparent cel stickers, immutable and shared by every animal/ghost/podium.
        private static Texture2D MakeSticker(ECosmeticSlot slot,byte id)
        {
            const int w=192,h=128;var pixels=new Color32[w*h];
            var ink=new Color32(18,16,22,255);var gold=new Color32(255,198,42,255);var white=new Color32(255,255,255,255);var pink=new Color32(244,91,157,255);var green=new Color32(118,188,172,255);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                float u=(x+.5f)/w,v=(y+.5f)/h;bool shape=false;Color32 color=gold;
                if(slot==ECosmeticSlot.HeadTopSlot)
                {
                    if(id==1){shape=v>.10f&&v<.46f+.40f*Mathf.Abs(Mathf.Sin(u*Mathf.PI*3))&&u>.08f&&u<.92f;color=gold;}
                    else if(id==2){shape=(v>.58f&&v<.77f&&u>.04f&&u<.96f)||(v>.1f&&v<.65f&&u>.23f&&u<.77f);color=ink;}
                    else if(id==3){shape=(Mathf.Pow((u-.27f)/.24f,2)+Mathf.Pow((v-.50f)/.36f,2)<1)||(Mathf.Pow((u-.73f)/.24f,2)+Mathf.Pow((v-.50f)/.36f,2)<1)||Mathf.Abs(u-.5f)<.08f&&v>.27f&&v<.73f;color=pink;}
                    else{shape=Mathf.Pow((u-.54f)/.38f,2)+Mathf.Pow((v-.5f)/.26f,2)<1||(u>.03f&&u<.28f&&Mathf.Abs(v-.5f)<(.28f-u)*1.4f);color=green;if(u>.76f&&u<.81f&&v>.51f&&v<.61f)color=ink;}
                }
                else if(slot==ECosmeticSlot.FaceEyeSlot)
                {shape=((u>.05f&&u<.45f)||(u>.55f&&u<.95f))&&v>.2f&&v<.83f||u>.4f&&u<.6f&&v>.54f&&v<.69f;color=ink;if(v>.6f&&v<.72f&&((u>.13f&&u<.23f)||(u>.63f&&u<.73f)))color=white;}
                else if(slot==ECosmeticSlot.NeckCollarSlot)
                {shape=id==1?Mathf.Abs(v-.5f)<.12f+.4f*Mathf.Abs(u-.5f)&&u>.05f&&u<.95f:Mathf.Abs(Mathf.Pow((u-.5f)/.43f,2)+Mathf.Pow((v-.6f)/.38f,2)-1)<.35f;color=id==1?pink:gold;}
                else{shape=id==1?Mathf.Pow((u-.5f)/.38f,2)+Mathf.Pow((v-.47f)/.45f,2)<1:(u>.04f&&u<.96f&&v>.12f&&v<.84f&&Mathf.Abs(u-.5f)>.18f*v);color=id==1?new Color32(130,114,219,255):new Color32(230,67,63,255);}
                if(shape)pixels[y*w+x]=color;
            }
            var original=(Color32[])pixels.Clone();
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(original[y*w+x].a==0){int nearest=100;for(int dy=-5;dy<=5;dy++)for(int dx=-5;dx<=5;dx++){int xx=x+dx,yy=y+dy;if(xx>=0&&xx<w&&yy>=0&&yy<h&&original[yy*w+xx].a>0)nearest=Mathf.Min(nearest,dx*dx+dy*dy);}if(nearest<=25)pixels[y*w+x]=nearest<=4?ink:white;}
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){name="WardrobeSticker_"+slot+"_"+id,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};texture.SetPixels32(pixels);texture.Apply(false,true);return texture;
        }
    }
}
