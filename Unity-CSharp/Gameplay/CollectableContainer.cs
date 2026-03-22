using System;
using System.Collections;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.UI;
using Input = InputWrapper; 

public class CollectableContainer : MonoBehaviourPunCallbacks
{
    [Header("Respawn")] [SerializeField] public bool _respawn = true;
    
    [Header("Setup")]
    private const float PARTICLE_DURATION = 0.5f;
    [SerializeField] private CollectableData _collectableData;
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private ParticleSystem _particleSystem;

    [Header("Cooldown")]
    [SerializeField] private Canvas _cooldownCanvas;
    [SerializeField] private Image _countDownImage;
    [SerializeField] private Color _enabledColor;
    [SerializeField] private Color _disabledColor;

    private Collectable _collectable;    


    private float spawnOrRespawnTimeLeft;
    private bool didFirstSpawnDelay = false;
    
    private void Start()
    {
        SetCollectableType();
        
        _spriteRenderer.sprite = _collectableData.CollectableImage;
        _audioSource.clip = _collectableData.CollectedSound;
        _particleSystem.textureSheetAnimation.SetSprite(0, _collectableData.CollectableImage);

        
        if (PhotonNetwork.IsMasterClient)
        {
            /*
            spawnTimeLeft = _collectableData.SpawnDelay;
            _collectable.IsConsumed = true;*/

            bool _consumed = _collectableData.SpawnDelay > 0; // If spawn delay = 0, spawn active, if there is a spawn delay, spawn inactive
            bool _didFirstSpawnDelay = !_consumed;
            
            photonView.RPC("RPC_Buffered_State_Update", RpcTarget.AllBuffered, _consumed, _collectableData.SpawnDelay, _didFirstSpawnDelay);
        }
    }
    
    private void SetCollectableType()
    {
        if (_collectableData is HealCollectableData)
        {
            _collectable = new HealCollectable(_collectableData);
        }
        else if (_collectableData is MovementCollectableData)
        {
            _collectable = new MovementCollectable(_collectableData);
        }
        else if (_collectableData is ReloadCollectableData)
        {
            _collectable = new ReloadCollectable(_collectableData);
        }
        else if (_collectableData is ThrowableCollectableData)
        {
            _collectable = new ThrowableCollectable(_collectableData);
        } else if (_collectableData is DamageCollectableData)
        {
            _collectable = new DamageCollectable(_collectableData);
        }
    }
    
    
    public void Master_CallImmediateRespawn() // FFA
    {
        if (!PhotonNetwork.IsMasterClient)
            return;
        
        photonView.RPC("RPC_Buffered_State_Update", RpcTarget.AllBuffered, false, 0f, true); // consumed, spawnTimeLeft, firstSpawn
     
    }
    
    public void ResetCollectable()
    {
        if (_collectable != null)
        {
            _collectable.ResetCollectableEffects();
        }
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        base.OnPlayerEnteredRoom(newPlayer);
        
        if (PhotonNetwork.IsMasterClient)
            photonView.RPC("RPC_Buffered_State_Update", newPlayer, _collectable.IsConsumed, spawnOrRespawnTimeLeft, didFirstSpawnDelay); // Send new player the current time

    }

    public void ConsumeCollectable(GameObject player)
    {
        var pv = player.GetComponent<PhotonView>();

        photonView.RPC("RPC_Master_Client_Consume", RpcTarget.MasterClient, pv.ViewID);
    }

    private void Update()
    {
        spawnOrRespawnTimeLeft = Mathf.Max(spawnOrRespawnTimeLeft - Time.deltaTime, 0);

        if (spawnOrRespawnTimeLeft <= 0 && _collectable.IsConsumed)
        {
            _collectable.Spawn(); // ~ IsConsumed = false
            didFirstSpawnDelay = true;
            
            if (PhotonNetwork.IsMasterClient)
                photonView.RPC("RPC_Buffered_State_Update", RpcTarget.AllBuffered, _collectable.IsConsumed, spawnOrRespawnTimeLeft, didFirstSpawnDelay);

        }

        UpdateCollectableUI();
    }

