// Builds the SKS needle bayonet's AssetBundle in the EFT SDK (C:\Users\User\EscapeFromTarkov-SDK, Unity 2022.3.43f1).
// The source lives in the Fix Bayonets repository (tools/unity); a copy goes to the SDK's Assets/FixBayonets/Editor.
//
// Batch mode (the project must not be open in the editor):
//   Unity.exe -batchmode -quit -projectPath C:\Users\User\EscapeFromTarkov-SDK
//     -executeMethod FixBayonetsSksBuilder.Build -logFile <log>
// Inputs from the repository's assets_private (environment variable FIXBAYONETS_ASSETS overrides the folder):
//   blender/sks_bayonet_mesh.json  (tools/export_bayonet_mesh.py: the mesh in the barrel anchor's space, Unity axes)
//   sks_texture_eft/main.png, gloss.png, normal.png  (tools/convert_pbr_textures.py)
// Output: AssetBundles/FixBayonets/fixbayonets_sks_needle.bundle in the SDK project.
//
// The prefab is the SDK's melee example "Penetrator" (container with WeaponPrefab, the knife model with its rig), copied
// to Assets/FixBayonets/SKSBayonet; nothing else in the SDK is touched. In the copy, bone_mele gets the 6Kh5's rest pose
// in the model (the client's BayonetPin and offsets.json assume it), the example's meshes are removed, and the
// bayonet mesh hangs under bone_mele at zero, so in game the mesh sits in the anchor's space as the user placed it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class FixBayonetsSksBuilder
{
    private const string Folder = "Assets/FixBayonets/SKSBayonet";
    private const string Example = "Assets/Examples/Weapons/ExampleWeapon/Melee/Penetrator/Container";
    private const string Name = "weapon_fixbayonets_sks_needle";
    public const string BundleName = "fixbayonets_sks_needle.bundle";
    private const string OutputFolder = "AssetBundles/FixBayonets";
    private const string ShaderName = "p0/Reflective/Bumped Specular SMap";

    // The exported mesh is in the barrel anchor's space; in the prefab it is laid like the 6Kh5's blade (tip +z, ring side
    // -y, centred where the 6Kh5's blade is), so the game's icon and inspect cameras, set from the 6Kh5's preview, frame it
    // the same way. offsets.json for the SKS barrels undoes this (computed with the same numbers).
    private static readonly Matrix4x4 AnchorToMesh = new Matrix4x4(
        new Vector4(-1f, 0f, 0f, 0f), new Vector4(0f, 0f, -1f, 0f), new Vector4(0f, -1f, 0f, 0f), new Vector4(0.00067f, -0.02176f, -0.05290f, 1f));

    // The 6Kh5's PreviewPivot (its container in the game's files): the inspect window's pivot and the icon's camera.
    private static readonly Vector3 PreviewPosition = new Vector3(0.21631f, -0.10168f, 0.37488f);
    private static readonly Quaternion PreviewRotation = new Quaternion(0.55492532f, -0.33059204f, 0.46204928f, -0.60768193f);
    private static readonly Vector3 IconPosition = new Vector3(-0.003f, -0.004f, 0f);
    // The 6Kh5's icon turn, then 180 degrees about the view axis (ring up), then 180 degrees about the vertical (tip left,
    // as rifles' muzzles point in their icons): what the user asked for, seen in game step by step.
    private static readonly Quaternion IconRotation = new Quaternion(0.56990939f, -0.45467669f, -0.37683254f, -0.57137519f);
    private const float IconBoundsScale = 0.885f;

    // bone_mele's rest pose in the 6Kh5's and ER Fulcrum's model (tools/rest_pose.py).
    private static readonly Vector3 BladePosition = new Vector3(0.20872f, -0.08481f, 0.37484f);
    private static readonly Quaternion BladeRotation = new Quaternion(-0.71374f, -0.19983f, 0.05439f, 0.66909f);

    public static void Build()
    {
        string assets = Environment.GetEnvironmentVariable("FIXBAYONETS_ASSETS") ?? @"D:\spt_vaib_mods\Fix_bayonets\assets_private";
        Directory.CreateDirectory(Folder + "/Textures");

        // Textures.
        foreach (string file in new[] { "main.png", "gloss.png", "normal.png" })
        {
            File.Copy(Path.Combine(assets, "sks_texture_eft", file), Path.Combine(Folder, "Textures", "sks_needle_" + file), overwrite: true);
        }
        AssetDatabase.Refresh();
        Texture2D main = ImportTexture("main", srgb: true, normal: false);
        Texture2D gloss = ImportTexture("gloss", srgb: false, normal: false);
        Texture2D normal = ImportTexture("normal", srgb: false, normal: true);

        // Mesh.
        Mesh mesh = ReadMesh(Path.Combine(assets, "blender", "sks_bayonet_mesh.json"));
        string meshPath = Folder + "/" + Name + "_mesh.asset";
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);

        // Material.
        Shader shader = Shader.Find(ShaderName) ?? throw new Exception("shader not found: " + ShaderName);
        var material = new Material(shader) { name = Name };
        // The 6Kh5 blade's material settings (the user's own parts' material has its highlight almost off).
        material.SetFloat("_Glossness", 1.26f);
        material.SetFloat("_Specularness", 1f);
        material.SetColor("_Color", Color.white);
        material.SetColor("_SpecColor", new Color(0.9338f, 0.9338f, 0.9338f, 1f));
        material.SetTexture("_MainTex", main);
        material.SetTexture("_SpecMap", gloss);
        material.SetTexture("_BumpMap", normal);
        string materialPath = Folder + "/" + Name + ".mat";
        AssetDatabase.DeleteAsset(materialPath);
        AssetDatabase.CreateAsset(material, materialPath);

        // The knife model: the example's, with our mesh on bone_mele.
        string modelPath = Folder + "/" + Name + "_model.generated.prefab";
        AssetDatabase.DeleteAsset(modelPath);
        Require(AssetDatabase.CopyAsset(Example + "/weapon_penetrator_model.generated.prefab", modelPath), "copy model");
        GameObject model = PrefabUtility.LoadPrefabContents(modelPath);
        try
        {
            model.name = Name + "_model.generated";
            Transform blade = FindDeep(model.transform, "bone_mele") ?? throw new Exception("no bone_mele in the example");
            blade.SetPositionAndRotation(model.transform.TransformPoint(BladePosition), model.transform.rotation * BladeRotation);
            // The example's meshes go: switched off they would come back (the game turns every renderer of a weapon on
            // again when it hides it from its back, PlayerBody), and they would weigh in the bundle. A renderer's object
            // goes when it holds nothing else; on a bone, only the renderer and its mesh filter.
            int switchedOff = 0;
            foreach (Renderer old in model.GetComponentsInChildren<Renderer>(true))
            {
                GameObject holder = old.gameObject;
                if (holder.transform.childCount == 0)
                {
                    // A leaf goes whole: a component on it may require the renderer (RainCondensator does), and Unity
                    // then refuses to remove the renderer alone, silently.
                    UnityEngine.Object.DestroyImmediate(holder);
                }
                else
                {
                    foreach (Component c in holder.GetComponents<Component>().Where(c => !(c is Transform) && !(c is Renderer) && !(c is MeshFilter)).Reverse())
                    {
                        UnityEngine.Object.DestroyImmediate(c);
                    }
                    MeshFilter filter = holder.GetComponent<MeshFilter>();
                    UnityEngine.Object.DestroyImmediate(old);
                    if (filter != null)
                    {
                        UnityEngine.Object.DestroyImmediate(filter);
                    }
                }
                switchedOff++;
            }
            var lod0 = new GameObject(Name + "_LOD0");
            lod0.transform.SetParent(blade, worldPositionStays: false);
            lod0.transform.localPosition = Vector3.zero;
            lod0.transform.localRotation = Quaternion.identity;
            lod0.transform.localScale = Vector3.one;
            lod0.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            var renderer = lod0.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            LODGroup lods = model.GetComponentInChildren<LODGroup>(true);
            if (lods != null)
            {
                lods.SetLODs(new[] { new LOD(0.005f, new Renderer[] { renderer }) });
            }
            int left = model.GetComponentsInChildren<Renderer>(true).Count(r => r.gameObject.name != Name + "_LOD0");
            if (left > 0)
            {
                throw new Exception($"{left} example renderer(s) still in the model");
            }
            PrefabUtility.SaveAsPrefabAsset(model, modelPath);
            Debug.Log($"@@ model: bone_mele at {BladePosition} {BladeRotation.eulerAngles}, {switchedOff} example renderers removed, LODGroup {(lods != null ? "set" : "none")}");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(model);
        }

        // The container: the example's, pointing at our model.
        string containerPath = Folder + "/" + Name + "_container.prefab";
        AssetDatabase.DeleteAsset(containerPath);
        Require(AssetDatabase.CopyAsset(Example + "/weapon_penetrator_container.prefab", containerPath), "copy container");
        GameObject container = PrefabUtility.LoadPrefabContents(containerPath);
        try
        {
            container.name = Name + "_container";
            Component weaponPrefab = container.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "WeaponPrefab")
                                     ?? throw new Exception("no WeaponPrefab on the example's container");
            var serialized = new SerializedObject(weaponPrefab);
            SerializedProperty weaponObject = serialized.FindProperty("_weaponObject") ?? throw new Exception("no _weaponObject");
            weaponObject.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Component pivot = container.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "PreviewPivot")
                              ?? throw new Exception("no PreviewPivot on the example's container");
            var preview = new SerializedObject(pivot);
            Prop(preview, "pivotPosition").vector3Value = PreviewPosition;
            Prop(preview, "pivotRotation").quaternionValue = PreviewRotation;
            Prop(preview, "Icon.position").vector3Value = IconPosition;
            Prop(preview, "Icon.hasOffset").boolValue = true;
            Prop(preview, "Icon.rotation").quaternionValue = IconRotation;
            Prop(preview, "Icon.boundsScale").floatValue = IconBoundsScale;
            preview.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(container, containerPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(container);
        }
        AssetImporter.GetAtPath(containerPath).assetBundleName = BundleName;
        AssetDatabase.SaveAssets();

        // The bundle.
        Directory.CreateDirectory(OutputFolder);
        AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(OutputFolder,
            new[] { new AssetBundleBuild { assetBundleName = BundleName, assetNames = new[] { containerPath } } },
            BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.ForceRebuildAssetBundle,
            BuildTarget.StandaloneWindows);
        if (manifest == null)
        {
            throw new Exception("BuildAssetBundles failed");
        }
        string built = Path.Combine(OutputFolder, BundleName);
        Debug.Log($"@@ bundle: {Path.GetFullPath(built)}, {new FileInfo(built).Length} bytes, dependencies: [{string.Join(", ", manifest.GetAllDependencies(BundleName))}]");
    }

    private static Texture2D ImportTexture(string kind, bool srgb, bool normal)
    {
        string path = Folder + "/Textures/sks_needle_" + kind + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = srgb;
        importer.maxTextureSize = 2048;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>Reads the exported mesh (JsonUtility cannot read nested arrays, so a small reader below).</summary>
    private static Mesh ReadMesh(string path)
    {
        var json = MiniJson(File.ReadAllText(path));
        Vector3[] positions = ((List<object>)json["positions"]).Select(o => AnchorToMesh.MultiplyPoint3x4(ToVector3(o))).ToArray();
        Vector3[] normals = ((List<object>)json["normals"]).Select(o => AnchorToMesh.MultiplyVector(ToVector3(o)).normalized).ToArray();
        Vector2[] uvs = ((List<object>)json["uvs"]).Select(o => { var l = (List<object>)o; return new Vector2(F(l[0]), F(l[1])); }).ToArray();
        int[] triangles = ((List<object>)json["triangles"]).SelectMany(o => ((List<object>)o).Select(i => (int)F(i))).ToArray();
        var mesh = new Mesh { name = Name };
        if (positions.Length > 65535)
        {
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }
        mesh.SetVertices(positions);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        Debug.Log($"@@ mesh: {positions.Length} vertices, {triangles.Length / 3} triangles, bounds {mesh.bounds}");
        return mesh;
    }

    private static SerializedProperty Prop(SerializedObject o, string path) =>
        o.FindProperty(path) ?? throw new Exception("no serialized field " + path + " on " + o.targetObject.GetType().Name);

    private static Vector3 ToVector3(object o)
    {
        var l = (List<object>)o;
        return new Vector3(F(l[0]), F(l[1]), F(l[2]));
    }

    private static float F(object o) => Convert.ToSingle(o, System.Globalization.CultureInfo.InvariantCulture);

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name)
        {
            return root;
        }
        foreach (Transform child in root)
        {
            Transform found = FindDeep(child, name);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }

    private static void Require(bool ok, string what)
    {
        if (!ok)
        {
            throw new Exception(what + " failed");
        }
    }

    // A small JSON reader for objects, arrays, numbers and strings (enough for the exported mesh).
    private static Dictionary<string, object> MiniJson(string text)
    {
        int i = 0;
        return (Dictionary<string, object>)Value(text, ref i);
    }

    private static object Value(string s, ref int i)
    {
        Skip(s, ref i);
        char c = s[i];
        if (c == '{')
        {
            var d = new Dictionary<string, object>();
            i++;
            Skip(s, ref i);
            if (s[i] == '}') { i++; return d; }
            while (true)
            {
                Skip(s, ref i);
                string key = (string)Value(s, ref i);
                Skip(s, ref i);
                i++; // ':'
                d[key] = Value(s, ref i);
                Skip(s, ref i);
                if (s[i++] == '}') return d;
            }
        }
        if (c == '[')
        {
            var l = new List<object>();
            i++;
            Skip(s, ref i);
            if (s[i] == ']') { i++; return l; }
            while (true)
            {
                l.Add(Value(s, ref i));
                Skip(s, ref i);
                if (s[i++] == ']') return l;
            }
        }
        if (c == '"')
        {
            int start = ++i;
            while (s[i] != '"') { if (s[i] == '\\') i++; i++; }
            return s.Substring(start, i++ - start);
        }
        int begin = i;
        while (i < s.Length && "+-.0123456789eE".IndexOf(s[i]) >= 0) i++;
        string number = s.Substring(begin, i - begin);
        if (number.Length == 0)
        {
            // true, false, null
            if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
            if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
            if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
            throw new Exception("bad JSON at " + i);
        }
        return double.Parse(number, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static void Skip(string s, ref int i)
    {
        while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
    }
}
