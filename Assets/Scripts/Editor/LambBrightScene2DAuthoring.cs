#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Editor
{
    [InitializeOnLoad]
    public static class LambBrightScene2DAuthoring
    {
        private const string SceneFolder = "Assets/GameAssets/Paper/LambScene";
        private const string PropsFolder = SceneFolder + "/Props";
        private const string FloorTexPath = SceneFolder + "/Arena_Floor_LambBright.png";
        private const string WallTexPath = SceneFolder + "/Arena_Wall_LambBright.png";
        private const string SkyDomeTexPath = SceneFolder + "/Arena_SkyDome_Equirect.png";
        private const string SkySphereMeshPath = SceneFolder + "/LambSkyDomeSphereMesh.asset";
        private const string SkySphereMatPath = SceneFolder + "/LambSkyDomeSphere.mat";
        private const string SkyboxMatPath = SceneFolder + "/LambSkyboxPanoramic.mat";
        private const string MarkerPath = SceneFolder + "/bright_scene_v6_applied.txt";
        private const string TargetScenePath = "Assets/Scenes/Phase1Greybox.unity";

        static LambBrightScene2DAuthoring()
        {
            EditorApplication.delayCall += EnsureAppliedOnce;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                EditorApplication.delayCall += EnsureAppliedOnce;
        }

        private static void EnsureAppliedOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(MarkerPath)) return;
            if (!File.Exists(FloorTexPath) || !File.Exists(WallTexPath) || !File.Exists(SkyDomeTexPath)) return;
            if (SceneManager.GetActiveScene().path != TargetScenePath) return;
            ApplyBright2DScene();
        }

        [MenuItem("ArenaAnimals/Lamb Style/Apply Bright 2D Arena Scene")]
        public static void ApplyBright2DScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("应用 2D 明亮场景", "请先退出 Play 模式再应用 2D 明亮场景贴图！", "好的");
                return;
            }
            if (!File.Exists(FloorTexPath) || !File.Exists(WallTexPath))
            {
                Debug.LogWarning("[LambBrightScene2DAuthoring] Missing floor/wall PNGs in " + SceneFolder);
                return;
            }

            AssetDatabase.Refresh();
            ConfigureTexture(FloorTexPath, TextureWrapMode.Clamp, TextureWrapMode.Clamp, false, 2048);
            ConfigureTexture(WallTexPath, TextureWrapMode.Repeat, TextureWrapMode.Clamp, false, 2048);
            if (File.Exists(SkyDomeTexPath))
                ConfigureTexture(SkyDomeTexPath, TextureWrapMode.Repeat, TextureWrapMode.Clamp, false, 2048);

            string[] propNames = { "Prop_Tree", "Prop_Lantern", "Prop_Fence", "Prop_Mushroom", "Prop_WatermelonStand", "Prop_Trophy" };
            var propTextures = new Texture2D[propNames.Length];
            for (int i = 0; i < propNames.Length; i++)
            {
                string pPath = PropsFolder + "/" + propNames[i] + ".png";
                if (!File.Exists(pPath)) continue;
                ConfigureTexture(pPath, TextureWrapMode.Clamp, TextureWrapMode.Clamp, true, 1024);
                propTextures[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(pPath);
            }

            var floorTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FloorTexPath);
            var wallTex = AssetDatabase.LoadAssetAtPath<Texture2D>(WallTexPath);
            var skyDomeTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SkyDomeTexPath);
            if (!floorTex || !wallTex) return;

            SyncWallMaterial("Assets/GameAssets/Materials/ArenaWall.mat", wallTex);
            SyncWallMaterial("Assets/Resources/ArenaWallCameraFade.mat", wallTex);

            var scene = SceneManager.GetActiveScene();
            if (scene.path == TargetScenePath)
            {
                ApplyToOpenScene(floorTex, wallTex, skyDomeTex, propTextures);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            File.WriteAllText(MarkerPath, "bright_scene_v6_inside_out_skydome_sphere");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            SceneView.RepaintAll();
            Debug.Log("[LambBrightScene2DAuthoring] Applied seamless 360° Sky Dome Sphere + Panoramic Skybox + Tucked 2D Props!");
        }

        private static void ConfigureTexture(string assetPath, TextureWrapMode wrapU, TextureWrapMode wrapV, bool alphaTransparency, int maxSize)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (!importer) return;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = alphaTransparency;
            importer.alphaSource = alphaTransparency ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.wrapModeU = wrapU;
            importer.wrapModeV = wrapV;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 8;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = maxSize;
            importer.SaveAndReimport();
        }

        private static void SyncWallMaterial(string matPath, Texture2D wallTex)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat) return;
            var warmWall = new Color(0.92f, 0.90f, 0.87f, 1f);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", wallTex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", wallTex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", warmWall);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", warmWall);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.05f);
            EditorUtility.SetDirty(mat);
        }

        private static Mesh GetOrCreateInsideOutSkySphereMesh()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(SkySphereMeshPath);
            if (!mesh)
            {
                mesh = new Mesh { name = "LambSkyDomeSphereMesh" };
                AssetDatabase.CreateAsset(mesh, SkySphereMeshPath);
            }
            const int lonSegs = 64;
            const int latSegs = 32;
            const float radius = 85f;

            var verts = new Vector3[(lonSegs + 1) * (latSegs + 1)];
            var uvs = new Vector2[verts.Length];
            var normals = new Vector3[verts.Length];
            var tris = new int[lonSegs * latSegs * 6];

            int idx = 0;
            for (int y = 0; y <= latSegs; y++)
            {
                // v=0 -> south pole (-90 deg), v=0.5 -> equator (0 deg), v=1 -> north pole (+90 deg)
                float v = y / (float)latSegs;
                float lat = (v - 0.5f) * Mathf.PI;
                float cosLat = Mathf.Cos(lat);
                float sinLat = Mathf.Sin(lat);

                for (int x = 0; x <= lonSegs; x++)
                {
                    float u = x / (float)lonSegs;
                    float lon = u * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Sin(lon) * cosLat, sinLat, Mathf.Cos(lon) * cosLat);
                    verts[idx] = dir * radius;
                    normals[idx] = -dir; // inward-facing normals
                    uvs[idx] = new Vector2(u, v);
                    idx++;
                }
            }

            int ti = 0;
            int stride = lonSegs + 1;
            for (int y = 0; y < latSegs; y++)
            {
                for (int x = 0; x < lonSegs; x++)
                {
                    int bl = y * stride + x;
                    int tl = (y + 1) * stride + x;
                    int br = bl + 1;
                    int tr = tl + 1;
                    // Clockwise winding when viewed from INSIDE the sphere!
                    tris[ti++] = bl;
                    tris[ti++] = tl;
                    tris[ti++] = br;
                    tris[ti++] = br;
                    tris[ti++] = tl;
                    tris[ti++] = tr;
                }
            }

            mesh.Clear();
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.normals = normals;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Material GetOrCreateSkySphereMaterial(Texture2D skyTex)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SkySphereMatPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) shader = Shader.Find("Unlit/Texture");
            if (!shader) shader = Shader.Find("Sprites/Default");
            if (!mat)
            {
                mat = new Material(shader) { name = "LambSkyDomeSphere" };
                AssetDatabase.CreateAsset(mat, SkySphereMatPath);
            }
            else if (shader && mat.shader != shader)
            {
                mat.shader = shader;
            }
            var tint = new Color(0.96f, 0.97f, 0.97f, 1f);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", skyTex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", skyTex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreatePanoramicSkybox(Texture2D skyTex)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMatPath);
            Shader shader = Shader.Find("Skybox/Panoramic");
            if (!shader) return null;
            if (!mat)
            {
                mat = new Material(shader) { name = "LambSkyboxPanoramic" };
                AssetDatabase.CreateAsset(mat, SkyboxMatPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            mat.SetTexture("_MainTex", skyTex);
            if (mat.HasProperty("_Tint")) mat.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 1f));
            if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", 1.0f);
            if (mat.HasProperty("_ImageType")) mat.SetFloat("_ImageType", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ApplyToOpenScene(Texture2D floorTex, Texture2D wallTex, Texture2D skyDomeTex, Texture2D[] propTextures)
        {
            Phase1SceneHierarchyOrganizer.EnsureTagsAndLayers();
            var artworkRoot = GameObject.Find("PaperSceneArtwork");
            if (!artworkRoot) artworkRoot = new GameObject("PaperSceneArtwork");
            artworkRoot.transform.SetParent(ArenaAnimals.Core.ArenaSceneLayers.FindOrCreateSceneContainer(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),ArenaAnimals.Core.ArenaSceneLayers.EnvironmentContainer),true);

            // Remove old cylinder + flat green meadow ring so there is ZERO hard horizontal seam!
            var oldMeadow = artworkRoot.transform.Find("LambOuterMeadow2D");
            if (oldMeadow) Object.DestroyImmediate(oldMeadow.gameObject);
            var oldCyl = artworkRoot.transform.Find("LambSkyBackdrop2D");
            if (oldCyl) Object.DestroyImmediate(oldCyl.gameObject);

            // 1. Directional Light = 0.3f
            var mainLightObj = GameObject.Find("主光源");
            Light dirLight = mainLightObj ? mainLightObj.GetComponent<Light>() : null;
            if (!dirLight)
            {
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional) { dirLight = l; break; }
            }
            if (dirLight)
            {
                dirLight.intensity = 0.3f;
                dirLight.color = new Color(1.0f, 0.97f, 0.90f, 1f);
                dirLight.shadowStrength = 0.48f;
                EditorUtility.SetDirty(dirLight);
            }

            // 2. Balanced floor & wall tint under 0.3f light
            var style = artworkRoot.GetComponent<PaperArenaSurfaceStyle>();
            if (!style) style = Object.FindFirstObjectByType<PaperArenaSurfaceStyle>();
            if (style)
            {
                style.GroundTexture = floorTex;
                style.WallTexture = wallTex;
                style.GroundTiling = Vector2.one;
                style.WallTiling = Vector2.one;
                style.GroundTint = new Color(0.84f, 0.82f, 0.79f, 1f);
                style.WallTint = new Color(0.92f, 0.90f, 0.87f, 1f);
                style.ApplyTextures();
                EditorUtility.SetDirty(style);
            }

            // 3. Tuck 2D PaperSceneProp standees snugly right behind the wooden arena fence (no floating bases!)
            int[] ringPattern = { 0, 1, 3, 4, 0, 2, 5, 1, 0, 3, 2, 1 };
            float[] heights = { 4.4f, 3.6f, 2.2f, 2.6f, 3.1f, 3.2f };
            for (int i = 0; i < ringPattern.Length; i++)
            {
                int pIdx = ringPattern[i];
                var tex = (propTextures != null && pIdx < propTextures.Length) ? propTextures[pIdx] : null;
                if (!tex) continue;

                string propName = "StorybookProp_" + i;
                var node = artworkRoot.transform.Find(propName);
                GameObject go;
                if (!node)
                {
                    go = new GameObject(propName);
                    go.transform.SetParent(artworkRoot.transform, false);
                }
                else go = node.gameObject;

                float angle = i * (360f / ringPattern.Length) * Mathf.Deg2Rad;
                var radial = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                // Snugly nestled behind the 14.3m wooden fence so every standee looks naturally grounded!
                float dist = (pIdx == 0) ? 15.6f : (pIdx == 4 || pIdx == 5) ? 15.2f : 14.9f;
                go.transform.position = new Vector3(radial.x * dist, -0.35f, radial.z * dist);
                go.transform.rotation = Quaternion.LookRotation(-radial);

                var prop = go.GetComponent<PaperSceneProp>();
                if (!prop) prop = go.AddComponent<PaperSceneProp>();
                prop.DecorationTexture = tex;
                prop.FaceCamera = false;
                float h = heights[pIdx];
                float aspect = tex.height > 0 ? (tex.width / (float)tex.height) : 1f;
                prop.Height = h;
                prop.Width = h * aspect;
                prop.ApplyPreview();
                EditorUtility.SetDirty(prop);
            }

            // 4. Seamless 360° Inside-Out Sky Dome Sphere + Matching Unity Panoramic Skybox!
            if (skyDomeTex)
            {
                var domeNode = artworkRoot.transform.Find("LambSkyDomeSphere");
                GameObject domeGo = domeNode ? domeNode.gameObject : new GameObject("LambSkyDomeSphere");
                if (!domeNode) domeGo.transform.SetParent(artworkRoot.transform, false);
                domeGo.transform.localPosition = Vector3.zero;
                domeGo.transform.localRotation = Quaternion.identity;
                domeGo.transform.localScale = Vector3.one;

                var mf = domeGo.GetComponent<MeshFilter>();
                if (!mf) mf = domeGo.AddComponent<MeshFilter>();
                var mr = domeGo.GetComponent<MeshRenderer>();
                if (!mr) mr = domeGo.AddComponent<MeshRenderer>();
                mf.sharedMesh = GetOrCreateInsideOutSkySphereMesh();
                mr.sharedMaterial = GetOrCreateSkySphereMaterial(skyDomeTex);
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                EditorUtility.SetDirty(domeGo);

                var skyboxMat = GetOrCreatePanoramicSkybox(skyDomeTex);
                if (skyboxMat) RenderSettings.skybox = skyboxMat;
            }

            // 5. Camera renders matching panoramic skybox cleanly (zero seam anywhere!)
            var cam = Camera.main;
            if (cam)
            {
                cam.clearFlags = RenderSettings.skybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.46f, 0.78f, 0.96f, 1f);
                EditorUtility.SetDirty(cam);
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.66f, 0.68f, 0.70f, 1f);
            Phase1SceneHierarchyOrganizer.OrganizeScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
    }
}
#endif
