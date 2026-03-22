using Photon.Pun;
using System;
using System.Collections;
using UnityEngine;

public class Throwable : MonoBehaviourPun, IThrowable
{    
    [SerializeField] private ThrowableData _throwableData;
    public ThrowableData ThrowableData { get { return _throwableData; } protected set { _throwableData = value; } }
    private SpriteRenderer _spriteRenderer;
    public SpriteRenderer SpriteRenderer { get { return _spriteRenderer; } protected set { _spriteRenderer = value; } }
    protected Transform _throwableHolder;
    protected bool _isHeld;

    protected Rigidbody2D _rigidbody;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody2D>();
        SpriteRenderer = GetComponent<SpriteRenderer>();
    }

    protected virtual void Update()
    {
        if(_isHeld)
            transform.position = _throwableHolder.position;
    }

    public virtual void Initialize(ThrowableData throwableData, Transform throwableHolder)
    {
        ThrowableData = throwableData;
        _spriteRenderer.sprite = ThrowableData.ThrowableFullSprite;
        _isHeld = true;
        _throwableHolder = throwableHolder;
    }

    public virtual void Ready()
    {

    }

    public virtual void ThrowTowards(Vector2 target, Vector2 moveDirection)
    {
        _isHeld = false;
        Debug.Log($"Throwing towards {target.x} , {target.y}");
        Debug.Log($"Player throwing move direction {moveDirection.x} , {moveDirection.y}");

        Vector2 newTarget = target;
        float targetDistance = Vector2.Distance(transform.position, target);
        Debug.Log($"Throw distance at {Vector2.Distance(transform.position, target)} and its {targetDistance} away");
        if (Vector2.Distance(transform.position, target) > _throwableData.ThrowRange)
        {
            newTarget.x = transform.position.x + _throwableData.ThrowRange * (target.x - transform.position.x);
            newTarget.y = transform.position.y + _throwableData.ThrowRange * (target.y - transform.position.y);
            Debug.Log($"The target {target} is to far away. Switching to {newTarget}");
        }

        Vector2 currentPos = new Vector2 { x = transform.position.x, y = transform.position.y };
        Vector2 forceTowards = (newTarget - currentPos).normalized;

        float throwDirection = Vector2.Dot(moveDirection.normalized, forceTowards);
        float throwMultiplier = throwDirection  > 0 ? throwDirection + ThrowableData.ThrowModifier : 1;
        Debug.Log($"Throw multiplier {throwMultiplier}");
        forceTowards = forceTowards * (Math.Abs(throwMultiplier));

        float ratio = Mathf.Clamp(targetDistance / _throwableData.ThrowRange, 0.01f, 1f);
        ThrowAt(forceTowards, _throwableData.ThrowPower, _throwableData.ThrowTorque, ratio);
        StartCoroutine(ScaleOverTime(_throwableData.FlyTime));
        Destroy(gameObject, _throwableData.LifeTime);
    }

    private IEnumerator Throw(Vector2 targetPosition, float duration)
    {
        float time = 0;
        Vector2 startPosition = transform.position;

        while (time < duration)
        {
            transform.position = Vector2.Lerp(startPosition, targetPosition, time / duration);
            time += Time.deltaTime;
            yield return null;
        }
        transform.position = targetPosition;
    }

    private IEnumerator ScaleOverTime(float duration)
    {
        float time = 0;
        float scaleModifier = 1;
        Vector3 startScale = transform.localScale;

        while (time < duration)
        {
            scaleModifier = _throwableData.ScaleCurve.Evaluate(time);
            transform.localScale = startScale * scaleModifier;
            time += Time.deltaTime;
            yield return null;
        }
        transform.localScale = startScale;
    }

    private void ThrowAt(Vector2 targetDirection, float power, float torque, float ratio)
    {        
        Vector2 force = targetDirection * power * ratio;
        _rigidbody.AddForce(force, ForceMode2D.Impulse);

        float factor = Mathf.Clamp(1 / ratio, .5f, 1);
        float impulse = torque * factor;
        _rigidbody.AddTorque(impulse);

        Debug.Log($"Force {force}; Torque {impulse}; Ratio {ratio}");
    }
}