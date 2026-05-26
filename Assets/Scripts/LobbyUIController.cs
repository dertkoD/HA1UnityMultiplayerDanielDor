using System.Collections.Generic;
using System.Linq;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyUIController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PhotonLobbyManager networkManager;

    [Header("Panels")]
    [SerializeField] private GameObject connectionPanel;
    [SerializeField] private GameObject lobbyPanel;
    [SerializeField] private GameObject createRoomPanel;
    [SerializeField] private GameObject roomPanel;
    [SerializeField] private GameObject statusPanel;

    [Header("Inputs")]
    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private TMP_InputField lobbyNameInput;
    [SerializeField] private TMP_InputField roomNameInput;
    [SerializeField] private TMP_InputField maxPlayersInput;

    [Header("Buttons")]
    [SerializeField] private Button connectButton;
    [SerializeField] private Button createRoomButton;
    [SerializeField] private Button leaveRoomButton;

    [Header("Texts")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text errorText;
    [SerializeField] private TMP_Text lobbyTitleText;
    [SerializeField] private TMP_Text lobbyInfoText;
    [SerializeField] private TMP_Text roomTitleText;
    [SerializeField] private TMP_Text roomInfoText;

    [Header("List Content Objects")]
    [SerializeField] private Transform roomListContent;
    [SerializeField] private Transform playerListContent;

    [Header("Prefabs")]
    [SerializeField] private RoomItemUI roomItemPrefab;
    [SerializeField] private PlayerItemUI playerItemPrefab;

    private AppState currentState = AppState.Disconnected;

    private void Awake()
    {
        if (networkManager == null)
        {
            networkManager = FindObjectOfType<PhotonLobbyManager>();
        }

        connectButton.onClick.AddListener(OnConnectButtonClicked);
        createRoomButton.onClick.AddListener(OnCreateRoomButtonClicked);
        leaveRoomButton.onClick.AddListener(OnLeaveRoomButtonClicked);

        SetState(AppState.Disconnected);
        ClearError();
    }

    private void OnDestroy()
    {
        connectButton.onClick.RemoveListener(OnConnectButtonClicked);
        createRoomButton.onClick.RemoveListener(OnCreateRoomButtonClicked);
        leaveRoomButton.onClick.RemoveListener(OnLeaveRoomButtonClicked);
    }

    public void SetState(AppState state)
    {
        currentState = state;

        bool showConnection = state == AppState.Disconnected ||
                              state == AppState.Connecting ||
                              state == AppState.JoiningLobby ||
                              state == AppState.Error;

        bool showLobby = state == AppState.InLobby ||
                         state == AppState.CreatingRoom ||
                         state == AppState.JoiningRoom;

        bool showRoom = state == AppState.InRoom ||
                        state == AppState.LeavingRoom;

        connectionPanel.SetActive(showConnection);
        lobbyPanel.SetActive(showLobby);
        createRoomPanel.SetActive(showLobby);
        roomPanel.SetActive(showRoom);
        statusPanel.SetActive(true);

        connectButton.interactable = state == AppState.Disconnected || state == AppState.Error;
        createRoomButton.interactable = state == AppState.InLobby;
        leaveRoomButton.interactable = state == AppState.InRoom;
    }

    public void ShowStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }

    public void ShowError(string message)
    {
        if (errorText != null)
        {
            errorText.text = message;
        }
    }

    public void ClearError()
    {
        if (errorText != null)
        {
            errorText.text = string.Empty;
        }
    }

    public void SetCurrentLobbyName(string lobbyName)
    {
        if (lobbyTitleText != null)
        {
            lobbyTitleText.text = $"Lobby: {lobbyName}";
        }
    }

    public void RefreshRoomList(IEnumerable<RoomInfo> rooms)
    {
        ClearRoomList();

        List<RoomInfo> sortedRooms = rooms
            .Where(room => room != null)
            .OrderBy(room => room.Name)
            .ToList();

        foreach (RoomInfo room in sortedRooms)
        {
            RoomItemUI item = Instantiate(roomItemPrefab, roomListContent);
            item.Setup(room, currentState == AppState.InLobby, OnRoomJoinRequested);
        }

        if (lobbyInfoText != null)
        {
            lobbyInfoText.text = sortedRooms.Count == 0
                ? "No rooms found"
                : $"Rooms available: {sortedRooms.Count}";
        }
    }

    public void ClearRoomList()
    {
        ClearChildren(roomListContent);

        if (lobbyInfoText != null)
        {
            lobbyInfoText.text = "No rooms found";
        }
    }

    public void ShowRoom(Room room)
    {
        if (room == null)
        {
            if (roomTitleText != null)
            {
                roomTitleText.text = "Room: -";
            }

            if (roomInfoText != null)
            {
                roomInfoText.text = "Players: 0 / 0";
            }

            return;
        }

        if (roomTitleText != null)
        {
            roomTitleText.text = $"Room: {room.Name}";
        }

        if (roomInfoText != null)
        {
            string maxPlayers = room.MaxPlayers == 0 ? "∞" : room.MaxPlayers.ToString();
            roomInfoText.text = $"Players: {room.PlayerCount} / {maxPlayers}";
        }
    }

    public void RefreshPlayerList(Player[] players, Player masterClient)
    {
        ClearPlayerList();

        if (players == null)
        {
            return;
        }

        foreach (Player player in players.OrderBy(player => player.ActorNumber))
        {
            PlayerItemUI item = Instantiate(playerItemPrefab, playerListContent);
            item.Setup(player, masterClient);
        }
    }

    public void ClearPlayerList()
    {
        ClearChildren(playerListContent);
    }

    private void OnConnectButtonClicked()
    {
        ClearError();

        string playerName = playerNameInput.text.Trim();
        string lobbyName = lobbyNameInput.text.Trim();

        if (string.IsNullOrWhiteSpace(playerName))
        {
            ShowError("Enter player name.");
            return;
        }

        if (string.IsNullOrWhiteSpace(lobbyName))
        {
            ShowError("Enter lobby name / ID.");
            return;
        }

        networkManager.ConnectToLobby(playerName, lobbyName);
    }

    private void OnCreateRoomButtonClicked()
    {
        ClearError();

        string roomName = roomNameInput.text.Trim();
        string maxPlayersText = maxPlayersInput.text.Trim();

        if (string.IsNullOrWhiteSpace(roomName))
        {
            ShowError("Enter room name.");
            return;
        }

        if (!int.TryParse(maxPlayersText, out int maxPlayers))
        {
            ShowError("Max players must be a number.");
            return;
        }

        if (maxPlayers < 2)
        {
            ShowError("Max players must be at least 2.");
            return;
        }

        if (maxPlayers > 20)
        {
            ShowError("For this assignment, use max players between 2 and 20.");
            return;
        }

        networkManager.CreateRoom(roomName, (byte)maxPlayers);
    }

    private void OnLeaveRoomButtonClicked()
    {
        ClearError();
        networkManager.LeaveRoom();
    }

    private void OnRoomJoinRequested(string roomName)
    {
        ClearError();
        networkManager.JoinRoom(roomName);
    }

    private void ClearChildren(Transform parent)
    {
        if (parent == null)
        {
            return;
        }

        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Destroy(parent.GetChild(i).gameObject);
        }
    }
}
