using Photon.Pun;
using Photon.Realtime;
using Photon.Pun.UtilityScripts;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(PhotonView))]
public abstract class GameController : MonoBehaviourPunCallbacks
{
    public Dictionary<byte,GameTeam> GameTeams { get; private set; }
    
    [Header("General")]
    [SerializeField] protected float _gameoverScore;
    [SerializeField] protected float _gameoverDuration;
    [SerializeField] protected bool _isGameEnding;

    [Header("Game UI")]
    [SerializeField] List<TMP_Text> _teamScoreUI;
    public List<TMP_Text> TeamScoreUI { get { return _teamScoreUI; } private set { _teamScoreUI = value; } }
    [SerializeField] protected TMP_Text _gameClockText;

    protected abstract void DisplayTeamScore(byte teamCode);
    protected abstract void CheckGameState();

    #region Setup Methods
    protected virtual void Setup()
    {
        Debug.Log($"Setup GameController");
        GameTeams = SetupGameTeams();
    }
    #endregion

    #region Protected Methods
    protected Dictionary<byte, GameTeam> SetupGameTeams()
    {
        Dictionary<byte, GameTeam> currentTeams = new Dictionary<byte, GameTeam>();
        PhotonTeam[] teams = PhotonTeamsManager.Instance.GetAvailableTeams();
        if (teams != null)
        {
            foreach (var team in teams)
            {
                currentTeams.Add(team.Code, 
                        new GameTeam {
                            Code = team.Code,
                            Score = 0, 
                            ScoreBoard = TeamScoreUI[team.Code] 
                        });
            }            
        }
        return currentTeams;
    }
    protected void CleanupGame()
    {
        ProjectileManager.get.DestroyAllProjectiles();
        PlayerManager.Instance.DestroyAllLocalNetworkPlayers();
    }
    protected IEnumerator WaitAndLoadLobby(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        PhotonNetwork.LoadLevel(SETTINGS.MAIN_MENU_SCENE);
    }
    protected void AwardTeamPoint(byte teamCode)
    {
        if (!GameTeams.ContainsKey(teamCode)) return;
        
        Debug.Log($"Awarding point to Team {teamCode}");
        GameTeams[teamCode].Score = ++GameTeams[teamCode].Score;
        DisplayTeamScore(teamCode);
        GetComponent<PhotonView>().RPC("RPC_SyncTeamPoint", RpcTarget.All, teamCode, GameTeams[teamCode].Score);
    }
    protected void SetWinners(byte teamCode)
    {
        PhotonTeam winTeam = null;
        if (PhotonTeamsManager.Instance.TryGetTeamByCode(teamCode, out winTeam))
        {
            int teamSize = PhotonTeamsManager.Instance.GetTeamMembersCount(teamCode);

            int[] winners = new int[teamSize];
            Player[] players = new Player[teamSize];

            if (PhotonTeamsManager.Instance.TryGetTeamMembers(teamCode, out players))
            {
                for (int i = 0; i < players.Length; i++)
                {
                    winners[i] = players[i].ActorNumber;
                }
            }

            ExitGames.Client.Photon.Hashtable winnerRoomProperty = new ExitGames.Client.Photon.Hashtable()
            { {SETTINGS.PHOTON_CURRENT_WINNERS, winners} };
            PhotonNetwork.CurrentRoom.SetCustomProperties(winnerRoomProperty);
        }
    }
    #endregion

    #region RPC Methods
    [PunRPC]
    protected void RPC_SyncTeamPoint(byte teamCode, int score)
    {
        if (!GameTeams.ContainsKey(teamCode)) return;

        GameTeams[teamCode].Score = score;
        DisplayTeamScore(teamCode);
    }
    [PunRPC]
    protected void RPC_DisplayWin(byte teamCode)
    {
        SetWinners(teamCode);
        UIManager.Instance.AddInfoText($"[Team {teamCode + 1}] won the match!");
        UIManager.Instance.AddInfoText("returning to lobby...");
        CleanupGame();
    }
    #endregion
}