using Photon.Realtime;
using TMPro;
using UnityEngine;

public class PlayerItemUI : MonoBehaviour
{
    [Header("Texts")]
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text playerStatusText;
    [SerializeField] private TMP_Text masterClientText;

    public void Setup(Player player, Player masterClient)
    {
        string displayName = string.IsNullOrWhiteSpace(player.NickName)
            ? $"Player {player.ActorNumber}"
            : player.NickName;

        if (player.IsLocal)
        {
            displayName += " (You)";
        }

        playerNameText.text = displayName;
        playerStatusText.text = "In Room";

        bool isMasterClient = masterClient != null && player.ActorNumber == masterClient.ActorNumber;

        if (masterClientText != null)
        {
            masterClientText.gameObject.SetActive(isMasterClient);
            masterClientText.text = isMasterClient ? "Host" : string.Empty;
        }
    }
}
