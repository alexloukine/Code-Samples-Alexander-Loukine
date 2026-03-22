using System.Collections;
using System.IO;
using UnityEngine;
using Photon.Pun;
using System;
using ExitGames.Client.Photon;
using Photon.Pun.UtilityScripts;
using Photon.Realtime;
using Hashtable = ExitGames.Client.Photon.Hashtable;
using Input = InputWrapper; 

public class NetworkPlayer : MonoBehaviourPun
{
    public GameObject myAvatar;
    public Player owner;
    [SerializeField] private int _playerLifeLimit;
    public int round = 1;
    public int kills = 0;
    public int deaths = 0;
    private UIGameSummary uiGameSummary;
    [SerializeField] private AvatarCamera _avatarCameraPrefab;
    public AvatarCamera PlayerCamera { get; set; }

    public static Action<int> OnPlayerKilled = delegate { };
    public static Action<int, NetworkPlayer> OnOutOfLives = delegate { };
    public static Action OnPlayerJoined = delegate { };
    
    private void Awake()
    {
        uiGameSummary = FindObjectOfType<UIGameSummary>(true);
    }

    IEnumerator Start()
    {
        owner = photonView.Owner;
        if (photonView.IsMine)
        {
            if (IngameTeamAssigner.Instance != null)
                yield return new WaitUntil(() => PhotonNetwork.LocalPlayer.GetPhotonTeam() != null); // Wait for team to be assigned before spawning player

            PlayerManager.Instance.photonView.RPC("RPC_Spawn_Master", RpcTarget.MasterClient, photonView.ViewID, photonView.ControllerActorNr, "RPC_SpawnClient");
            uiGameSummary.SetRoundUI(round);
            uiGameSummary.SetKillUI(kills);
            uiGameSummary.SetDeathUI(deaths);
        }
        PlayerManager.Instance.networkPlayers.Add(this);        
        photonView.RPC("RPC_PlayerJoined", RpcTarget.All);

        if (CaptureTheFlagGameController.Instance != null || FFAMatchGameController.Instance != null)
        {
            _playerLifeLimit = 9999;
        }
        else
        {
            _playerLifeLimit = PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(SETTINGS.PHOTON_LIFE_LIMIT, out var lifeLimit) ? (int)lifeLimit : 1;        

        }
    }

    private void Update()
    {
        if (!photonView.IsMine) return;

        uiGameSummary.SetRoundUI(round);
        uiGameSummary.SetKillUI(kills);
        uiGameSummary.SetDeathUI(deaths);
    }

    void OnDestroy()
    {
        PlayerManager.Instance.networkPlayers.Remove(this);
    }

    public void SpawnAvatar(int spawnIndex, bool canHeal = true)
    {
        object[] initData = new object[] { photonView.ViewID };
        (Vector3 spawnPos, Quaternion spawnRot) = PlayerManager.Instance.GetValidSpawnPoint(spawnIndex, owner);

        myAvatar = PhotonNetwork.Instantiate(Path.Combine("PrefabsPhoton", "Avatar"), spawnPos, spawnRot, 0, initData);

        PlayerCamera = Instantiate(_avatarCameraPrefab);
        PlayerCamera.Initialize(myAvatar.transform);

        var camera = PlayerCamera.GetComponent<Camera>();
        myAvatar.GetComponent<AvatarMovement>().SetMovementCamera(camera);
        myAvatar.GetComponent<AvatarThrowableHolder>().SetMovementCamera(camera);
        myAvatar.GetComponent<AvatarTargetTeammates>().SetMovementCamera(camera);
        myAvatar.GetComponentInChildren<Heal>().ToggleHealing(canHeal);
    }

    [PunRPC]
    public void RPC_RespawnAvatar(int spawnIndex, PhotonMessageInfo info)
    {
        Debug.Log($"{info.Sender.NickName}: RPC_RespawnAvatar at SentServerTime: {info.SentServerTime}, currentServerTime: {PhotonNetwork.Time}, Time: {Time.time}");

        if (deaths < _playerLifeLimit)
            StartCoroutine(Respawn(spawnIndex, 5f));
        else
        {
            OnOutOfLives?.Invoke(info.Sender.ActorNumber, this);            
        }
    }
    
