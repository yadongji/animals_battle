using UnityEngine;
using UnityEngine.UI;
namespace ArenaAnimals.UI
{
    internal static class ArenaUiPrimitives
    {
        internal static RectTransform Rect(string name,Transform parent,Vector2 anchor,Vector2 pos,Vector2 size,Vector2 pivot)
        {
            var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rt.SetParent(parent,false);
            rt.anchorMin=rt.anchorMax=anchor;rt.pivot=pivot;rt.anchoredPosition=pos;rt.sizeDelta=size;return rt;
        }
        internal static Image Panel(RectTransform rt,Color color,bool blocks=false)
        {
            var image=rt.gameObject.AddComponent<Image>();image.raycastTarget=blocks;
            bool fullScreen=rt.anchorMin==Vector2.zero&&rt.anchorMax==Vector2.one;
            bool tinyStripe=rt.sizeDelta.x<=14f||rt.sizeDelta.y<=14f;
            if(fullScreen){image.color=new Color(LambStyleUiTheme.BackdropDark.r,LambStyleUiTheme.BackdropDark.g,LambStyleUiTheme.BackdropDark.b,color.a);return image;}
            if(tinyStripe){image.color=color;return image;}
            return LambStyleUiTheme.StyleCard(image,color,addShadow:rt.sizeDelta.x>=80f&&rt.sizeDelta.y>=28f);
        }
        internal static Text Label(string name,Transform parent,Vector2 pos,Vector2 size,int font,string text="")
        {
            var rt=Rect(name,parent,new Vector2(0,1),pos,size,new Vector2(0,1));var label=rt.gameObject.AddComponent<Text>();
            label.font=ArenaHudView.SharedFont;label.fontSize=font;label.text=text;label.raycastTarget=false;label.alignment=TextAnchor.MiddleCenter;
            LambStyleUiTheme.StyleText(label,LambStyleUiTheme.WarmText,bold:true,outline:true);
            return label;
        }
        internal static Button Button(string name,Transform parent,Vector2 pos,Vector2 size,string caption)
        {
            var rt=Rect(name,parent,new Vector2(0,1),pos,size,new Vector2(0,1));var image=rt.gameObject.AddComponent<Image>();image.raycastTarget=true;
            var button=rt.gameObject.AddComponent<Button>();button.targetGraphic=image;Label(name+"Label",rt,Vector2.zero,size,23,caption);
            LambStyleUiTheme.StyleButton(button);
            return button;
        }
    }
}
