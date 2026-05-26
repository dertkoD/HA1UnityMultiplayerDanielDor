using System;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RoomItemUI : MonoBehaviour
{
    [Header("Texts")]
    [SerializeField] private TMP_Text roomNameText;
    [SerializeField] private TMP_Text playerCountText;
    [SerializeField] private TMP_Text roomStateText;

    [Header("Button")]
    [SerializeField] private Button joinButton;

    private string roomName;
    private Action<string> joinRequested;

    public void Setup(RoomInfo room, bool allowJoinButton, Action<string> onJoinRequested)
    {
        roomName = room.Name;
        joinRequested = onJoinRequested;

        int currentPlayers = room.PlayerCount;
        int maxPlayers = room.MaxPlayers;
        bool hasPlayerLimit = maxPlayers > 0;
        bool isFull = hasPlayerLimit && currentPlayers >= maxPlayers;
        bool canJoin = allowJoinButton && room.IsVisible && room.IsOpen && !isFull;

        roomNameText.text = room.Name;
        playerCountText.text = hasPlayerLimit
            ? $"{currentPlayers} / {maxPlayers}"
            : $"{currentPlayers} / ∞";

        if (!room.IsVisible)
        {
            roomStateText.text = "Hidden";
        }
        else if (!room.IsOpen)
        {
            roomStateText.text = "Closed";
        }
        else if (isFull)
        {
            roomStateText.text = "Full";
        }
        else
        {
            roomStateText.text = "Open";
        }

        joinButton.interactable = canJoin;
        joinButton.onClick.RemoveAllListeners();
        joinButton.onClick.AddListener(HandleJoinClicked);
    }

    private void HandleJoinClicked()
    {
        joinRequested?.Invoke(roomName);
    }
}
