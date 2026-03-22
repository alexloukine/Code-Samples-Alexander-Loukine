using Photon.Pun;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PhotonView))]
public abstract class AoE : MonoBehaviourPun
{    
    [SerializeField] protected ScriptableObject _aoeData;
    [SerializeField] protected ParticleSystem _aoeParticleSystem;
    [SerializeField] protected Vector2 _scaleRatio;
    [SerializeField] protected float _defaultLifeSpan;
    [SerializeField] protected bool _isSetup;
    protected string _scriptableId;
    protected bool _isPulsing;
    protected float _aoeRange;
    protected float _pulseLength;
    protected float _value;
    protected Coroutine _pulseCoroutine;

    protected virtual void OnDestroy()
    {
        if (_pulseCoroutine != null)
            StopCoroutine(_pulseCoroutine);
    }

    public abstract void Initialize(ScriptableObject aoeData, float range, int fromViewID);
    [PunRPC]
    protected abstract void RPC_SetUp(string scriptableId, float range, int fromViewID);
    protected abstract void Setup(ScriptableObject aoeData, float range);
    [PunRPC]
    public void RPC_StartAoE(int fromViewID)
    {
        _aoeParticleSystem.Play();
        if (_isPulsing)
            _pulseCoroutine = StartCoroutine(Coroutine_Pulse());
        else
        {
            foreach (var player in GetImpactedPlayers())
            {
                ImpactPlayer(player);
            }
        }
    }
    protected abstract void ImpactPlayer(GameObject player);
    protected abstract IEnumerator Coroutine_Pulse();
    protected List<GameObject> GetImpactedPlayers()
    {
        List<GameObject> impactedPlayers = new List<GameObject>();
        Collider2D[] collidersHit = Physics2D.OverlapCircleAll(transform.position, _aoeRange);

        foreach (var hit in collidersHit)
        {
            if (hit.GetComponent<AvatarMain>() != null || hit.GetComponent<CustomBotMain>())
            {
                impactedPlayers.Add(hit.gameObject);
            }
        }
        return impactedPlayers;
    }
    protected void DestroySelf()
    {
        PhotonNetwork.Destroy(gameObject);
    }
}
