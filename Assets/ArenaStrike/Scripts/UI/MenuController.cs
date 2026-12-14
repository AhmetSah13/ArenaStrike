using ArenaStrike.Match;
using ArenaStrike.Net;
using ArenaStrike.Player;
using UnityEngine;
using UnityEngine.UI;

namespace ArenaStrike.UI
{
    /// <summary>Host/Join menu, pause button and result screen.</summary>
    public class MenuController : MonoBehaviour
    {
        [SerializeField] private NetworkSession session;
        [SerializeField] private Camera menuCamera;

        [Header("Menu")]
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private InputField addressField;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Text statusText;

        [Header("In match")]
        [SerializeField] private GameObject matchPanel;
        [SerializeField] private Text resultText;
        [SerializeField] private Button rematchButton;
        [SerializeField] private Button leaveButton;

        private void Awake()
        {
            hostButton.onClick.AddListener(() => session.Host());
            joinButton.onClick.AddListener(() => session.Join(addressField.text));
            leaveButton.onClick.AddListener(session.Leave);
            rematchButton.onClick.AddListener(() => MatchManager.Instance.StartMatch());
        }

        private void Update()
        {
            PlayerController local = PlayerController.Local;
            bool playing = local != null;

            menuPanel.SetActive(!playing);
            menuCamera.gameObject.SetActive(!playing);
            matchPanel.SetActive(playing && local.CursorReleased);

            if (!playing)
            {
                UpdateMenu();
                return;
            }

            MatchManager match = MatchManager.Instance;
            bool finished = match != null && match.IsFinished;
            resultText.text = finished ? ResultFor(local.GetComponent<Combatant>()) : "PAUSED\nClick to resume";
            rematchButton.gameObject.SetActive(finished && local.IsServer);
        }

        private void UpdateMenu()
        {
            bool connecting = session.IsRunning;
            hostButton.interactable = joinButton.interactable = !connecting;
            statusText.text = connecting ? "Connecting..." : NetworkSession.LastMessage;
        }

        private static string ResultFor(Combatant me)
        {
            Combatant other = null;
            foreach (Combatant combatant in Combatant.All)
                if (combatant.IsPlayer && combatant != me) other = combatant;

            string mine = $"You: {me.Kills} kills / {me.Deaths} deaths";
            if (other == null) return $"TIME UP\n{mine}";

            MatchOutcome outcome = MatchResult.For(me.Kills, me.Deaths, other.Kills, other.Deaths);
            return $"{outcome.ToString().ToUpperInvariant()}\n{mine}\nOpponent: {other.Kills} kills / {other.Deaths} deaths";
        }
    }
}