    [PunRPC]
    public void RPC_RespawnAvatarImmediate(int spawnIndex, PhotonMessageInfo info)
    {
        Debug.Log($"{info.Sender.NickName}: RPC_RespawnAvatar at SentServerTime: {info.SentServerTime}, currentServerTime: {PhotonNetwork.Time}, Time: {Time.time}");

        if (deaths < _playerLifeLimit)
            StartCoroutine(Respawn(spawnIndex, 0f));
        else
        {
            OnOutOfLives?.Invoke(info.Sender.ActorNumber, this);            
        }
    }

    [PunRPC]
    private void RPC_PlayerJoined()
    {
        OnPlayerJoined?.Invoke();
    }

    IEnumerator Respawn(int spawnIndex, float respawnDelay)
    {
        (Vector3 spawnPos, Quaternion spawnRot) = PlayerManager.Instance.GetValidSpawnPoint(spawnIndex, owner);

        myAvatar.transform.position = spawnPos;
        myAvatar.transform.rotation = spawnRot;
        yield return new WaitForSeconds(respawnDelay);

        AvatarMain _myAvatarMain = myAvatar.GetComponent<AvatarMain>();
        
        _myAvatarMain.currentHealth = _myAvatarMain._defaultMaxHealth;
        _myAvatarMain.maxHealth = _myAvatarMain._defaultMaxHealth;
        _myAvatarMain.shouldRespawn = true;

        AvatarVFX _myAvatarVFX = myAvatar.GetComponent<AvatarVFX>();
        
        _myAvatarVFX.SetDamageFX(false);
        _myAvatarVFX.UpdateOverhealFXAmount(0);

        
        
        foreach(GameObject weapon in myAvatar.GetComponent<AvatarWeaponSwitch>().weapons)
        {
            var weaponComp = weapon.GetComponent<Weapon>();
            if(weaponComp != null)
            {
                weaponComp.AddShotsToClip(weaponComp.maxShotsInClip);
            }
        }
        myAvatar.SetActive(true);
        yield break;
    }

    public void Survive_GotKill()
    {
        kills++;
        uiGameSummary.DisplayKillNotification();

        if (BotWaveManager.Instance != null) // Survival mode
        { BotWaveManager.Instance.OnLocalPlayerGotKill(); }
    }

    [PunRPC]
    public void RPC_OnPlayerKilled(int playerKilledActorNr, int killerActorNr, PhotonMessageInfo info)
    {
        foreach (NetworkPlayer player in PlayerManager.Instance.networkPlayers)
        {
            Debug.Log($"Check plyr: {player}, Killer ActorNr: {killerActorNr}, Killed ActorNr: {playerKilledActorNr}");
            
            player.round++;
            if (player.photonView.ControllerActorNr == killerActorNr && 
                player.photonView.ControllerActorNr != playerKilledActorNr)
            {
                player.kills++;
                Debug.Log($"You got a kill! {kills}, {player.photonView.ControllerActorNr} = {PhotonNetwork.LocalPlayer.ActorNumber}");

                if (player.photonView.ControllerActorNr == PhotonNetwork.LocalPlayer.ActorNumber)
                {
                    Debug.Log($"You really got a kill! {kills}");
                    
                    AddSyncedKillToLocalPlayer();

                    Debug.Log($"You really got a kill --> display notification");

                    
                    // Backup
                    if (uiGameSummary == null)
                        uiGameSummary = FindObjectOfType<UIGameSummary>(true);

                    uiGameSummary.DisplayKillNotification();

                }
            }
            else if (player.photonView.ControllerActorNr == playerKilledActorNr)
            {
                player.deaths++;

                if (player.photonView.ControllerActorNr == PhotonNetwork.LocalPlayer.ActorNumber)
                {
                    AddSyncedDeathToLocalPlayer();
                }

            }
        }
        Debug.Log($"Killer actor number {killerActorNr}");        
        OnPlayerKilled?.Invoke(playerKilledActorNr);
    }


