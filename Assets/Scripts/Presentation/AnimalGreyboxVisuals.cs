using UnityEngine;
using ArenaAnimals.Core;

namespace ArenaAnimals.Presentation
{
    public static class AnimalGreyboxVisuals
    {
        public static void Create(Transform visual, int configId)
        {
            bool panda = configId == 1001;
            var white = new Color(.91f, .93f, .94f); var black = new Color(.09f, .12f, .17f);
            var body = panda ? white : new Color(.58f, .67f, .79f);
            ArenaVisuals.Primitive("身体", PrimitiveType.Sphere, visual, Vector3.zero, panda ? new Vector3(1.6f, 1.55f, 1.45f) : new Vector3(.85f, 1f, 1.15f), body);
            float earX = panda ? .55f : .35f;
            foreach (int sign in new[] { -1, 1 })
            {
                ArenaVisuals.Primitive("耳朵", PrimitiveType.Sphere, visual, new Vector3(earX * sign, panda ? .67f : .55f, .04f), Vector3.one * (panda ? .5f : .45f), panda ? black : new Color(.91f, .6f, .67f));
                ArenaVisuals.Primitive("眼圈", PrimitiveType.Sphere, visual, new Vector3(.28f * sign, .18f, panda ? .65f : .48f), new Vector3(.31f, .36f, .12f), black);
                ArenaVisuals.Primitive("眼睛", PrimitiveType.Sphere, visual, new Vector3(.28f * sign, .22f, panda ? .73f : .55f), Vector3.one * .09f, Color.white);
                ArenaVisuals.Primitive("脚", PrimitiveType.Sphere, visual, new Vector3((panda ? .5f : .3f) * sign, -.58f, .27f), new Vector3(.4f, .28f, .55f), black);
            }
            ArenaVisuals.Primitive("鼻子", PrimitiveType.Sphere, visual, new Vector3(0, .02f, panda ? .76f : .65f), new Vector3(.2f, .15f, .2f), panda ? black : new Color(.98f, .56f, .61f));
        }
    }
}
