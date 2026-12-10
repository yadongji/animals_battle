#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Editor
{
    [InitializeOnLoad]
    public static class LambStyleAtlasAuthoring
    {
        private const string AllStarVersion = "lamb_allstar_5_v5_maodie_straight";
        private const string PortraitsFolder = "Assets/Resources/Portraits";
        private const string MarkerPath = "Assets/GameAssets/Paper/lamb_allstar_applied.txt";

        private const string PandaFolder = "Assets/GameAssets/Paper/CommercialPandaLamb";
        private const string PandaSetPath = "Assets/Resources/CommercialPandaParts.asset";
        private const string PandaSkinPath = "Assets/Resources/Skins/Default_1001.asset";

        private const string ShibaFolder = "Assets/GameAssets/Paper/CommercialShiba";
        private const string ShibaSetPath = "Assets/Resources/CommercialShibaParts.asset";
        private const string ShibaSkinPath = "Assets/Resources/Skins/Default_1002.asset";

        private const string SquirrelFolder = "Assets/GameAssets/Paper/CommercialSquirrel";
        private const string SquirrelSetPath = "Assets/Resources/CommercialSquirrelParts.asset";
        private const string SquirrelSkinPath = "Assets/Resources/Skins/Default_1003.asset";

        private const string CatFolder = "Assets/GameAssets/Paper/CommercialCat";
        private const string CatSetPath = "Assets/Resources/CommercialCatParts.asset";
        private const string CatSkinPath = "Assets/Resources/Skins/Default_1004.asset";

        private const string RoosterFolder = "Assets/GameAssets/Paper/CommercialRooster";
        private const string RoosterSetPath = "Assets/Resources/CommercialSeagullParts.asset";
        private const string RoosterSkinPath = "Assets/Resources/Skins/Default_1005.asset";

        static LambStyleAtlasAuthoring()
        {
            EditorApplication.delayCall += EnsureAppliedOnce;
            PrefabStage.prefabSaving -= OnPrefabSaving;
            PrefabStage.prefabSaving += OnPrefabSaving;
        }

        private static LayeredPaperPartSet ResolvePartSetForPrefab(GameObject prefabRoot, PaperBillboardVisual visual)
        {
            if (visual && visual.SkinProfile && visual.SkinProfile.LayeredParts)
                return visual.SkinProfile.LayeredParts;
            string n = prefabRoot ? prefabRoot.name : "";
            if (n.Contains("Panda")) return AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(PandaSetPath);
            if (n.Contains("Beetle") || n.Contains("Shiba")) return AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(ShibaSetPath);
            if (n.Contains("Rat") || n.Contains("Squirrel")) return AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(SquirrelSetPath);
            if (n.Contains("Cat")) return AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(CatSetPath);
            if (n.Contains("Gull") || n.Contains("Rooster")) return AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(RoosterSetPath);
            return null;
        }

        private static bool BakeVisualToPartSet(PaperBillboardVisual visual, Transform rigRoot, LayeredPaperPartSet set)
        {
            if (!visual || !rigRoot || !set) return false;
            string[] boneNames = { "Head", "Belly", "ArmL", "ArmR", "LegL", "LegR", "Tail" };
            var factor = new Vector2(
                visual.Width / Mathf.Max(0.1f, set.ReferenceSize.x),
                visual.Height / Mathf.Max(0.1f, set.ReferenceSize.y));
            float rigScaleX = Mathf.Max(0.01f, Mathf.Abs(rigRoot.lossyScale.x));
            float rigScaleY = Mathf.Max(0.01f, Mathf.Abs(rigRoot.lossyScale.y));

            LayeredPaperPart GetPart(int idx) => idx switch
            {
                0 => set.Head, 1 => set.Belly, 2 => set.ArmL, 3 => set.ArmR,
                4 => set.LegL, 5 => set.LegR, _ => set.Tail
            };

            for (int i = 0; i < boneNames.Length; i++)
            {
                var bone = rigRoot.Find(boneNames[i]);
                if (!bone) continue;
                var part = GetPart(i);
                var art = bone.Find("Art");
                var standee = art ? art.GetComponent<PaperStandeeRenderer>() : null;
                var quadTf = standee && standee.Renderer ? standee.Renderer.transform : (art ? art.Find("PaperQuad") : null);

                if (quadTf)
                {
                    Vector3 ToRig(Vector3 qLocal) => rigRoot.InverseTransformPoint(quadTf.TransformPoint(qLocal));
                    Vector3 rigBot = ToRig(new Vector3(0f, 0f, 0f));
                    Vector3 rigTop = ToRig(new Vector3(0f, 1f, 0f));
                    Vector3 rigLeft = ToRig(new Vector3(-0.5f, 0.5f, 0f));
                    Vector3 rigRight = ToRig(new Vector3(0.5f, 0.5f, 0f));

                    float renderedW = Vector2.Distance(new Vector2(rigLeft.x, rigLeft.y), new Vector2(rigRight.x, rigRight.y)) * rigScaleX;
                    float renderedH = Vector2.Distance(new Vector2(rigBot.x, rigBot.y), new Vector2(rigTop.x, rigTop.y)) * rigScaleY;
                    part.Size = new Vector2(
                        renderedW / Mathf.Max(0.01f, factor.x),
                        renderedH / Mathf.Max(0.01f, factor.y));

                    var grip = (set.UseAuthoredLimbAnchors && (i == 2 || i == 3)) ? part.GripUV : new Vector2(0.5f, 0f);
                    Vector3 rigAnchor = ToRig(new Vector3(grip.x - 0.5f, grip.y, 0f));
                    part.Position = new Vector3(
                        (rigAnchor.x * rigScaleX) / Mathf.Max(0.01f, factor.x),
                        (rigAnchor.y * rigScaleY) / Mathf.Max(0.01f, factor.y),
                        rigAnchor.z);

                    Vector3 rigUp = rigTop - rigBot;
                    float angleZ = Mathf.Atan2(-rigUp.x, rigUp.y) * Mathf.Rad2Deg;
                    part.RotationZ = Mathf.Abs(angleZ) < 0.1f ? 0f : angleZ;
                }
                else
                {
                    Vector3 pos = bone.localPosition;
                    if (art && i != 2 && i != 3)
                        pos += bone.localRotation * Vector3.Scale(art.localPosition, bone.localScale);
                    part.Position = new Vector3(
                        (pos.x * rigScaleX) / Mathf.Max(0.01f, factor.x),
                        (pos.y * rigScaleY) / Mathf.Max(0.01f, factor.y),
                        pos.z);

                    float baseW = standee && standee.Width > 0.01f ? standee.Width : part.Size.x * factor.x;
                    float baseH = standee && standee.Height > 0.01f ? standee.Height : part.Size.y * factor.y;
                    float sx = Mathf.Abs(bone.localScale.x) * (art ? Mathf.Abs(art.localScale.x) : 1f) * rigScaleX;
                    float sy = Mathf.Abs(bone.localScale.y) * (art ? Mathf.Abs(art.localScale.y) : 1f) * rigScaleY;
                    part.Size = new Vector2(
                        (baseW * sx) / Mathf.Max(0.01f, factor.x),
                        (baseH * sy) / Mathf.Max(0.01f, factor.y));
                }
            }

            EditorUtility.SetDirty(set);
            return true;
        }

        private static void OnPrefabSaving(GameObject prefabRoot)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !prefabRoot) return;
            var visual = prefabRoot.GetComponentInChildren<PaperBillboardVisual>(true);
            if (!visual) return;
            var rigRoot = visual.FlipRoot ? visual.FlipRoot.Find("LayeredPaperRig") : prefabRoot.transform.Find("PaperFacing/PaperPose/PaperFlip/LayeredPaperRig");
            var set = ResolvePartSetForPrefab(prefabRoot, visual);
            if (!rigRoot || !set) return;
            if (BakeVisualToPartSet(visual, rigRoot, set))
            {
                AssetDatabase.SaveAssetIfDirty(set);
                File.WriteAllText(MarkerPath, "user_baked_locked");
                Debug.Log($"[LambStyleAtlasAuthoring] Prefab 保存时已自动同步部位坐标、旋转与缩放到 {AssetDatabase.GetAssetPath(set)} | ArmL={set.ArmL.Position} rot={set.ArmL.RotationZ:F1}° | ArmR={set.ArmR.Position} rot={set.ArmR.RotationZ:F1}°");
            }
        }

        [MenuItem("ArenaAnimals/Lamb Style/Bake Open Prefab To PartSet")]
        public static void BakeOpenPrefabToPartSet()
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage == null || !stage.prefabContentsRoot)
            {
                EditorUtility.DisplayDialog("未打开 Prefab", "请先双击打开任意一个动物 Prefab（例如 Paper_Beetle.prefab）再点此按钮！", "好的");
                return;
            }
            var root = stage.prefabContentsRoot;
            var visual = root.GetComponentInChildren<PaperBillboardVisual>(true);
            var rigRoot = visual && visual.FlipRoot ? visual.FlipRoot.Find("LayeredPaperRig") : root.transform.Find("PaperFacing/PaperPose/PaperFlip/LayeredPaperRig");
            var set = ResolvePartSetForPrefab(root, visual);
            if (!BakeVisualToPartSet(visual, rigRoot, set))
            {
                EditorUtility.DisplayDialog("烘焙失败", "当前打开的 Prefab 不是纸片分层动物预制体，或缺少 LayeredPaperPartSet。", "好的");
                return;
            }
            AssetDatabase.SaveAssets();
            File.WriteAllText(MarkerPath, "user_baked_locked");
            EditorUtility.DisplayDialog("同步成功！", $"已将 {root.name} 中所有修改后的部位位置与缩放永久写入 {AssetDatabase.GetAssetPath(set)}，进 Play 即刻生效！", "好的");
        }

        private static void EnsureAppliedOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            // Never overwrite user-tuned LayeredPaperPartSet assets once they already exist!
            if (AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(ShibaSetPath) &&
                AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(SquirrelSetPath) &&
                AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(RoosterSetPath))
                return;
            if (!Directory.Exists(RoosterFolder) || !Directory.Exists(SquirrelFolder) || !Directory.Exists(ShibaFolder) || !Directory.Exists(PandaFolder)) return;
            ApplyAllFiveAnimals();
        }

        [MenuItem("ArenaAnimals/Lamb Style/Bake Scene Preview To Assets & Prefabs")]
        public static void BakeScenePreviewToAssetsAndPrefabs()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Bake Preview", "请先退出 Play 模式，在 Edit 场景视图中点击烘焙！", "好的");
                return;
            }
            var previewRoot = GameObject.Find("FiveAnimal_EditPreview_VisualOnly");
            if (!previewRoot)
            {
                EditorUtility.DisplayDialog("未找到预览节点", "当前场景中未找到 FiveAnimal_EditPreview_VisualOnly，请确保打开了包含 5 个角色的场景！", "好的");
                return;
            }

            var mapping = new (int id, string setPath, string skinPath, string modelPrefabPath, string animalPrefabPath)[]
            {
                (1001, PandaSetPath, PandaSkinPath, "Assets/GameAssets/Paper/Models/Paper_Panda.prefab", "Assets/GameAssets/Paper/Animals/Animal_Panda_Paper.prefab"),
                (1002, ShibaSetPath, ShibaSkinPath, "Assets/GameAssets/Paper/Models/Paper_Beetle.prefab", "Assets/GameAssets/Paper/Animals/Animal_Beetle_Paper.prefab"),
                (1003, SquirrelSetPath, SquirrelSkinPath, "Assets/GameAssets/Paper/Models/Paper_Rat.prefab", "Assets/GameAssets/Paper/Animals/Animal_Rat_Paper.prefab"),
                (1004, CatSetPath, CatSkinPath, "Assets/GameAssets/Paper/Models/Paper_Cat.prefab", "Assets/GameAssets/Paper/Animals/Animal_Cat_Paper.prefab"),
                (1005, RoosterSetPath, RoosterSkinPath, "Assets/GameAssets/Paper/Models/Paper_Gull.prefab", "Assets/GameAssets/Paper/Animals/Animal_Gull_Paper.prefab")
            };

            int bakedCount = 0;

            foreach (var entry in mapping)
            {
                var node = previewRoot.transform.Find("EditPreview_" + entry.id);
                if (!node) continue;
                var visual = node.GetComponentInChildren<PaperBillboardVisual>(true);
                var rigRoot = visual && visual.FlipRoot ? visual.FlipRoot.Find("LayeredPaperRig") : node.Find("PaperFacing/PaperPose/PaperFlip/LayeredPaperRig");
                var set = AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(entry.setPath);
                if (!BakeVisualToPartSet(visual, rigRoot, set)) continue;

                BindSkin(entry.skinPath, set);

                // Sync directly into BOTH existing prefab sets (Models/Paper_*.prefab & Animals/Animal_*_Paper.prefab)!
                string[] prefabPaths = { entry.modelPrefabPath, entry.animalPrefabPath };
                var skin = AssetDatabase.LoadAssetAtPath<AnimalSkinProfile>(entry.skinPath);
                foreach (var pPath in prefabPaths)
                {
                    if (!File.Exists(pPath)) continue;
                    var prefabRoot = PrefabUtility.LoadPrefabContents(pPath);
                    try
                    {
                        var prefabVisual = prefabRoot.GetComponentInChildren<PaperBillboardVisual>(true);
                        if (prefabVisual)
                        {
                            if (skin) prefabVisual.SkinProfile = skin;
                            prefabVisual.ApplyPreview();
                            var prefabRig = prefabVisual.GetComponent<LayeredPaperRig>();
                            if (prefabRig) prefabRig.ApplyPartSetPreview();
                        }
                        PrefabUtility.SaveAsPrefabAsset(prefabRoot, pPath);
                    }
                    finally
                    {
                        PrefabUtility.UnloadPrefabContents(prefabRoot);
                    }
                }

                bakedCount++;
                Debug.Log($"[LambStyleAtlasAuthoring] Baked {entry.id} -> {entry.setPath}, {entry.modelPrefabPath}, {entry.animalPrefabPath}");
            }

            File.WriteAllText(MarkerPath, "user_baked_locked");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("烘焙成功！", $"已将场景中手动微调的 {bakedCount} 个角色精确部位位置与缩放全部永久保存至 PartSet 资产和全部现有 Prefab（Paper_*.prefab 与 Animal_*_Paper.prefab）！\n\n接下来直接点 Play 即可看到完全一致的实机效果（以后不会再被自动脚本覆盖）。", "太棒了");
        }

        [MenuItem("ArenaAnimals/Lamb Style/Apply All 5 All-Star Animals")]
        public static void ApplyAllFiveAnimals()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[LambStyleAtlasAuthoring] Please run outside Play mode.");
                return;
            }
            ApplyPanda();
            ApplyShiba();
            ApplySquirrel();
            ApplyCat();
            ApplyRooster();
            ImportPortraits();
            File.WriteAllText(MarkerPath, AllStarVersion);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LambStyleAtlasAuthoring] Applied unified Cult-of-the-Lamb flat-vector 7-part assets to ALL 5 All-Star animals (1001 Panda, 1002 Shiba, 1003 Squirrel, 1004 Cat, 1005 Rooster)!");
        }

        private static void ImportFolder(string folder)
        {
            AssetDatabase.Refresh();
            foreach (string file in Directory.GetFiles(folder, "*.png"))
            {
                string assetPath = file.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (!importer) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 512;
                importer.alphaIsTransparency = true;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 2048;
                importer.mipmapEnabled = true;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                settings.spritePivot = new Vector2(0.5f, 0f);
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        private static Vector2 AspectSize(Texture2D tex, float targetHeight)
        {
            if (!tex || tex.height <= 0) return new Vector2(targetHeight, targetHeight);
            return new Vector2(targetHeight * tex.width / tex.height, targetHeight);
        }

        private static LayeredPaperPartSet LoadOrCreateSet(string path)
        {
            var set = AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(path);
            if (!set) { set = ScriptableObject.CreateInstance<LayeredPaperPartSet>(); AssetDatabase.CreateAsset(set, path); }
            return set;
        }

        private static void BindSkin(string skinPath, LayeredPaperPartSet set)
        {
            var skin = AssetDatabase.LoadAssetAtPath<AnimalSkinProfile>(skinPath);
            if (skin) { skin.LayeredParts = set; EditorUtility.SetDirty(skin); }
        }

        private static void SetupCommonParts(
            LayeredPaperPartSet set, string folder,
            float bellyHeight, float bellyWidthMul, float bellyY,
            float headSize, float headOverlap, string defaultHeadName,
            float armHeight, float armX, float armHeightFrac,
            float legHeight, float legX,
            float tailHeight, Vector3 tailPos)
        {
            Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + name + ".png");
            Sprite Spr(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(folder + "/" + name + ".png");
            void SetPart(LayeredPaperPart p, string name, Vector3 pos, Vector2 size)
            {
                p.Texture = Tex(name); p.Sprite = Spr(name); p.Position = pos; p.Size = size; p.ContactHull = System.Array.Empty<Vector2>();
            }

            set.ReferenceSize = new Vector2(1.65f, 1.7f);
            set.Quadruped = false; set.UseArticulatedCat = false;
            set.UseFullHeadExpressions = true; set.UseAuthoredLimbAnchors = true;
            set.LightingCeiling = 1f;

            var rawBelly = AspectSize(Tex("Belly"), bellyHeight);
            var bellySize = new Vector2(rawBelly.x * bellyWidthMul, rawBelly.y);
            SetPart(set.Belly, "Belly", new Vector3(0f, bellyY, -0.008f), bellySize);

            float neckTop = CommercialPandaAtlasUtility.CatCenterTopUV(folder + "/Belly.png");
            float chin = CommercialPandaAtlasUtility.CatCenterBottomUV(folder + "/" + defaultHeadName + ".png");
            float headY = set.Belly.Position.y + set.Belly.Size.y * neckTop - headOverlap - headSize * chin;
            SetPart(set.Head, defaultHeadName, new Vector3(0f, headY, -0.014f), new Vector2(headSize, headSize));

            void SetArm(LayeredPaperPart p, string name, float side, float z)
            {
                var sz = AspectSize(Tex(name), armHeight);
                SetPart(p, name, Vector3.zero, sz);
                p.ShoulderUV = side < 0 ? new Vector2(0.76f, 0.82f) : new Vector2(0.24f, 0.82f);
                p.GripUV = side < 0 ? new Vector2(0.24f, 0.16f) : new Vector2(0.76f, 0.16f);
                var delta = Vector2.Scale(p.ShoulderUV - p.GripUV, p.Size);
                float shoulderY = set.Belly.Position.y + set.Belly.Size.y * armHeightFrac;
                p.Position = new Vector3(side * armX - delta.x, shoulderY - delta.y, z);
            }
            SetArm(set.ArmL, "ArmL", -1f, 0.004f);
            SetArm(set.ArmR, "ArmR", 1f, 0.005f);

            void SetLeg(LayeredPaperPart p, string name, float x, float z)
            {
                var sz = AspectSize(Tex(name), legHeight);
                SetPart(p, name, new Vector3(x, 0f, z), sz);
                p.Position.y = 0.008f - CommercialPandaAtlasUtility.CatFootBottomUV(folder + "/" + name + ".png") * p.Size.y;
                p.ContactHull = CommercialPandaAtlasUtility.CatContactHull(folder + "/" + name + ".png");
            }
            SetLeg(set.LegL, "LegL", -legX, 0.006f);
            SetLeg(set.LegR, "LegR", legX, 0.007f);

            SetPart(set.Tail, "Tail", tailPos, AspectSize(Tex("Tail"), tailHeight));
            set.HairTuft.Texture = null; set.HairTuft.Sprite = null;
            set.HeadCrownY = CommercialPandaAtlasUtility.CatCenterCrownUV(folder + "/" + defaultHeadName + ".png");
        }

        private static void ApplyPanda()
        {
            ImportFolder(PandaFolder);
            var set = LoadOrCreateSet(PandaSetPath);
            Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(PandaFolder + "/" + name + ".png");

            SetupCommonParts(set, PandaFolder,
                bellyHeight: 0.88f, bellyWidthMul: 1.12f, bellyY: 0.16f,
                headSize: 1.16f, headOverlap: 0.16f, defaultHeadName: "Head_Normal",
                armHeight: 0.52f, armX: 0.34f, armHeightFrac: 0.66f,
                legHeight: 0.30f, legX: 0.22f,
                tailHeight: 0.24f, tailPos: new Vector3(0.44f, 0.24f, 0.014f));

            set.EnableBossAccessories = true;
            set.BellyWalkLag = 0.025f; set.BellyVerticalLag = 0.014f; set.BellyWalkSquash = 0.024f;
            set.BellyArcUpper = null; set.BellyArcLower = null;
            set.FullHeads.Normal = Tex("Head_Normal");
            set.FullHeads.AttackOrSmug = Tex("Head_Smug");
            set.FullHeads.Sleep = Tex("Head_Sleep");
            set.FullHeads.HeadacheSquint = Tex("Head_Headache");
            set.FullHeads.DizzyHollow = Tex("Head_DizzyHollow");
            set.FullHeads.Burp = Tex("Head_Burp");
            set.FullHeads.ScaredOrLifted = Tex("Head_Scared");
            set.FullHeads.CrushedPeek = Tex("Head_CrushedBlank");
            set.FullHeads.Hiss = Tex("Head_Burp");
            set.FullHeads.Exhausted = Tex("Head_DizzyHollow");

            set.LeftPupilUV = new Vector2(0.352f, 0.415f);
            set.RightPupilUV = new Vector2(0.652f, 0.415f);
            set.PupilSize = new Vector2(0.044f, 0.054f);
            set.PupilOrbitRadius = 0.022f;
            set.SunglassesUV = new Vector2(0.502f, 0.415f);
            set.SunglassesSize = new Vector2(0.74f, 0.24f);
            set.CigarUV = new Vector2(0.625f, 0.245f);
            set.CigarSize = new Vector2(0.44f, 0.13f);
            EditorUtility.SetDirty(set);
            BindSkin(PandaSkinPath, set);
        }

        private static void ApplyShiba()
        {
            ImportFolder(ShibaFolder);
            var set = LoadOrCreateSet(ShibaSetPath);
            Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(ShibaFolder + "/" + name + ".png");

            set.ArtId = "lamb_shiba_1002_v1";
            set.EnableBossAccessories = false;
            SetupCommonParts(set, ShibaFolder,
                bellyHeight: 0.82f, bellyWidthMul: 1.06f, bellyY: 0.16f,
                headSize: 1.16f, headOverlap: 0.14f, defaultHeadName: "Head_Normal",
                armHeight: 0.48f, armX: 0.28f, armHeightFrac: 0.62f,
                legHeight: 0.30f, legX: 0.18f,
                tailHeight: 0.50f, tailPos: new Vector3(-0.39f, 0.25f, 0.014f));

            set.FullHeads.Normal = Tex("Head_Normal");
            set.FullHeads.AttackOrSmug = Tex("Head_BruisedSmirk");
            set.FullHeads.Sleep = Tex("Head_Sleep");
            set.FullHeads.HeadacheSquint = Tex("Head_HeadacheSquint");
            set.FullHeads.Hiss = Tex("Head_Hiss");
            set.FullHeads.DizzyHollow = Tex("Head_DizzyHollow");
            set.FullHeads.ScaredOrLifted = Tex("Head_Scared");
            set.FullHeads.Burp = Tex("Head_Hiss");
            set.FullHeads.CrushedPeek = Tex("Head_CrushedBlank");
            set.FullHeads.Exhausted = Tex("Head_DizzyHollow");

            set.LeftPupilUV = new Vector2(0.356f, 0.415f);
            set.RightPupilUV = new Vector2(0.646f, 0.415f);
            set.PupilSize = new Vector2(0.042f, 0.052f);
            set.PupilOrbitRadius = 0.022f;
            set.BellyWalkLag = 0.022f; set.BellyVerticalLag = 0.014f; set.BellyWalkSquash = 0.024f;
            EditorUtility.SetDirty(set);
            BindSkin(ShibaSkinPath, set);
        }

        private static void ApplySquirrel()
        {
            ImportFolder(SquirrelFolder);
            var set = LoadOrCreateSet(SquirrelSetPath);
            Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(SquirrelFolder + "/" + name + ".png");

            set.ArtId = "lamb_squirrel_1003_v1";
            set.EnableBossAccessories = false;
            SetupCommonParts(set, SquirrelFolder,
                bellyHeight: 0.78f, bellyWidthMul: 1.04f, bellyY: 0.16f,
                headSize: 1.14f, headOverlap: 0.14f, defaultHeadName: "Head_Normal",
                armHeight: 0.44f, armX: 0.25f, armHeightFrac: 0.60f,
                legHeight: 0.30f, legX: 0.17f,
                tailHeight: 0.96f, tailPos: new Vector3(0.34f, 0.18f, 0.014f));

            set.FullHeads.Normal = Tex("Head_Normal");
            set.FullHeads.AttackOrSmug = Tex("Head_Smug");
            set.FullHeads.Sleep = Tex("Head_Sleep");
            set.FullHeads.HeadacheSquint = Tex("Head_HeadacheSquint");
            set.FullHeads.Hiss = Tex("Head_Hiss");
            set.FullHeads.DizzyHollow = Tex("Head_DizzyHollow");
            set.FullHeads.ScaredOrLifted = Tex("Head_Scared");
            set.FullHeads.Burp = Tex("Head_Hiss");
            set.FullHeads.CrushedPeek = Tex("Head_CrushedBlank");
            set.FullHeads.Exhausted = Tex("Head_DizzyHollow");

            set.LeftPupilUV = new Vector2(0.350f, 0.432f);
            set.RightPupilUV = new Vector2(0.652f, 0.432f);
            set.PupilSize = new Vector2(0.044f, 0.054f);
            set.PupilOrbitRadius = 0.025f;
            set.BellyWalkLag = 0.025f; set.BellyVerticalLag = 0.018f; set.BellyWalkSquash = 0.028f;
            EditorUtility.SetDirty(set);
            BindSkin(SquirrelSkinPath, set);
        }

        private static void ApplyCat()
        {
            ImportFolder(CatFolder);
            var set = LoadOrCreateSet(CatSetPath);
            Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(CatFolder + "/" + name + ".png");

            set.ArtId = "commercial_cat_1004_cel_v1";
            set.EnableBossAccessories = false;
            SetupCommonParts(set, CatFolder,
                bellyHeight: 0.84f, bellyWidthMul: 1.12f, bellyY: 0.17f,
                headSize: 1.14f, headOverlap: 0.055f, defaultHeadName: "Head_Normal",
                armHeight: 0.50f, armX: 0.28f, armHeightFrac: 0.68f,
                legHeight: 0.30f, legX: 0.17f,
                tailHeight: 0.36f, tailPos: new Vector3(-0.40f, 0.16f, 0.014f));
            // Straight vertical capsule arms use centered ShoulderUV/GripUV so they pivot cleanly from under the red collar!
            foreach (var a in new[] { set.ArmL, set.ArmR })
            {
                float side = a == set.ArmL ? -1f : 1f;
                a.ShoulderUV = new Vector2(0.5f, 0.86f);
                a.GripUV = new Vector2(0.5f, 0.14f);
                var delta = Vector2.Scale(a.ShoulderUV - a.GripUV, a.Size);
                float shoulderY = set.Belly.Position.y + set.Belly.Size.y * 0.68f;
                a.Position = new Vector3(side * 0.28f - delta.x, shoulderY - delta.y, a == set.ArmL ? 0.004f : 0.005f);
            }

            set.FullHeads.Normal = Tex("Head_Normal");
            set.FullHeads.AttackOrSmug = Tex("Head_SlapAttack");
            set.FullHeads.LaserHypnosis = Tex("Head_LaserHypnosis");
            set.FullHeads.Exhausted = Tex("Head_Exhausted");
            set.FullHeads.Hiss = Tex("Head_HissSpike");
            set.FullHeads.DizzyHollow = Tex("Head_DizzyHollow");
            set.FullHeads.HeadacheSquint = Tex("Head_HeadacheSquint");
            set.FullHeads.CrushedPeek = Tex("Head_CrushedBlank");
            set.FullHeads.ScaredOrLifted = set.FullHeads.Hiss;
            set.FullHeads.Sleep = set.FullHeads.Normal;

            set.LeftPupilUV = new Vector2(0.335f, 0.465f);
            set.RightPupilUV = new Vector2(0.668f, 0.465f);
            set.PupilSize = new Vector2(0.044f, 0.054f);
            set.PupilOrbitRadius = 0.024f;
            EditorUtility.SetDirty(set);
            BindSkin(CatSkinPath, set);
        }

        private static void ApplyRooster()
        {
            ImportFolder(RoosterFolder);
            var set = LoadOrCreateSet(RoosterSetPath);
            Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(RoosterFolder + "/" + name + ".png");

            set.ArtId = "lamb_rooster_1005_v1";
            set.EnableBossAccessories = false;
            SetupCommonParts(set, RoosterFolder,
                bellyHeight: 0.80f, bellyWidthMul: 1.04f, bellyY: 0.18f,
                headSize: 1.18f, headOverlap: 0.105f, defaultHeadName: "Head_Normal",
                armHeight: 0.48f, armX: 0.30f, armHeightFrac: 0.66f,
                legHeight: 0.32f, legX: 0.18f,
                tailHeight: 0.44f, tailPos: new Vector3(0.39f, 0.25f, 0.014f));

            set.FullHeads.Normal = Tex("Head_Normal");
            set.FullHeads.AttackOrSmug = Tex("Head_Smug");
            set.FullHeads.Sleep = Tex("Head_Sleep");
            set.FullHeads.HeadacheSquint = Tex("Head_HeadacheSquint");
            set.FullHeads.Hiss = Tex("Head_Hiss");
            set.FullHeads.DizzyHollow = Tex("Head_DizzyHollow");
            set.FullHeads.ScaredOrLifted = Tex("Head_Scared");
            set.FullHeads.Burp = Tex("Head_Hiss");
            set.FullHeads.CrushedPeek = Tex("Head_CrushedBlank");
            set.FullHeads.Exhausted = Tex("Head_DizzyHollow");
            set.FullHeads.LaserHypnosis = Tex("Head_Scared");

            set.LeftPupilUV = new Vector2(0.352f, 0.420f);
            set.RightPupilUV = new Vector2(0.652f, 0.420f);
            set.PupilSize = new Vector2(0.044f, 0.054f);
            set.PupilOrbitRadius = 0.024f;
            set.BellyWalkLag = 0.02f; set.BellyVerticalLag = 0.014f; set.BellyWalkSquash = 0.022f;
            EditorUtility.SetDirty(set);
            BindSkin(RoosterSkinPath, set);
        }

        private static void ImportPortraits()
        {
            if (!Directory.Exists(PortraitsFolder)) return;
            AssetDatabase.Refresh();
            foreach (string file in Directory.GetFiles(PortraitsFolder, "*.png"))
            {
                string assetPath = file.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (!importer) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 1024;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }
    }
}
#endif
