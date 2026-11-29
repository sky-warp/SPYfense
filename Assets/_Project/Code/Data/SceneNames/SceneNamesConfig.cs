using UnityEngine;

namespace _Project.Code.Data.SceneNames
{
    [CreateAssetMenu(fileName = "SceneNamesConfig", menuName = "Data/SceneNames/SceneNamesConfig")]
    public class SceneNamesConfig : ScriptableObject
    {
        [field: SerializeField] public string MainMenuSceneName { get; private set; }
        [field: SerializeField] public string LevelSceneName { get; private set; }
    }
}