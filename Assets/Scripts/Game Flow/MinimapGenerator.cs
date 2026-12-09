#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

public static class MinimapGenerator
{
    #region Constants

    private const string LayoutName = "Minimap Layout";
    private const string GeneratedName = "Generated Floors";
    private const string LayerName = "Minimap";

    private const string MaterialPath =
        "Assets/Materials/M_MinimapFloor.mat";

    #endregion

    #region Layout Generation

    [MenuItem("Monster Mayhem/Generate Minimap Layout")]
    private static void GenerateLayout()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning(
                "Exit Play Mode before generating the minimap.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();

        int minimapLayer = LayerMask.NameToLayer(LayerName);

        if (minimapLayer == -1)
        {
            Debug.LogError("The Minimap layer does not exist.");
            return;
        }

        Material floorMaterial = GetFloorMaterial();

        if (floorMaterial == null)
            return;

        // Collect original floor meshes before generating copies.
        List<MeshFilter> floorMeshes = new List<MeshFilter>();

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            MeshFilter[] filters =
                root.GetComponentsInChildren<MeshFilter>(false);

            foreach (MeshFilter filter in filters)
            {
                if (IsFloorMesh(filter, minimapLayer))
                {
                    floorMeshes.Add(filter);
                }
            }
        }

        if (floorMeshes.Count == 0)
        {
            Debug.LogWarning("No floor meshes were found.");
            return;
        }

        // Locate the existing minimap layout.
        GameObject layout = null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == LayoutName)
            {
                layout = root;
                break;
            }
        }

        if (layout == null)
        {
            layout = new GameObject(LayoutName);

            Undo.RegisterCreatedObjectUndo(
                layout, "Create Minimap Layout");
        }

        // Remove only the previously generated floor group.
        Transform oldGenerated =
            layout.transform.Find(GeneratedName);

        if (oldGenerated != null)
        {
            Undo.DestroyObjectImmediate(
                oldGenerated.gameObject);
        }

        // Create a fresh container for the minimap geometry.
        GameObject generated = new GameObject(GeneratedName);

        generated.layer = minimapLayer;

        Undo.RegisterCreatedObjectUndo(
            generated, "Generate Minimap Floors");

        generated.transform.SetParent(
            layout.transform, false);

        int generatedCount = 0;

        foreach (MeshFilter floor in floorMeshes)
        {
            CreateFloorMesh(
                floor,
                generated.transform,
                floorMaterial,
                minimapLayer);

            generatedCount++;
        }

        EditorSceneManager.MarkSceneDirty(scene);

        Selection.activeGameObject = layout;

        Debug.Log(
            $"Minimap generated: {generatedCount} floor meshes.");
    }

    #endregion

    #region Floor Detection

    private static bool IsFloorMesh(
        MeshFilter filter,
        int minimapLayer)
    {
        if (filter == null || filter.sharedMesh == null)
            return false;

        MeshRenderer renderer =
            filter.GetComponent<MeshRenderer>();

        if (renderer == null || !renderer.enabled)
            return false;

        bool floorFound = false;

        Transform current = filter.transform;

        // Inspect the mesh object and its parent hierarchy.
        while (current != null)
        {
            string objectName = current.name;

            // Ignore previously generated minimap geometry.
            if (current.gameObject.layer == minimapLayer ||
                objectName == LayoutName ||
                objectName == GeneratedName ||
                objectName.StartsWith(
                    "Map_", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            // Exclude non-floor environmental objects.
            if (ContainsName(objectName, "Roof") ||
                ContainsName(objectName, "Ceiling") ||
                ContainsName(objectName, "Light") ||
                ContainsName(objectName, "Wall") ||
                ContainsName(objectName, "Column"))
            {
                return false;
            }

            // Accept every floor naming variation.
            if (ContainsName(objectName, "Floor"))
            {
                floorFound = true;
            }

            current = current.parent;
        }

        // Also inspect the original mesh asset name.
        if (ContainsName(filter.sharedMesh.name, "Floor"))
        {
            floorFound = true;
        }

        return floorFound;
    }

    private static bool ContainsName(
        string objectName,
        string searchName)
    {
        return objectName.IndexOf(
            searchName,
            StringComparison.OrdinalIgnoreCase) >= 0;
    }

    #endregion

    #region Mesh Generation

    private static void CreateFloorMesh(
        MeshFilter source,
        Transform parent,
        Material material,
        int minimapLayer)
    {
        GameObject mapFloor =
            new GameObject("Map_" + source.name);

        mapFloor.layer = minimapLayer;

        Undo.RegisterCreatedObjectUndo(
            mapFloor, "Create Minimap Floor");

        // Preserve the original world position,
        // rotation, and scale.
        mapFloor.transform.position =
            source.transform.position;

        mapFloor.transform.rotation =
            source.transform.rotation;

        mapFloor.transform.localScale =
            source.transform.lossyScale;

        mapFloor.transform.SetParent(parent, true);

        MeshFilter meshFilter =
            mapFloor.AddComponent<MeshFilter>();

        meshFilter.sharedMesh = source.sharedMesh;

        MeshRenderer meshRenderer =
            mapFloor.AddComponent<MeshRenderer>();

        // Apply the minimap material to every submesh.
        int materialCount = Mathf.Max(
            1, source.sharedMesh.subMeshCount);

        Material[] materials =
            new Material[materialCount];

        for (int i = 0; i < materialCount; i++)
        {
            materials[i] = material;
        }

        meshRenderer.sharedMaterials = materials;

        // Disable unnecessary rendering features.
        meshRenderer.shadowCastingMode =
            ShadowCastingMode.Off;

        meshRenderer.receiveShadows = false;

        meshRenderer.lightProbeUsage =
            LightProbeUsage.Off;

        meshRenderer.reflectionProbeUsage =
            ReflectionProbeUsage.Off;

        // No colliders, lights, or gameplay scripts
        // are added to the generated geometry.
    }

    #endregion

    #region Material Creation

    private static Material GetFloorMaterial()
    {
        Material material =
            AssetDatabase.LoadAssetAtPath<Material>(
                MaterialPath);

        if (material != null)
            return material;

        Shader shader =
            Shader.Find("Universal Render Pipeline/Unlit");

        if (shader == null)
        {
            Debug.LogError(
                "The URP Unlit shader could not be found.");

            return null;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
        {
            AssetDatabase.CreateFolder(
                "Assets", "Materials");
        }

        material = new Material(shader);

        material.name = "M_MinimapFloor";

        material.SetColor(
            "_BaseColor",
            new Color(0.45f, 0.65f, 0.8f, 1f));

        AssetDatabase.CreateAsset(
            material, MaterialPath);

        AssetDatabase.SaveAssets();

        return material;
    }

    #endregion
}

#endif