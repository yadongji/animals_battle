using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using ArenaAnimals.Combat;
using ArenaAnimals.Presentation;
using ArenaAnimals.Tests;

namespace ArenaAnimals.Editor
{
    public static class AnimalVisualVerification
    {
        private const string Folder = "Assets/Tests/VisualFixtures";
        [Serializable] private class Report { public bool passed; public string error; public string[] checks; }
        private static readonly List<string> Checks = new();
        private static void Check(bool passed, string text)
        {
            if (!passed) throw new Exception(text);
            Checks.Add(text); Debug.Log("[VisualEditor PASS] " + text);
        }
        public static void VerifyAndBuild()
        {
            AnimalVisualAuthoring.CreateTemplates();
            var assets = CreateFixtures();
            VerifyPreview(assets);
            Phase1ProjectBuilder.BuildWindows();
        }
        private static AnimalVisualTestAssets CreateFixtures()
        {
            Directory.CreateDirectory(Folder); Directory.CreateDirectory("Assets/Resources");
            const string resourcePath = "Assets/Resources/AnimalVisualTestAssets.asset";
            var assets = AssetDatabase.LoadAssetAtPath<AnimalVisualTestAssets>(resourcePath);
            if (assets)
            {
                string cachedFbx = Folder + "/OffsetAnimal.fbx";
                NormalizeFbx(cachedFbx);
                AssetDatabase.ImportAsset(cachedFbx, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                assets.ImportedFbx = AssetDatabase.LoadAssetAtPath<GameObject>(cachedFbx);
                EditorUtility.SetDirty(assets); AssetDatabase.SaveAssets(); return assets;
            }
            string fbxPath = Folder + "/OffsetAnimal.fbx";
            File.WriteAllText(fbxPath, @"; FBX 7.4.0 project file
FBXHeaderExtension: { FBXHeaderVersion: 1003
    FBXVersion: 7400
    Creator: ""ArenaAnimals visual verification""
}
GlobalSettings: { Version: 1000
    Properties70: {
        P: ""UpAxis"", ""int"", ""Integer"", """",1
        P: ""UpAxisSign"", ""int"", ""Integer"", """",1
        P: ""FrontAxis"", ""int"", ""Integer"", """",2
        P: ""FrontAxisSign"", ""int"", ""Integer"", """",-1
        P: ""CoordAxis"", ""int"", ""Integer"", """",0
        P: ""CoordAxisSign"", ""int"", ""Integer"", """",1
        P: ""UnitScaleFactor"", ""double"", ""Number"", """",1
    }
}
Documents: { Count: 1
    Document: 100, """", ""Scene"" { RootNode: 0 }
}
Definitions: { Version: 100
    Count: 2
    ObjectType: ""Geometry"" { Count: 1 }
    ObjectType: ""Model"" { Count: 1 }
}
Objects: {
    Geometry: 1000, ""Geometry::OffsetBody"", ""Mesh"" {
        GeometryVersion: 124
        Vertices: *24 { a: -40,30,-20,40,30,-20,40,230,-20,-40,230,-20,-40,30,20,40,30,20,40,230,20,-40,230,20 }
        PolygonVertexIndex: *24 { a: 0,3,2,-2,4,5,6,-8,0,1,5,-5,3,7,6,-3,0,4,7,-4,1,2,6,-6 }
        Layer: 0 { Version: 100 }
    }
    Model: 2000, ""Model::OffsetBody"", ""Mesh"" {
        Version: 232
        Properties70: {
            P: ""Lcl Translation"", ""Lcl Translation"", """", ""A"",20,0,0
            P: ""Lcl Rotation"", ""Lcl Rotation"", """", ""A"",0,90,0
            P: ""Lcl Scaling"", ""Lcl Scaling"", """", ""A"",1,1,1
        }
        Shading: T
        Culling: ""CullingOff""
    }
}
Connections: { C: ""OO"",1000,2000
    C: ""OO"",2000,0
}
", new UTF8Encoding(false));
            NormalizeFbx(fbxPath);
            AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbxPath);
            importer.importAnimation = false; importer.importNormals = ModelImporterNormals.Calculate; importer.SaveAndReimport();
            assets = ScriptableObject.CreateInstance<AnimalVisualTestAssets>();
            assets.ImportedFbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            assets.WalkOnlyController = CreateController("WalkOnly", false, false);
            assets.MappedController = CreateController("Mapped", true, false);
            assets.WrongTypesController = CreateController("WrongTypes", false, true);
            var model = new GameObject("PhysicsModel");
            var body = model.AddComponent<Rigidbody>(); body.mass = 47;
            model.AddComponent<BoxCollider>();
            var rendered = GameObject.CreatePrimitive(PrimitiveType.Cube); rendered.name = "AnimatedBody"; rendered.transform.SetParent(model.transform, false);
            rendered.transform.localPosition = new Vector3(.3f, 2f, .2f); rendered.transform.localScale = new Vector3(.8f, 4f, .7f);
            var nested = new GameObject("InactiveRagdoll"); nested.transform.SetParent(model.transform, false);
            var nestedBody = nested.AddComponent<Rigidbody>(); nestedBody.mass = 19; nested.AddComponent<CapsuleCollider>();
            nested.AddComponent<FixedJoint>().connectedBody = body; nested.SetActive(false);
            var animator = model.AddComponent<Animator>(); animator.runtimeAnimatorController = assets.WalkOnlyController; animator.applyRootMotion = true;
            assets.PhysicsModel = PrefabUtility.SaveAsPrefabAsset(model, Folder + "/PhysicsModel.prefab"); UnityEngine.Object.DestroyImmediate(model);
            assets.SkinnedModel = CreateSkinned();
            var character = PrefabUtility.LoadPrefabContents(AnimalVisualAuthoring.CharacterFolder + "/Animal_Panda.prefab");
            var swapper = character.GetComponent<AnimalModelSwapper>(); swapper.ModelPrefab = assets.PhysicsModel; swapper.TargetHeight = 1.6f; swapper.ApplyModel();
            assets.AuthoredCharacter = PrefabUtility.SaveAsPrefabAsset(character, Folder + "/AuthoredCharacter.prefab");
            PrefabUtility.UnloadPrefabContents(character);
            AssetDatabase.CreateAsset(assets, resourcePath); AssetDatabase.SaveAssets(); return assets;
        }
        private static RuntimeAnimatorController CreateController(string name, bool mapped, bool wrong)
        {
            var controller = AnimatorController.CreateAnimatorControllerAtPath(Folder + "/" + name + ".controller");
            var clip = new AnimationClip { name = name + "Walk" };
            clip.SetCurve("AnimatedBody", typeof(Transform), "localPosition.y", AnimationCurve.EaseInOut(0, 2, 1, 2.02f));
            var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = true; AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, Folder + "/" + name + "Walk.anim");
            var machine = controller.layers[0].stateMachine; var walk = machine.AddState("WalkOnly"); walk.motion = clip; machine.defaultState = walk;
            if (wrong)
            {
                controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Bool);
                controller.AddParameter("Attack", AnimatorControllerParameterType.Float); controller.AddParameter("Hit", AnimatorControllerParameterType.Bool);
            }
            if (mapped)
            {
                controller.AddParameter("Velocity", AnimatorControllerParameterType.Float); controller.AddParameter("Smack", AnimatorControllerParameterType.Trigger);
                controller.AddParameter("Ouch", AnimatorControllerParameterType.Trigger); controller.AddParameter("Sleeping", AnimatorControllerParameterType.Bool); controller.AddParameter("Flat", AnimatorControllerParameterType.Bool);
                var attack = machine.AddState("Attack"); attack.motion = clip;
                var attackIn = walk.AddTransition(attack); attackIn.hasExitTime = false; attackIn.duration = 0; attackIn.AddCondition(AnimatorConditionMode.If, 0, "Smack");
                var attackOut = attack.AddTransition(walk); attackOut.hasExitTime = true; attackOut.exitTime = 1f; attackOut.duration = 0;
                var hit = machine.AddState("Hit"); hit.motion = clip;
                var hitIn = machine.AddAnyStateTransition(hit); hitIn.hasExitTime = false; hitIn.duration = 0; hitIn.canTransitionToSelf = false; hitIn.AddCondition(AnimatorConditionMode.If, 0, "Ouch");
                var hitOut = hit.AddTransition(walk); hitOut.hasExitTime = true; hitOut.exitTime = 1f; hitOut.duration = 0;
            }
            return controller;
        }
        private static void NormalizeFbx(string path)
        {
            // FBX ASCII property/array records begin on their own lines.
            var text = File.ReadAllText(path);
            if (text.Contains("{ ")) File.WriteAllText(path, text.Replace("{ ", "{\n").Replace(" }", "\n}"), new UTF8Encoding(false));
        }
        private static GameObject CreateSkinned()
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); var mesh = UnityEngine.Object.Instantiate(cube.GetComponent<MeshFilter>().sharedMesh); UnityEngine.Object.DestroyImmediate(cube);
            mesh.name = "SingleBoneSkin";
            var model = new GameObject("SkinnedModel"); var bone = new GameObject("Bone").transform; bone.SetParent(model.transform, false);
            var rendered = new GameObject("Skin"); rendered.transform.SetParent(model.transform, false); rendered.transform.localPosition = Vector3.up;
            var weights = new BoneWeight[mesh.vertexCount]; for (int i = 0; i < weights.Length; i++) weights[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1 };
            mesh.boneWeights = weights; mesh.bindposes = new[] { bone.worldToLocalMatrix * rendered.transform.localToWorldMatrix };
            AssetDatabase.CreateAsset(mesh, Folder + "/SingleBoneSkin.asset");
            var renderer = rendered.AddComponent<SkinnedMeshRenderer>(); renderer.sharedMesh = mesh; renderer.bones = new[] { bone }; renderer.rootBone = bone;
            renderer.localBounds = mesh.bounds; renderer.updateWhenOffscreen = true;
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/GameAssets/Materials/Disc.mat");
            var prefab = PrefabUtility.SaveAsPrefabAsset(model, Folder + "/SkinnedModel.prefab"); UnityEngine.Object.DestroyImmediate(model); return prefab;
        }
        private static void VerifyPreview(AnimalVisualTestAssets assets)
        {
            Checks.Clear(); var root = new GameObject("EditorPreviewVerification");
            try
            {
                Check(assets.ImportedFbx && assets.ImportedFbx.GetComponentsInChildren<Renderer>(true).Length > 0, "Real FBX imports through Unity ModelImporter");
                var collider = root.AddComponent<CapsuleCollider>(); collider.height = 1.7f; collider.radius = .72f;
                var body = root.AddComponent<Rigidbody>(); body.mass = 3; body.constraints = RigidbodyConstraints.FreezeRotation;
                root.transform.position = Vector3.up * .86f;
                var swapper = root.AddComponent<AnimalModelSwapper>(); var rig = root.GetComponent<AnimalVisualRig>();
                var beforePosition = root.transform.position; int bodyId = body.GetInstanceID(), colliderId = collider.GetInstanceID();
                swapper.ModelPrefab = assets.ImportedFbx; swapper.TargetHeight = 1.6f; swapper.ApplyModelPreview();
                Check(root.transform.localScale == Vector3.one && root.transform.position == beforePosition && body.GetInstanceID() == bodyId && collider.GetInstanceID() == colliderId && body.mass == 3 && collider.height == 1.7f && collider.radius == .72f,
                    "Edit-mode preview preserves root transform, Rigidbody and primary collider");
                Check(rig.VisualRoot.parent == root.transform && rig.HeadAnchor.parent == root.transform && rig.HandAnchor.parent == root.transform && rig.CarryAnchor.parent == root.transform,
                    "VisualRoot and all three anchors are isolated direct children of the physics root");
                Check(Mathf.Abs(swapper.FittedBounds.size.y - 1.6f) < .005f && Mathf.Abs(swapper.FittedBounds.min.y) < .005f,
                    "FBX auto-fit achieves 1.6m height and VisualRoot Y=0 feet in edit mode");
                Check(Mathf.Abs(rig.VisualRoot.TransformPoint(new Vector3(0, swapper.FittedBounds.min.y, 0)).y) < .005f, "Centered physics root still places preview feet on world ground");
                Check(rig.VisualRoot.InverseTransformPoint(rig.HeadAnchor.position).y > swapper.FittedBounds.max.y, "Auto-fit places HeadAnchor above the fitted head");
                var hand = rig.HandAnchor.localPosition; var carry = rig.CarryAnchor.localPosition;
                swapper.RotationOffset = new Vector3(0, 180, 0); swapper.UniformScale = 1.25f; swapper.PositionOffset = new Vector3(.1f, .05f, -.1f); swapper.ApplyModelPreview();
                Check(Mathf.Abs(swapper.FittedBounds.size.y - 2f) < .005f && Mathf.Abs(swapper.FittedBounds.min.y - .05f) < .005f,
                    "UniformScale and PositionOffset remain usable on top of automatic fitting");
                Check(Quaternion.Angle(rig.VisualRoot.GetChild(0).localRotation, Quaternion.Euler(0, 180, 0)) < .01f && rig.HandAnchor.localPosition == hand && rig.CarryAnchor.localPosition == carry,
                    "Orientation correction does not move hand/carry gameplay anchors");
                swapper.ModelPrefab = assets.PhysicsModel; swapper.PositionOffset = Vector3.zero; swapper.RotationOffset = Vector3.zero; swapper.UniformScale = 1; swapper.ApplyModelPreview();
                Check(swapper.ModelInstance.GetComponentsInChildren<Collider>(true).Length == 0 && swapper.ModelInstance.GetComponentsInChildren<Rigidbody>(true).Length == 0 && swapper.ModelInstance.GetComponentsInChildren<Joint>(true).Length == 0,
                    "Edit preview strips active and inactive model ragdoll physics");
                Check(assets.PhysicsModel.GetComponentsInChildren<Collider>(true).Length > 0 && assets.PhysicsModel.GetComponentsInChildren<Rigidbody>(true).Length == 2,
                    "Source model prefab physics components are left untouched");
                Check(swapper.CachedAnimator && !swapper.CachedAnimator.applyRootMotion, "Nested Animator is cached with root motion disabled");
                swapper.ModelPrefab = assets.SkinnedModel; swapper.ApplyModelPreview();
                Check(Mathf.Abs(swapper.FittedBounds.size.y - 1.6f) < .01f && Mathf.Abs(swapper.FittedBounds.min.y) < .01f, "SkinnedMeshRenderer models also auto-fit to height and ground");
                swapper.ModelPrefab = assets.ImportedFbx; swapper.ApplyModelPreview(); swapper.ApplyModelPreview();
                Check(rig.VisualRoot.childCount == 1 && root.GetComponents<Rigidbody>().Length == 1 && root.GetComponents<Collider>().Length == 1,
                    "Repeated preview replaces previous model without duplicates or extra physics");
                var catalog = AssetDatabase.LoadAssetAtPath<AnimalVisualCatalog>(AnimalVisualAuthoring.CatalogPath);
                Check(catalog.FindPrefab(1001) && catalog.FindPrefab(1003) && assets.AuthoredCharacter.GetComponent<AnimalModelSwapper>().ModelPrefab == assets.PhysicsModel,
                    "Saved editable character prefabs persist their chosen model and are available to the runtime catalog");
                WriteReport(true, "");
            }
            catch (Exception exception) { WriteReport(false, exception.ToString()); throw; }
            finally { UnityEngine.Object.DestroyImmediate(root); UnityEditor.Undo.ClearAll(); }
        }
        private static void WriteReport(bool passed, string error) => File.WriteAllText("Artifacts/visual-editor-result.json", JsonUtility.ToJson(new Report { passed = passed, error = error, checks = Checks.ToArray() }, true));
    }
}