    private void UpdateCollectableUI()
    {
        bool _collectableActive = !_collectable.IsConsumed;
        
        _spriteRenderer.color = _collectableActive ? _enabledColor : _disabledColor;
        _spriteRenderer.enabled = true;

        
        // Countdown UI
        float totalTimeToUse = didFirstSpawnDelay || _collectableData.SpawnDelay <= 0
            ? _collectableData.RespawnTime
            : _collectableData.SpawnDelay;
        
        _countDownImage.fillAmount = Mathf.Lerp(0, 1, spawnOrRespawnTimeLeft / totalTimeToUse);
        _cooldownCanvas.gameObject.SetActive(spawnOrRespawnTimeLeft > 0);
    }
    

    private IEnumerator PlayParticleSystem(float duration)
    {
        float timeLeft = duration;
        do
        {
            _particleSystem.Play();
            timeLeft -= Time.deltaTime;
            yield return new WaitForEndOfFrame();
        }
        while (timeLeft > 0);
        _particleSystem.Stop();
    }

    [PunRPC]
    private void RPC_Master_Client_Consume(int photonViewId)
    {
        if (_collectable.IsConsumed) return; // Return if already consumed

        spawnOrRespawnTimeLeft = _collectableData.RespawnTime;
        _collectable.IsConsumed = true;
        
        photonView.RPC("RPC_Buffered_State_Update", RpcTarget.AllBuffered, _collectable.IsConsumed,spawnOrRespawnTimeLeft, didFirstSpawnDelay);

        
        PhotonView pv = PhotonView.Find(photonViewId);
        photonView.RPC("RPC_Player_Consume", pv.Owner, photonViewId); // TO PV owner to do action

        
        if (!_respawn)
            StartCoroutine(Master_WaitForParticleAndPhotonDestroy());
    }

    IEnumerator Master_WaitForParticleAndPhotonDestroy() // For collectables that don't respawn
    {
        _spriteRenderer.gameObject.SetActive(false);
        
        yield return new WaitForSeconds(Mathf.Max(PARTICLE_DURATION, _audioSource.clip.length)); // Wait for both particle and SFX to play
        
        if (PhotonNetwork.IsMasterClient)
            PhotonNetwork.Destroy(gameObject);
    }

    public override void OnMasterClientSwitched(Photon.Realtime.Player newMasterClient)
    {
        base.OnMasterClientSwitched(newMasterClient);
        
        if (Equals(newMasterClient, PhotonNetwork.LocalPlayer) || PhotonNetwork.IsMasterClient)
            photonView.RPC("RPC_Buffered_State_Update", RpcTarget.AllBuffered, _collectable.IsConsumed, spawnOrRespawnTimeLeft, didFirstSpawnDelay); // Make a new buffered RPC

    }
    
    [PunRPC]
    private void RPC_Player_Consume(int photonViewId)
    {
        PhotonView pv = PhotonView.Find(photonViewId);
        _collectable.Consumed(pv.gameObject);
        
        _audioSource.Play();
        StartCoroutine(PlayParticleSystem(PARTICLE_DURATION));

    }

    [PunRPC]
    public void RPC_Buffered_State_Update(bool _consumed, float _spawnTimeLeft, bool _didFirstSpawn)
    {
        didFirstSpawnDelay = _didFirstSpawn;

        spawnOrRespawnTimeLeft = _spawnTimeLeft;
        
        if (_collectable.IsConsumed == _consumed) // Is there a change?
            return;

        _collectable.IsConsumed = _consumed;

        #region Audio/VFX on consume

        if (_consumed)
        {
            //_audioSource.Play();
            //StartCoroutine(PlayParticleSystem(PARTICLE_DURATION));
        }

        #endregion
    }
    
}