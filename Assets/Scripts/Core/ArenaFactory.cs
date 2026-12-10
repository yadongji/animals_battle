using UnityEngine;
using ArenaAnimals.Combat;

namespace ArenaAnimals.Core
{
    public static class ArenaFactory
    {
        private static PhysicsMaterial _itemPhysics;
        public static AnimalEntity CreateAnimal(int entityId, int configId, Vector3 position, Transform parent)
        {
            var world=ArenaAnimals.GameMode.ArenaWorld.Instance;
            if(world&&world.CharacterGroup&&(!parent||parent==world.RoundRoot))parent=world.CharacterGroup;
            bool panda = configId == 1001;
            var catalog = Resources.Load<ArenaAnimals.Presentation.AnimalVisualCatalog>("AnimalVisualCatalog");
            var prefab = catalog ? catalog.FindPrefab(configId) : null;
            // Spawn rigidbody prefabs at their final physical pose; cloning at the asset origin first can overlap actors for a physics step.
            var go = prefab ? Object.Instantiate(prefab, position, Quaternion.identity, parent) : new GameObject("Animal");
            go.name = (entityId == 1 ? "玩家_" : "AI_") + ArenaAnimals.Config.ConfigTables.Animals[configId].display_name;
            ArenaSceneLayers.StampCharacter(go); go.transform.SetParent(parent); go.transform.position = position; go.transform.localScale = Vector3.one;
            if (!go.GetComponent<Collider>())
            {
                var collider = go.AddComponent<CapsuleCollider>(); collider.radius = panda ? .72f : .43f; collider.height = panda ? 1.7f : 1.25f;
            }
            if (!go.GetComponent<Rigidbody>()) go.AddComponent<Rigidbody>();
            var animal = go.GetComponent<AnimalEntity>() ?? go.AddComponent<AnimalEntity>(); animal.Initialize(entityId, configId);
            animal.Body.position = position;
            var ring = ArenaVisuals.Line("阵营识别圈", go.transform, entityId == 1 ? new Color(.4f, 1f, .82f) : new Color(1f, .48f, .4f), .065f);
            var presentation = go.GetComponent<AnimalPresentationComp>() ?? go.AddComponent<AnimalPresentationComp>();
            presentation.Initialize(animal, animal.VisualRig, ring);
            (go.GetComponent<ArenaAnimals.Presentation.BushConcealmentVisual>()??go.AddComponent<ArenaAnimals.Presentation.BushConcealmentVisual>()).Initialize(animal);
            return animal;
        }
        public static ThrowableItemBase CreateItem(int id, Vector3 position)
        {
            if (id == BasketballWeapon.BasketballConfigId) return BasketballWeapon.Create(null, position);
            var go = new GameObject("道具_" + id); ArenaSceneLayers.StampInteractable(go); go.transform.position = position;
            go.AddComponent<Rigidbody>();
            if (!_itemPhysics) _itemPhysics = new PhysicsMaterial("投掷物弹性") { bounciness = .55f, dynamicFriction = .5f, staticFriction = .6f, bounceCombine = PhysicsMaterialCombine.Maximum };
            var collider = go.AddComponent<BoxCollider>(); collider.size = id == 2001 ? new Vector3(1f, 1f, .9f) : id == 2101 ? new Vector3(.8f, .12f, .65f) : Vector3.one * .75f;
            collider.sharedMaterial = _itemPhysics;
            if(id==2205)collider.size=Vector3.one*.30f;
            ThrowableItemBase item;
            if(ArenaAnimals.Config.ItemBattleRules.IsProp(id))item=go.AddComponent<ActiveBattlePickup>();
            else if(id==2402)item=go.AddComponent<MagneticBalloonItem>();
            else if(id==2403)item=go.AddComponent<PlungerWeapon>();
            else if(id==LaserPointerItem.ConfigId)
            {
                ArenaVisuals.Primitive("LaserPointerBody",PrimitiveType.Capsule,go.transform,Vector3.zero,new Vector3(.16f,.48f,.16f),new Color(.2f,.22f,.27f));
                ArenaVisuals.Primitive("LaserRedCap",PrimitiveType.Sphere,go.transform,Vector3.up*.4f,Vector3.one*.18f,Color.red);
                item=go.AddComponent<LaserPointerItem>();
            }
            else if(FoodItemBase.IsFoodId(id))
            {
                if(id==2205)
                {
                    ArenaVisuals.Primitive("松果底鳞",PrimitiveType.Sphere,go.transform,new Vector3(0,-.04f,0),new Vector3(.28f,.22f,.28f),new Color(.48f,.25f,.11f));
                    ArenaVisuals.Primitive("松果中鳞",PrimitiveType.Sphere,go.transform,new Vector3(0,.05f,0),new Vector3(.24f,.20f,.24f),new Color(.58f,.31f,.13f));
                    ArenaVisuals.Primitive("松果顶鳞",PrimitiveType.Sphere,go.transform,new Vector3(0,.13f,0),new Vector3(.17f,.15f,.17f),new Color(.68f,.39f,.17f));
                    ArenaVisuals.Primitive("松果蒂",PrimitiveType.Cylinder,go.transform,new Vector3(0,.20f,0),new Vector3(.04f,.06f,.04f),new Color(.42f,.24f,.10f));
                    ArenaVisuals.Primitive("松针左",PrimitiveType.Cube,go.transform,new Vector3(-.07f,.20f,0),new Vector3(.12f,.035f,.035f),new Color(.26f,.62f,.22f)).transform.localRotation=Quaternion.Euler(0,0,-35);
                    ArenaVisuals.Primitive("松针右",PrimitiveType.Cube,go.transform,new Vector3(.07f,.20f,0),new Vector3(.12f,.035f,.035f),new Color(.26f,.62f,.22f)).transform.localRotation=Quaternion.Euler(0,0,35);
                }
                else
                {
                    ArenaVisuals.Primitive("食物",PrimitiveType.Sphere,go.transform,Vector3.zero,Vector3.one*.65f,new Color(1,.78f,.25f));
                }
                item=go.AddComponent<FoodItemBase>();
            }
            else if(id==2301||id==2302||id==2303)
            {
                ArenaVisuals.Primitive("StudyDeskProp",PrimitiveType.Cube,go.transform,Vector3.zero,id==2301?new Vector3(1.7f,.17f,.17f):new Vector3(.9f,.6f,.45f),id==2301?new Color(.9f,.12f,.2f):id==2302?new Color(.1f,.8f,.9f):new Color(.9f,.55f,.75f));
                item=id==2301?go.AddComponent<RedBluePencilWeapon>():id==2302?go.AddComponent<WatercolourPaintItem>():go.AddComponent<GiantEraserWeapon>();
            }
            else if (id == 2001)
            {
                ArenaVisuals.Primitive("凳面", PrimitiveType.Cube, go.transform, new Vector3(0, .12f, 0), new Vector3(.95f, .16f, .8f), new Color(.98f, .65f, .27f));
                ArenaVisuals.Primitive("靠背", PrimitiveType.Cube, go.transform, new Vector3(0, .45f, -.32f), new Vector3(.95f, .55f, .13f), new Color(.98f, .65f, .27f));
                for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                    ArenaVisuals.Primitive("凳腿", PrimitiveType.Cube, go.transform, new Vector3(x * .35f, -.23f, z * .28f), new Vector3(.11f, .65f, .11f), new Color(.45f, .5f, .57f));
                item = go.AddComponent<FoldingChairWeapon>();
            }
            else if (ArenaAnimals.Config.ConfigTables.Items[id].category==ArenaAnimals.Config.Gen.EItemCategory.Weapon)
            {
                ArenaVisuals.Primitive("ConfiguredWeapon",PrimitiveType.Cube,go.transform,Vector3.zero,new Vector3(.8f,.2f,.6f),new Color(.4f,.6f,.8f));item=go.AddComponent<ConfiguredWeaponItem>();
            }
            else if (id == 2101)
            {
                for (int i = 0; i < 3; i++)
                {
                    var peel = ArenaVisuals.Primitive("蕉皮", PrimitiveType.Cube, go.transform, new Vector3(0, .02f, 0), new Vector3(.2f, .12f, .9f), new Color(1f, .86f, .15f));
                    peel.transform.localRotation = Quaternion.Euler(0, 120f * i, 0);
                }
                var trigger = go.AddComponent<SphereCollider>(); trigger.radius = .8f; trigger.isTrigger = true;
                item = go.AddComponent<BananaPeelItem>();
            }
            else if (id == 2102)
            {
                item = go.AddComponent<DurianItem>();
            }
            else
            {
                for (int i = 0; i < 5; i++)
                {
                    float angle = Mathf.PI * 2 * i / 5;
                    ArenaVisuals.Primitive("红花瓣", PrimitiveType.Sphere, go.transform, new Vector3(Mathf.Sin(angle) * .25f, 0, Mathf.Cos(angle) * .25f), new Vector3(.4f, .18f, .4f), new Color(.98f, .14f, .28f));
                }
                ArenaVisuals.Primitive("花心", PrimitiveType.Sphere, go.transform, new Vector3(0, .1f, 0), Vector3.one * .25f, new Color(1f, .7f, .2f));
                item = go.AddComponent<RedOverdraftItem>();
            }
            item.Configure(id);
            ArenaAnimals.Presentation.PaperWeaponOrbit.Attach(item);
            item.DropFromAir(Vector3.zero);
            return item;
        }
    }
}
