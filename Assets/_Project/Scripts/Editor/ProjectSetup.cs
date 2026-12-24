using System.IO;
using SwordAndSpirit.Game;
using SwordAndSpirit.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SwordAndSpirit.Editor
{
    /// <summary>
    /// Creates the renderer settings, materials and daylight scene the first time the project opens.
    /// The results are ordinary assets: commit them, and edit them by hand from then on.
    /// </summary>
    static class ProjectSetup
    {
        const string Root = "Assets/_Project/", Settings = Root + "Settings/", Materials = Root + "Art/Materials/";
        internal const string ScenePath = Root + "Scenes/Arena_Daylight.unity";

        [InitializeOnLoadMethod]
        static void OnFirstOpen()
        {
            if (Application.isBatchMode || File.Exists(ScenePath)) { return; }
            EditorApplication.delayCall += () => { if (!File.Exists(ScenePath)) { Build(); } };
        }

        // New models and pictures added to the ArtSet class find their files by name: "spellBook" loads SpellBook.partmesh, "spellPages" loads SpellPages.png.
        [InitializeOnLoadMethod]
        static void FillNewModels() { if (!Application.isBatchMode) { EditorApplication.delayCall += FillModels; } }

        static void FillModels()
        {
            var art = AssetDatabase.LoadAssetAtPath<ArtSet>(Settings + "DaylightArt.asset"); if (art == null) { return; }
            var data = new SerializedObject(art); bool changed = false;
            foreach (System.Reflection.FieldInfo field in typeof(ArtSet).GetFields())
            {
                if (field.FieldType != typeof(Mesh) && field.FieldType != typeof(Texture2D)) { continue; }
                SerializedProperty slot = data.FindProperty(field.Name); if (slot.objectReferenceValue != null) { continue; }
                string file = char.ToUpperInvariant(field.Name[0]) + field.Name.Substring(1); slot.objectReferenceValue = field.FieldType == typeof(Mesh) ? Model(file) : (Object)AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/Textures/" + file + ".png"); changed = true;
            }
            if (!changed) { return; }
            data.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
        }

        [MenuItem("The Sword and The Spirit/Rebuild Daylight Scene")]
        static void Rebuild()
        {
            if (EditorUtility.DisplayDialog("Rebuild the daylight scene?", "This replaces Arena_Daylight and its materials, including changes made by hand.", "Rebuild", "Cancel")) { Build(); }
        }

        static void Build()
        {
            foreach (string folder in new[] { "Art/Materials", "Settings", "Scenes" }) { Directory.CreateDirectory(Root + folder); }
            AssetDatabase.Refresh();
            PlayerSettings.productName = "The Sword & The Spirit";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            SetUpRenderer();
            MakeVolumeProfile();
            MakeArtSet();
            AssetDatabase.SaveAssets();
            MakeScene();
            AssetDatabase.SaveAssets();
            Debug.Log("The Sword & The Spirit: daylight scene is ready. Press Play.");
        }

        static void SetUpRenderer()
        {
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            Save(renderer, Settings + "Renderer.asset");

            UniversalRenderPipelineAsset pipeline = UniversalRenderPipelineAsset.Create(renderer);
            pipeline.supportsHDR = true;
            pipeline.msaaSampleCount = 4;
            pipeline.shadowDistance = 48f;
            pipeline.shadowCascadeCount = 2;
            Save(pipeline, Settings + "RenderPipeline.asset");
            var hidden = new SerializedObject(pipeline);
            SerializedProperty soft = hidden.FindProperty("m_SoftShadowsSupported");
            if (soft != null) { soft.boolValue = true; hidden.ApplyModifiedPropertiesWithoutUndo(); }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int level = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = pipeline; }
            QualitySettings.SetQualityLevel(level, false);
        }

        static void MakeVolumeProfile()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Save(profile, Settings + "DaylightLook.asset");
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(0.95f); bloom.intensity.Override(0.55f); bloom.scatter.Override(0.62f); bloom.downscale.Override(BloomDownscaleMode.Quarter); bloom.maxIterations.Override(5);
            var vignette = profile.Add<Vignette>();
            vignette.color.Override(new Color(0.30f, 0.16f, 0.24f)); vignette.intensity.Override(0.20f); vignette.smoothness.Override(0.6f);
            AssetDatabase.AddObjectToAsset(bloom, profile); AssetDatabase.AddObjectToAsset(vignette, profile);
            EditorUtility.SetDirty(profile);
        }

        static void MakeArtSet()
        {
            Texture3D noise = MakeNoise();
            Texture face = AssetDatabase.LoadAssetAtPath<Texture>(Root + "Art/Textures/Face_Swordsman.png"), sky = AssetDatabase.LoadAssetAtPath<Texture>(Root + "Art/Textures/Sky_Daylight.png");
            var art = ScriptableObject.CreateInstance<ArtSet>();

            art.character = Toon("Character", noise, 0f, 1.3f); art.character.SetTexture("_FaceTex", face);
            art.prop = Toon("Prop", noise, 0f, 1.1f);
            art.stone = Toon("Stone", noise, 1f, 0f);
            art.floor = Toon("Paving", noise, 2f, 0f);
            art.bannerCloth = Toon("Banner", noise, 0f, 0f); art.bannerCloth.SetFloat("_Sway", 1f); art.bannerCloth.SetFloat("_Rim", 0f);
            art.sky = new Material(Shader.Find("SwordAndSpirit/Painted Sky")); art.sky.SetTexture("_MainTex", sky); Save(art.sky, Materials + "Sky_Daylight.mat");
            art.effects = new Material(Shader.Find("SwordAndSpirit/Painted Effects")); art.effects.SetTexture("_Noise", noise); Save(art.effects, Materials + "Effects.mat");

            art.torso = Model("Torso"); art.head = Model("Head"); art.upperArm = Model("UpperArm"); art.forearm = Model("Forearm");
            art.thigh = Model("Thigh"); art.shin = Model("Shin"); art.boot = Model("Boot"); // the rest are found by name, in FillModels
            art.sandbag = Model("Sandbag"); art.rope = Model("Rope"); art.banner = Model("Banner");
            art.wallTall = Model("WallTall"); art.wallLow = Model("WallLow"); art.rubble = Model("Rubble");
            Mesh a = Model("PillarTallA"), b = Model("PillarTallB"), c = Model("PillarBrokenA"), d = Model("PillarBrokenB");
            art.pillars = new[] { a, d, b, c, a, d, b, a };
            Save(art, Settings + "DaylightArt.asset");
        }

        static Material Toon(string name, Texture noise, float surface, float outline)
        {
            var material = new Material(Shader.Find("SwordAndSpirit/Painted Toon"));
            material.SetTexture("_Noise", noise); material.SetFloat("_Surface", surface); material.SetFloat("_Outline", outline);
            Save(material, Materials + name + ".mat");
            return material;
        }

        static Mesh Model(string name)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Art/Models/" + name + ".partmesh");
            if (mesh == null) { Debug.LogError("Missing model: " + name); }
            return mesh;
        }

        static Texture3D MakeNoise()
        {
            const int Size = 32;
            var noise = new Texture3D(Size, Size, Size, TextureFormat.R8, true) { name = "BrushNoise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            var random = new System.Random(20); var values = new byte[Size * Size * Size];
            random.NextBytes(values);
            noise.SetPixelData(values, 0); noise.Apply(true);
            Save(noise, Root + "Art/Textures/BrushNoise.asset");
            return noise;
        }

        static void MakeScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Load these after the new scene opens: opening one unloads assets nothing uses yet.
            var art = AssetDatabase.LoadAssetAtPath<ArtSet>(Settings + "DaylightArt.asset");
            var glow = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Settings + "DaylightLook.asset");

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 1f; sun.intensity = 1f;
            sun.shadowBias = 0.02f; sun.shadowNormalBias = 0.25f;
            // Matches the sun painted in Sky_Daylight.png: 115 degrees to the left of north, 39 degrees up.
            sun.transform.rotation = Quaternion.LookRotation(-(Quaternion.Euler(0f, -114.6f, 0f) * Quaternion.Euler(-39f, 0f, 0f) * Vector3.forward));
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.skybox = null; RenderSettings.sun = sun;

            var camera = new GameObject("Camera", typeof(AudioListener)).AddComponent<Camera>();
            camera.tag = "MainCamera"; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.97f, 0.87f, 0.75f);
            camera.nearClipPlane = 0.08f; camera.farClipPlane = 260f;
            camera.transform.position = new Vector3(0.7f, 2.6f, -9f);
            UniversalAdditionalCameraData extra = camera.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing = true;

            var volume = new GameObject("Daylight look").AddComponent<Volume>();
            volume.isGlobal = true; volume.sharedProfile = glow;

            var duel = new GameObject("Duel", typeof(AudioSource), typeof(SwordAudio), typeof(DuelController), typeof(DuelHud));
            Set(duel.GetComponent<SwordAudio>(), "swing", AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/SwordSwing.wav"));
            Set(duel.GetComponent<DuelController>(), "art", art);
            Set(duel.GetComponent<DuelController>(), "view", camera);
            Set(duel.GetComponent<DuelController>(), "sound", duel.GetComponent<SwordAudio>());

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void Set(Object target, string field, Object value)
        {
            var data = new SerializedObject(target);
            data.FindProperty(field).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Save(Object asset, string path)
        {
            if (File.Exists(path)) { AssetDatabase.DeleteAsset(path); }
            AssetDatabase.CreateAsset(asset, path);
        }
    }
}
