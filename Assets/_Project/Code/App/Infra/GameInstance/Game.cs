using UnityEngine;

namespace _Project.Code.App.Infra.GameInstance
{
    public class Game : MonoBehaviour
    {
        private void Awake()
        {
            DontDestroyOnLoad(this);
        }
        
        public void StartGame()
        {
        }
    }
}