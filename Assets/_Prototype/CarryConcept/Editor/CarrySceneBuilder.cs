// PROTOTYPE - NOT FOR PRODUCTION
// Question: Is walking a shopkeeper around, ordering stock any time, carrying boxes to shelves and serving at the counter, with no day-end break, more engaging than tapping, while staying calm?
// Date: 2026-12-07
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TapHoa.Prototype.Carry.EditorTools
{
    /// <summary>Menu item that makes the prototype 2 scene: an empty scene with one CarryGame object.</summary>
    public static class CarrySceneBuilder
    {
        const string ScenePath = "Assets/_Prototype/CarryConcept/CarryConcept.unity";

        [MenuItem("TapHoa/Prototype/Open Carry Scene (prototype 2)")]
        public static void OpenOrCreate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("CarryGame").AddComponent<CarryGame>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[Prototype 2] Created " + ScenePath + ". Press Play.");
        }
    }
}
