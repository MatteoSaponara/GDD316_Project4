using Mirror;
using System;
using UnityEngine;

namespace Game
{
    public class NetManager : NetworkManager
    {
        public static Action OnGameStarted;

        public override void OnDestroy()
        {
            base.OnDestroy();
            OnGameStarted = null;
        }

        public override void OnStartHost()
        {
            base.OnStartHost();
            Debug.Log("Host Started");
        }

        public override void OnServerAddPlayer(NetworkConnectionToClient conn)
        {
            base.OnServerAddPlayer(conn);

            // numPlayers already counts this one: host becomes 1, the joiner 2.
            Player player = conn.identity.GetComponent<Player>();
            if (player != null) player.SetPlayerNumber(numPlayers);
        }

        public override void OnClientSceneChanged()
        {
            base.OnClientSceneChanged();
            OnGameStarted?.Invoke();
        }
    }
}
