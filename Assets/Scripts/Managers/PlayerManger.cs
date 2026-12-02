using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerManager : MonoBehaviour
{
    public static List<PlayerInfo> joinedPlayers = new List<PlayerInfo>();


    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }
}






