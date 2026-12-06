// PROTOTYPE - NOT FOR PRODUCTION
// Question: Does stocking shelves and tapping to check out over 3-minute days feel relaxing and satisfying enough to keep playing 3+ days?
// Date: 2026-12-07
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TapHoa.Prototype.EditorTools
{
    /// <summary>Menu item that makes the prototype scene: one empty scene with a LoopGame object. The game builds the rest at runtime.</summary>
    public static class LoopSceneBuilder
    {
        const string ScenePath = "Assets/_Prototype/LoopConcept/LoopConcept.unity";

        [MenuItem("TapHoa/Prototype/Open Loop Scene")]
        public static void OpenOrCreate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("LoopGame").AddComponent<LoopGame>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[Prototype] Created " + ScenePath + ". Press Play.");
        }
    }
}
