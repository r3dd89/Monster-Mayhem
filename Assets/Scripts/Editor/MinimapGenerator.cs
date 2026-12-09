using System;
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
        Scene scene = SceneManager.GetActiveScene();

        if (Application.isPlaying || scene.name != "MainArena")
        {
            Debug.LogWarning(
                "Open MainArena outside Play Mode first.");
            return;
        }

        int minimapLayer = LayerMask.NameToLayer(LayerName);

        if (minimapLayer == -1)
        {
            Debug.LogError("Create the Minimap layer first.");
            return;
        }

        Material floorMaterial = GetFloorMaterial();

        if (floorMaterial == null)
            return;

        GameObject layout = GameObject.Find(LayoutName);

        if (layout == null)
        {
            layout = new GameObject(LayoutName);

            Undo.RegisterCreatedObjectUndo(
                layout, "Create Minimap Layout");
        }

        // Prevent accidental generation of duplicate layouts.
        if (layout.transform.Find(GeneratedName) != null)
        {
            Debug.LogWarning(
                "Generated Floors already exists. " +
                "Remove that group before regenerating.");
            return;
        }

        GameObject generatedFloors =
            new GameObject(GeneratedName);

        Undo.RegisterCreatedObjectUndo(
            generatedFloors, "Generate Minimap Floors");

        generatedFloors.transform.SetParent(
            layout.transform, false);

        generatedFloors.layer = minimapLayer;

        int floorCount = 0;

        // Search only objects placed in the active scene.
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            MeshFilter[] meshFilters =
                root.GetComponentsInChildren<MeshFilter>(false);

            foreach (MeshFilter source in meshFilters)
            {
                if (source.transform.IsChildOf(layout.transform))
                    continue;

                if (source.sharedMesh == null)
                    continue;

                if (!IsFloor(source.transform))
                    continue;

                MeshRenderer sourceRenderer =
                    source.GetComponent<MeshRenderer>();

                if (sourceRenderer == null ||
                    !sourceRenderer.enabled)
                    continue;

                CreateFloorCopy(
                    source,
                    generatedFloors.transform,
                    floorMaterial,
                    minimapLayer);

                floorCount++;
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);

        Selection.activeGameObject = generatedFloors;

        Debug.Log(
            $"Minimap generated: {floorCount} floor meshes.");
    }

    #endregion

    #region Floor Detection

    private static bool IsFloor(Transform current)
    {
        // Check parent names because floor prefabs
        // may contain their meshes inside child objects.
        while (current != null)
        {
            if (current.name.StartsWith(
                    "Floor_", StringComparison.OrdinalIgnoreCase) ||
                current.name.StartsWith(
                    "Room_Floor_", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            current = current.parent;
        }

        return false;
    }

    #endregion

    #region Mesh Creation

    private static void CreateFloorCopy(
        MeshFilter source,
        Transform parent,
        Material material,
        int layer)
    {
        GameObject floorCopy =
            new GameObject("Map_" + source.name);

        Undo.RegisterCreatedObjectUndo(
            floorCopy, "Create Minimap Floor");

        floorCopy.layer = layer;

        // Preserve the original floor's world transform.
        floorCopy.transform.position =
            source.transform.position;

        floorCopy.transform.rotation =
            source.transform.rotation;

        floorCopy.transform.localScale =
            source.transform.lossyScale;

        floorCopy.transform.SetParent(parent, true);

        MeshFilter meshFilter =
            floorCopy.AddComponent<MeshFilter>();

        meshFilter.sharedMesh = source.sharedMesh;

        MeshRenderer meshRenderer =
            floorCopy.AddComponent<MeshRenderer>();

        // Assign the same flat material to every submesh.
        Material[] materials =
            new Material[source.sharedMesh.subMeshCount];

        for (int i = 0; i < materials.Length; i++)
        {
            materials[i] = material;
        }

        meshRenderer.sharedMaterials = materials;

        meshRenderer.shadowCastingMode =
            ShadowCastingMode.Off;

        meshRenderer.receiveShadows = false;

        meshRenderer.lightProbeUsage =
            LightProbeUsage.Off;

        meshRenderer.reflectionProbeUsage =
            ReflectionProbeUsage.Off;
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
            Debug.LogError("URP Unlit shader was not found.");
            return null;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        material = new Material(shader);

        material.SetColor(
            "_BaseColor",
            new Color32(100, 110, 125, 255));

        AssetDatabase.CreateAsset(material, MaterialPath);
        AssetDatabase.SaveAssets();

        return material;
    }

    #endregion
}