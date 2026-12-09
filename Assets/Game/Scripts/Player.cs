using Mirror;
using Steamworks;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    public class Player : NetworkBehaviour
    {
        public static event Action OnLocalMarkChanged;
        public static event Action OnPlayerInfoChanged;

        // List of players
        public static readonly List<Player> All = new List<Player>();

        [SyncVar(hook = nameof(OnMarkChanged))]
        private Mark mark;

        [SyncVar(hook = nameof(OnNameChanged))]
        private string playerName;

        // 1 = host, 2 = the player who joined.
        [SyncVar(hook = nameof(OnNumberChanged))]
        private int playerNumber;

        // How many rounds the player has won
        [SyncVar(hook = nameof(OnWinsChanged))]
        private int wins;

        public Mark Mark => mark;
        public int PlayerNumber => playerNumber;
        public int Wins => wins;
        public string PlayerName => string.IsNullOrEmpty(playerName) ? $"Player {playerNumber}" : playerName;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            All.Add(this);
            OnPlayerInfoChanged?.Invoke();
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            All.Remove(this);
            OnPlayerInfoChanged?.Invoke();
        }

        public override void OnStartLocalPlayer()
        {
            base.OnStartLocalPlayer();

            string myName = SteamManager.Initialized ? SteamFriends.GetPersonaName() : "";
            CmdSetName(myName);
        }

        [Command]
        private void CmdSetName(string newName)
        {
            playerName = newName;
        }

        [Server]
        public void SetPlayerNumber(int number)
        {
            playerNumber = number;
        }

        [Server]
        public void AddWin()
        {
            wins++;
        }

        [Server]
        public void SetMark(Mark newMark)
        {
            mark = newMark;
        }

        [Command]
        public void CmdPlaceMark(int index)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TryPlaceMark(this, index);
            }
        }

        [Command]
        public void CmdRequestRematch()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RequestRematch();
            }
        }

        public override void OnStopServer()
        {
            base.OnStopServer();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RemovePlayer(this);
            }
        }

        private void OnMarkChanged(Mark oldMark, Mark newMark)
        {
            if (isLocalPlayer)
            {
                OnLocalMarkChanged?.Invoke();
            }
            OnPlayerInfoChanged?.Invoke();
        }

        private void OnNameChanged(string oldName, string newName) => OnPlayerInfoChanged?.Invoke();
        private void OnNumberChanged(int oldNumber, int newNumber) => OnPlayerInfoChanged?.Invoke();
        private void OnWinsChanged(int oldWins, int newWins) => OnPlayerInfoChanged?.Invoke();
    }
}
