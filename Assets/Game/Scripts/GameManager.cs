using Mirror;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    public class GameManager : NetworkBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private Board board;

        public static event Action OnStateChanged;

        private const int CellCount = 9;

        private static readonly int[][] Lines =
        {
            new[] { 0, 1, 2 }, new[] { 3, 4, 5 }, new[] { 6, 7, 8 }, // rows
            new[] { 0, 3, 6 }, new[] { 1, 4, 7 }, new[] { 2, 5, 8 }, // columns
            new[] { 0, 4, 8 }, new[] { 2, 4, 6 }                     // diagonals
        };

        private readonly SyncList<Mark> cells = new SyncList<Mark>();

        [SyncVar(hook = nameof(OnCurrentMarkChanged))]
        private Mark currentMark;

        [SyncVar(hook = nameof(OnGameOverChanged))]
        private bool isGameOver;

        // Mark.None with isGameOver = true means a draw.
        [SyncVar(hook = nameof(OnWinnerChanged))]
        private Mark winner;

        [SyncVar(hook = nameof(OnRoundNumberChanged))]
        private int roundNumber;

        private readonly List<Player> players = new List<Player>();

        public Mark CurrentMark => currentMark;
        public bool IsGameOver => isGameOver;
        public Mark Winner => winner;
        public bool HasBoard => cells.Count == CellCount;
        public Mark GetCell(int index) => cells[index];
        public int RoundNumber => roundNumber;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public override void OnStartServer()
        {
            base.OnStartServer();

            // Adds players to list
            foreach (NetworkConnectionToClient conn in NetworkServer.connections.Values)
            {
                if (conn.identity == null) continue;

                Player player = conn.identity.GetComponent<Player>();
                if (player != null && !players.Contains(player))
                {
                    players.Add(player);
                }
            }

            Debug.Log($"[GameManager] Found {players.Count} players");

            if (players.Count == 2)
            {
                StartRound();
            }
        }

        public override void OnStartClient()
        {
            base.OnStartClient();

            cells.Callback += OnCellsChanged;

            OnStateChanged?.Invoke();
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            cells.Callback -= OnCellsChanged;
        }

        [Server]
        private void StartRound()
        {
            Debug.Log("Starting Round");

            roundNumber++;

            // Randomly decides which player is x and o
            int xIndex = UnityEngine.Random.Range(0, 2);
            players[xIndex].SetMark(Mark.X);
            players[1 - xIndex].SetMark(Mark.O);

            cells.Clear();
            for (int i = 0; i < CellCount; i++)
            {
                cells.Add(Mark.None);
            }

            winner = Mark.None;
            isGameOver = false;
            currentMark = Mark.X; // X always goes first

        }

        [Server]
        public void TryPlaceMark(Player player, int index)
        {
            if (isGameOver) return;
            if (players.Count < 2) return;
            if (index < 0 || index >= cells.Count) return;
            if (player.Mark != currentMark) return;   // not their turn
            if (cells[index] != Mark.None) return;    // cell taken

            cells[index] = currentMark;

            if (HasWon(currentMark))
            {
                EndGame(currentMark);
                return;
            }

            if (IsBoardFull())
            {
                EndGame(Mark.None); // draw
                return;
            }

            SwitchTurn();
        }

        [Server]
        private void SwitchTurn()
        {
            currentMark = currentMark == Mark.X ? Mark.O : Mark.X;
        }

        [Server]
        private void EndGame(Mark winningMark)
        {
            winner = winningMark;
            isGameOver = true;

            // Give the round to whoever had the winning mark (nobody on a draw).
            if (winningMark == Mark.None) return;
            foreach (Player player in players)
            {
                if (player.Mark == winningMark)
                {
                    player.AddWin();
                }
            }
        }

        private bool HasWon(Mark mark)
        {
            foreach (int[] line in Lines) // Goes through all of the possible lines
            {
                if (cells[line[0]] == mark && cells[line[1]] == mark && cells[line[2]] == mark)
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsBoardFull()
        {
            foreach (Mark cell in cells)
            {
                if (cell == Mark.None) return false;
            }
            return true;
        }

        [Server]
        public void RequestRematch()
        {
            if (!isGameOver || players.Count < 2) return;
            StartRound();
        }

        [Server]
        public void RemovePlayer(Player player)
        {
            if (!players.Remove(player)) return;
            if (!NetworkServer.active) return;

            if (!isGameOver && players.Count == 1)
            {
                EndGame(players[0].Mark);
            }
        }

        // Invokes state change 
        private void OnCurrentMarkChanged(Mark oldValue, Mark newValue) => OnStateChanged?.Invoke();
        private void OnGameOverChanged(bool oldValue, bool newValue) => OnStateChanged?.Invoke();
        private void OnWinnerChanged(Mark oldValue, Mark newValue) => OnStateChanged?.Invoke();
        private void OnRoundNumberChanged(int oldValue, int newValue) => OnStateChanged?.Invoke();

        private void OnCellsChanged(SyncList<Mark>.Operation op, int index, Mark oldItem, Mark newItem)
        {
            OnStateChanged?.Invoke();
        }
    }
}
