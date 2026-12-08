using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    public enum Mark
    {
        None, // 0
        X, // 1
        O // 2
    }

    public class Board : MonoBehaviour
    {
        [Header("Cells (in order, top-left to bottom-right)")]
        [SerializeField] private Cell[] cells = new Cell[9];

        [Header("UI")]
        [SerializeField] private CanvasGroup boardGroup;   // on the Board object
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button rematchButton;
        [SerializeField] private TMP_Text roundText;
        [SerializeField] private TMP_Text p1Text;
        [SerializeField] private TMP_Text p2Text;

        [Header("Marks")]
        [SerializeField] private Sprite xSprite;
        [SerializeField] private Sprite oSprite;
        [SerializeField] private Color xColor = new Color(0.9f, 0.31f, 0.31f);
        [SerializeField] private Color oColor = new Color(0.31f, 0.63f, 0.94f);

        private bool hasDrawnWithEverything;

        private void OnEnable()
        {
            GameManager.OnStateChanged += Refresh;
            Player.OnLocalMarkChanged += Refresh;
            Player.OnPlayerInfoChanged += Refresh;
        }

        private void OnDisable()
        {
            GameManager.OnStateChanged -= Refresh;
            Player.OnLocalMarkChanged -= Refresh;
            Player.OnPlayerInfoChanged -= Refresh;
        }

        private void Start()
        {
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i].Init(i, HandleCellClicked);
            }

            rematchButton.onClick.AddListener(HandleRematchClicked);
            Refresh();
        }

        private void Update()
        {
            // The GameManager and local player can show up in either order after
            // the scene loads, and their first values may arrive without a hook
            // firing. So until both exist, keep checking, then draw once.
            // After that, events handle everything.
            if (hasDrawnWithEverything) return;

            if (GameManager.Instance != null && GetLocalPlayer() != null)
            {
                hasDrawnWithEverything = true;
                Refresh();
            }
        }

        // ---------- Input ----------

        private void HandleCellClicked(int index)
        {
            GameManager game = GameManager.Instance;
            Player local = GetLocalPlayer();
            if (game == null || local == null || !game.HasBoard) return;

            // Client-side check, only to skip pointless messages.
            // The server checks again for real.
            if (game.IsGameOver) return;
            if (local.Mark != game.CurrentMark) return;
            if (game.GetCell(index) != Mark.None) return;

            local.CmdPlaceMark(index);
        }

        private void HandleRematchClicked()
        {
            Player local = GetLocalPlayer();
            if (local != null) local.CmdRequestRematch();
        }

        // ---------- Drawing ----------

        private void Refresh()
        {
            GameManager game = GameManager.Instance;
            Player local = GetLocalPlayer();

            RefreshPlayerLabels();
            roundText.text = game != null && game.RoundNumber > 0 ? $"Round {game.RoundNumber}" : "";

            // Not everything has arrived yet.
            if (game == null || local == null || !game.HasBoard || local.Mark == Mark.None)
            {
                foreach (Cell cell in cells) cell.Show(null, Color.white);
                boardGroup.interactable = false;
                statusText.text = "Waiting for opponent...";
                rematchButton.gameObject.SetActive(false);
                return;
            }

            for (int i = 0; i < cells.Length; i++)
            {
                Mark mark = game.GetCell(i);
                cells[i].Show(SpriteFor(mark), ColorFor(mark));
            }

            bool myTurn = !game.IsGameOver && local.Mark == game.CurrentMark;
            boardGroup.interactable = myTurn;
            rematchButton.gameObject.SetActive(game.IsGameOver);

            if (game.IsGameOver)
            {
                if (game.Winner == Mark.None) statusText.text = "Draw!";
                else if (game.Winner == local.Mark) statusText.text = "You win!";
                else statusText.text = "You lose!";
            }
            else
            {
                statusText.text = myTurn
                    ? $"Your turn ({local.Mark})"
                    : $"Opponent's turn (you are {local.Mark})";
            }
        }

        private void RefreshPlayerLabels()
        {
            p1Text.text = LabelFor(FindPlayer(1), "Player 1");
            p2Text.text = LabelFor(FindPlayer(2), "Player 2");
        }

        // e.g. "Matteo  X" with the mark in its colour.
        private string LabelFor(Player player, string fallback)
        {
            if (player == null) return fallback;
            if (player.Mark == Mark.None) return player.PlayerName;

            string hex = ColorUtility.ToHtmlStringRGB(ColorFor(player.Mark));
            return $"{player.PlayerName}  <color=#{hex}><b>{player.Mark}</b></color>";
        }

        private static Player FindPlayer(int number)
        {
            foreach (Player player in Player.All)
            {
                if (player.PlayerNumber == number) return player;
            }
            return null;
        }

        private Sprite SpriteFor(Mark mark)
        {
            if (mark == Mark.X) return xSprite;
            if (mark == Mark.O) return oSprite;
            return null;
        }

        private Color ColorFor(Mark mark)
        {
            return mark == Mark.X ? xColor : oColor;
        }

        private static Player GetLocalPlayer()
        {
            NetworkIdentity identity = NetworkClient.localPlayer;
            return identity != null ? identity.GetComponent<Player>() : null;
        }
    }
}
