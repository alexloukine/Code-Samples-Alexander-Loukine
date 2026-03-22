using Photon.Pun;
using System.Collections;
using UnityEngine;
using Input = InputWrapper; 

public abstract class Grenade : Throwable
{
    private float _explodeTime;
    protected float ExplodeTime { get { return _explodeTime; } set { _explodeTime = value; } }
    private float _offset;
    protected float Offset { get { return _offset; } set { _offset = value; } }

    Coroutine _explodeCoroutine;

    protected override void Update()
    {
        base.Update();
    }

    protected virtual void OnEnable()
    {

    }

    protected virtual void OnDisable()
    {
        if (!photonView.IsMine) return;
        if(_explodeCoroutine != null)
            StopCoroutine(_explodeCoroutine);
    }
    public override void Initialize(ThrowableData throwableData, Transform throwableHolder)
    {
        base.Initialize(throwableData, throwableHolder);
        if (ThrowableData is GrenadeData)
        {
            GrenadeData grenadeData = (GrenadeData)ThrowableData;
            ExplodeTime = grenadeData.ExplodeTime;
        }

        if (!photonView.IsMine) return;
            _explodeCoroutine = StartCoroutine(BoomBoom(ExplodeTime));
    }
    private IEnumerator BoomBoom(float duration)
    {
        float time = 0;

        while (time < duration)
        {
            time += Time.deltaTime;
            yield return null;
        }
        BOOM();
    }
    protected abstract void BOOM();
    [PunRPC]
    protected abstract void RPC_Setup(string throwableId);
    public override void Ready() { }
}