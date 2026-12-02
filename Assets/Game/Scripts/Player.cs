using UnityEngine;
using UnityEngine.InputSystem;

namespace Game
{
    public class Player : MonoBehaviour
    {
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            NetManager.OnGameStarted += HandleGameStart;
        }

        private void HandleGameStart()
        {
            
        }



        
    }
}