    #region KD / Via Custom Props
    
    private void AddSyncedDeathToLocalPlayer()
    {
        if (CaptureTheFlagGameController.Instance == null && FFAMatchGameController.Instance == null)
            return;
        
        if (FFAMatchGameController.Instance != null && (!FFAMatchGameController.IsGameStarted || FFAMatchGameController.IsGameEnded))
            return;
        
        if (CaptureTheFlagGameController.Instance != null && (!CaptureTheFlagGameController.IsGameStarted || CaptureTheFlagGameController.IsGameEnded))
            return;
        
        Player localPlayer = PhotonNetwork.LocalPlayer;
        ExitGames.Client.Photon.Hashtable playerProperties = localPlayer.CustomProperties;


        int _newDeaths = 0; // The total player kills after the new score is added (below)
        
        if (playerProperties.ContainsKey("Deaths"))
        {
            // If "deaths" property exists, increment it
            _newDeaths = (int)playerProperties["Deaths"] + 1;
            playerProperties["Deaths"] = _newDeaths;
        }
        else
        {
            // If "deaths" property does not exist, initialize it to 1
            _newDeaths = 1;
            playerProperties["Deaths"] = _newDeaths;
        }

        // Update the local player's custom properties on the network
        localPlayer.SetCustomProperties(playerProperties);
    }

    // This is used for FFA in leaderboards
    private void AddSyncedKillToLocalPlayer()
    {
        Debug.Log("Got Kil 1");
        
        GameSaver.Instance.OnGotKill(); // STAT SAVE
        
        Debug.Log("Got Kil 1.01");

        
        MatchStatsManager.Instance.OnGotKill();
        
        Debug.Log("Got Kil 1.02");

        
        if (CaptureTheFlagGameController.Instance == null && FFAMatchGameController.Instance == null)
            return;
        
        Debug.Log("Got Kil 1.1");

        
        if (FFAMatchGameController.Instance != null && (!FFAMatchGameController.IsGameStarted || FFAMatchGameController.IsGameEnded))
            return;
        
        Debug.Log("Got Kil 1.2");

        
        if (CaptureTheFlagGameController.Instance != null && (!CaptureTheFlagGameController.IsGameStarted || CaptureTheFlagGameController.IsGameEnded))
            return;
        
        Debug.Log("Got Kil 2");

        
        Player localPlayer = PhotonNetwork.LocalPlayer;
        ExitGames.Client.Photon.Hashtable playerProperties = localPlayer.CustomProperties;


        int _newKills = 0; // The total player kills after the new score is added (below)
        
        if (playerProperties.ContainsKey("Kills"))
        {
            // If "kills" property exists, increment it
            _newKills = (int)playerProperties["Kills"] + 1;
            playerProperties["Kills"] = _newKills;
            
            Debug.Log($"Got Kil 3 {_newKills}");

        }
        else
        {
            // If "kills" property does not exist, initialize it to 1
            _newKills = 1;
            playerProperties["Kills"] = _newKills;
            
            Debug.Log($"Got Kil 3 {_newKills}");

        }
        
        Debug.Log("Got Kil 4");

        
        

        // Update the local player's custom properties on the network
        localPlayer.SetCustomProperties(playerProperties);
        
        if (FFAMatchGameController.MatchPoint && _newKills >= FFAMatchGameController.MatchPointScoreToWin)
            FFAMatchGameController.Instance.LocalPlayerReachedTieBreakerScore();
    }
    

    #endregion

    [PunRPC]
    public void RPC_Die(PhotonMessageInfo info)
    {
        Debug.Log($"RPC_Die at SentServerTime: {info.SentServerTime}, currentServerTime: {PhotonNetwork.Time}, Time: {Time.time}");
        myAvatar.GetComponent<AvatarMain>().InstantiateDieParticle();
        myAvatar.SetActive(false);
    }
}