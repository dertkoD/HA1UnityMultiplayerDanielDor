using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class PhotonLobbyManager : MonoBehaviourPunCallbacks
{
    [Header("References")]
    [SerializeField] private LobbyUIController ui;

    private readonly Dictionary<string, RoomInfo> cachedRoomList = new Dictionary<string, RoomInfo>();

    private string currentLobbyName;
    private AppState currentState = AppState.Disconnected;

    private void Awake()
    {
        PhotonNetwork.AutomaticallySyncScene = false;

        if (ui == null)
        {
            ui = FindObjectOfType<LobbyUIController>();
        }

        SetState(AppState.Disconnected, "Disconnected");
    }

    public void ConnectToLobby(string playerName, string lobbyName)
    {
        if (string.IsNullOrWhiteSpace(playerName))
        {
            ui.ShowError("Player name is empty.");
            return;
        }

        if (string.IsNullOrWhiteSpace(lobbyName))
        {
            ui.ShowError("Lobby name is empty.");
            return;
        }

        currentLobbyName = lobbyName.Trim();
        PhotonNetwork.NickName = playerName.Trim();

        ui.ClearError();
        SetState(AppState.Connecting, "Connecting to Photon...");

        if (PhotonNetwork.IsConnectedAndReady)
        {
            JoinSelectedLobby();
        }
        else
        {
            PhotonNetwork.ConnectUsingSettings();
        }
    }

    public void CreateRoom(string roomName, byte maxPlayers)
    {
        if (currentState != AppState.InLobby)
        {
            ui.ShowError("You must be in a lobby before creating a room.");
            return;
        }

        if (string.IsNullOrWhiteSpace(roomName))
        {
            ui.ShowError("Room name is empty.");
            return;
        }

        ui.ClearError();
        SetState(AppState.CreatingRoom, "Creating room...");

        RoomOptions options = new RoomOptions
        {
            MaxPlayers = maxPlayers,
            IsVisible = true,
            IsOpen = true
        };

        TypedLobby lobby = new TypedLobby(currentLobbyName, LobbyType.Default);
        PhotonNetwork.CreateRoom(roomName.Trim(), options, lobby);
    }

    public void JoinRoom(string roomName)
    {
        if (currentState != AppState.InLobby)
        {
            ui.ShowError("You must be in a lobby before joining a room.");
            return;
        }

        if (string.IsNullOrWhiteSpace(roomName))
        {
            ui.ShowError("Room name is empty.");
            return;
        }

        ui.ClearError();
        SetState(AppState.JoiningRoom, "Joining room...");
        PhotonNetwork.JoinRoom(roomName.Trim());
    }

    public void LeaveRoom()
    {
        if (!PhotonNetwork.InRoom)
        {
            return;
        }

        ui.ClearError();
        SetState(AppState.LeavingRoom, "Leaving room...");
        PhotonNetwork.LeaveRoom();
    }

    private void JoinSelectedLobby()
    {
        if (string.IsNullOrWhiteSpace(currentLobbyName))
        {
            SetState(AppState.Error, "Lobby name is missing.");
            ui.ShowError("Lobby name is missing.");
            return;
        }

        cachedRoomList.Clear();
        ui.RefreshRoomList(cachedRoomList.Values);
        ui.SetCurrentLobbyName(currentLobbyName);

        SetState(AppState.JoiningLobby, $"Joining lobby: {currentLobbyName}...");

        TypedLobby lobby = new TypedLobby(currentLobbyName, LobbyType.Default);
        PhotonNetwork.JoinLobby(lobby);
    }

    private void SetState(AppState state, string statusMessage)
    {
        currentState = state;

        if (ui != null)
        {
            ui.SetState(state);
            ui.ShowStatus(statusMessage);
        }
    }

    private void RefreshPlayersUI()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null)
        {
            ui.ClearPlayerList();
            return;
        }

        ui.ShowRoom(PhotonNetwork.CurrentRoom);
        ui.RefreshPlayerList(PhotonNetwork.PlayerList, PhotonNetwork.MasterClient);
    }

    public override void OnConnectedToMaster()
    {
        JoinSelectedLobby();
    }

    public override void OnJoinedLobby()
    {
        cachedRoomList.Clear();
        ui.RefreshRoomList(cachedRoomList.Values);
        SetState(AppState.InLobby, $"In lobby: {currentLobbyName}");
    }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        foreach (RoomInfo room in roomList)
        {
            if (room.RemovedFromList)
            {
                cachedRoomList.Remove(room.Name);
            }
            else
            {
                cachedRoomList[room.Name] = room;
            }
        }

        ui.RefreshRoomList(cachedRoomList.Values);
    }

    public override void OnCreatedRoom()
    {
        ui.ShowStatus($"Room created: {PhotonNetwork.CurrentRoom.Name}");
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        SetState(AppState.InLobby, "In lobby");
        ui.ShowError($"Create room failed: {message}");
    }

    public override void OnJoinedRoom()
    {
        SetState(AppState.InRoom, $"In room: {PhotonNetwork.CurrentRoom.Name}");
        RefreshPlayersUI();
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        SetState(AppState.InLobby, "In lobby");
        ui.ShowError($"Join room failed: {message}");
    }

    public override void OnLeftRoom()
    {
        ui.ClearPlayerList();
        ui.ShowRoom(null);

        if (PhotonNetwork.IsConnectedAndReady)
        {
            JoinSelectedLobby();
        }
        else
        {
            SetState(AppState.Disconnected, "Disconnected");
        }
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        ui.ShowStatus($"Player joined: {GetPlayerDisplayName(newPlayer)}");
        RefreshPlayersUI();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        ui.ShowStatus($"Player left: {GetPlayerDisplayName(otherPlayer)}");
        RefreshPlayersUI();
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        RefreshPlayersUI();
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        RefreshPlayersUI();
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        cachedRoomList.Clear();

        if (ui != null)
        {
            ui.RefreshRoomList(cachedRoomList.Values);
            ui.ClearPlayerList();
        }

        SetState(AppState.Disconnected, $"Disconnected: {cause}");
    }

    private string GetPlayerDisplayName(Player player)
    {
        if (player == null)
        {
            return "Unknown";
        }

        if (!string.IsNullOrWhiteSpace(player.NickName))
        {
            return player.NickName;
        }

        return $"Player {player.ActorNumber}";
    }
}