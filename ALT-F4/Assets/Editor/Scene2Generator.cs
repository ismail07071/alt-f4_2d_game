using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Scene2Generator
{
    [MenuItem("Tools/ALT-F4/Create Scene 2 (Magara)")]
    public static void CreateScene2()
    {
        CreateMapScene(
            "Assets/Scenes/Scene 2.unity",
            "MagaraHaritasi",
            new[]
            {
                "Assets/Haritalar/Magara/geçiş.jpeg",
                "Assets/Haritalar/Magara/magara-1.jpeg",
                "Assets/Haritalar/Magara/magara-2.jpeg",
                "Assets/Haritalar/Magara/magara-3.jpeg",
                "Assets/Haritalar/Magara/magara-4.jpeg"
            });
    }

    [MenuItem("Tools/ALT-F4/Create Scene 3 (Kale)")]
    public static void CreateScene3()
    {
        CreateMapScene(
            "Assets/Scenes/Scene 3.unity",
            "KaleHaritasi",
            new[]
            {
                "Assets/Haritalar/Kale/kale-1.jpeg",
                "Assets/Haritalar/Kale/kale-2.jpeg",
                "Assets/Haritalar/Kale/kale-3.jpeg",
                "Assets/Haritalar/Kale/kale-4.jpeg"
            });
    }

    static void CreateMapScene(string scenePath, string parentName, string[] files)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        GameObject parent = new GameObject(parentName);
        float currentX = 0f;

        for (int i = 0; i < files.Length; i++)
        {
            string path = files[i];
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                bool dirty = false;
                if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
                if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (dirty) ti.SaveAndReimport();
            }

            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null)
            {
                Debug.LogWarning($"[Scene2Generator] Sprite could not be loaded: {path}");
                continue;
            }

            GameObject go = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            go.transform.SetParent(parent.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = -10;

            float width = sp.bounds.size.x;
            if (i == 0)
                go.transform.position = Vector3.zero;
            else
                go.transform.position = new Vector3(currentX + width * 0.5f, 0f, 0f);

            currentX = go.transform.position.x + width * 0.5f;
        }

        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.Refresh();
        Debug.Log($"[Scene2Generator] Scene created at {scenePath}!");
    }
}
