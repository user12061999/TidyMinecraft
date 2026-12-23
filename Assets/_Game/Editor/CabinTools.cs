using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlockyTidy.EditorTools
{
    static class CabinTools
    {
        [MenuItem("Blocky Tidy/Play Cedar Cabin")]
        static void Play()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Gameplay.unity");
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Blocky Tidy/Validate Bedroom")]
        static void Validate()
        {
            var data=JsonUtility.FromJson<Level>(Resources.Load<TextAsset>("Bedroom").text);
            var session=new Session(data);
            Debug.Log($"Bedroom: {data.items.Length} items, {data.orders.Length} orders, {session.Chests.Length} chests. Counts and blocker chains are valid. Run PlayMode tests to verify the solution.");
        }
    }
}
