using Photon.Pun;
using System.Collections;
using UnityEngine;
using Input = InputWrapper;

public class AvatarMovement : MonoBehaviourPun, IPunObservable
{
    [Header("General")]
    public float baseMoveSpeed;
    [SerializeField] private float _maxMoveSpeed;
    [SerializeField] private float _currentMoveSpeed;
    public float MaxMoveSpeed { get { return _maxMoveSpeed; } private set { _maxMoveSpeed = value; } }
    public float CurrentMoveSpeed { get { return _currentMoveSpeed; } private set { _currentMoveSpeed = value; } }
    [SerializeField] private float currentSlowRatio;

    private Vector2 moveDirection;
    [SerializeField] private Transform _avatarModel;
    [SerializeField] private Rigidbody2D body = null;
    [SerializeField] private Camera _avatarCamera = null;
    [SerializeField] private float angleOffset = 0;

    private float currentDistance;    
    private Quaternion targetRotation;

    private Vector2 mousePosition;
    private Vector2 mouseScreenPosition;
    private Vector2 priorMouseScreenPosition;
    private Coroutine moveModifyCoroutine;
    private bool isModifyingSpeed;

    private FootstepManager footstepManager;

    void Awake()
    {
        CurrentMoveSpeed = MaxMoveSpeed = baseMoveSpeed;
        footstepManager = FindObjectOfType<FootstepManager>();

        if (footstepManager == null)
        {
            Debug.LogError("FootstepManager not found in the scene. Please add a FootstepManager to the scene.");
        }
    }

    private void OnDisable()
    {
        if (moveModifyCoroutine != null)
            StopCoroutine(moveModifyCoroutine);
        
        CurrentMoveSpeed = MaxMoveSpeed;
    }

    void Update()
    {
        if (photonView.IsMine)
        {
            ProcessInputs();
        }
    }

    void FixedUpdate()
    {
        if (photonView.IsMine)
            LocalMovement();
    }

    void ProcessInputs()
    {
        var controls = KeybindController.Instance.Keybinds.Binds;
        moveDirection = Vector2.zero;

        if (!GameChat.Instance || !GameChat.IsTyping)
        {
            if (Input.GetKey(controls["moveForward"]))
                moveDirection += Vector2.up;
            if (Input.GetKey(controls["moveBackward"]))
                moveDirection -= Vector2.up;
            if (Input.GetKey(controls["moveRight"]))
                moveDirection += Vector2.right;
            if (Input.GetKey(controls["moveLeft"]))
                moveDirection -= Vector2.right;
        }
        
        moveDirection.Normalize();

        mouseScreenPosition = Input.mousePosition;

        if (moveDirection.magnitude > 0.1f)
        {
            PlayFootstepSound();
        }
    }

    void PlayFootstepSound()
    {
        Vector3 playerPosition = transform.position;
        var (clip, pitch, volume) = footstepManager.GetFootstepSoundByPosition(playerPosition);
        if (clip != null)
        {
            float multiplier = baseMoveSpeed / CurrentMoveSpeed;
            
            SoundManager.get.PlaySoundOnRepeat(clip, photonView.ControllerActorNr, volume * 0.15f, 0.4f * multiplier, transform.position);
        }
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            if (moveDirection.magnitude > 0.1f)
                stream.SendNext((byte)1);
            else
                stream.SendNext((byte)0);

            stream.SendNext(baseMoveSpeed / CurrentMoveSpeed);
        }
        else
        {
            byte hasMoved = (byte)stream.ReceiveNext();
            float multiplier = (float)stream.ReceiveNext();

            if (hasMoved == 1)
            {
                var footstepData = FootstepManager.Instance.GetFootstepSoundByPosition(transform.position);

                AudioClip clip = footstepData.Item1;
                float pitch = footstepData.Item2;
                float volume = footstepData.Item3;
                
                SoundManager.get.PlaySoundOnRepeat(clip, photonView.ControllerActorNr, volume * 0.15f, 0.4f * multiplier, transform.position);
            }
        }
    }

    void LocalMovement()
    {
        body.velocity = new Vector2(moveDirection.x * CurrentMoveSpeed, moveDirection.y * CurrentMoveSpeed);

        if (priorMouseScreenPosition != mouseScreenPosition)
        {
            mousePosition = _avatarCamera.ScreenToWorldPoint(Input.mousePosition);            
            Vector2 aimDirection = mousePosition - body.position;
            float aimAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg + angleOffset;

            body.rotation = aimAngle;
            priorMouseScreenPosition = Input.mousePosition;
            currentDistance = Vector2.Distance(_avatarModel.position, mousePosition);
        }
    }

    public void SetMovementCamera(Camera camera)
    {
        _avatarCamera = camera;
    }

    public void UpdateMaxSpeed(float speed)
    {
        MaxMoveSpeed = speed;
    }

    public void UpdateMoveSpeed(float speed)
    {
        if (isModifyingSpeed) return;
        CurrentMoveSpeed = speed;
    }

    public void OverrideMoveSlow(float speed)
    {
        if (moveModifyCoroutine != null)
            StopCoroutine(moveModifyCoroutine);

        currentSlowRatio = 0;
        isModifyingSpeed = false;
        MaxMoveSpeed = speed;
    }

    public void ModifyMovementSpeed(float ratio, float duration)
    {
        if (currentSlowRatio > ratio) return;
        if (moveModifyCoroutine != null)
            StopCoroutine(moveModifyCoroutine);

        currentSlowRatio = ratio;
        float modifiedSpeed = MaxMoveSpeed * (1f - ratio);
        moveModifyCoroutine = StartCoroutine(Coroutine_ModifyMovementSpeed(modifiedSpeed, duration));
    }

    public void MultiplyMovementSpeed(float multiplier, float duration, bool isAoeMovementEffect)
    {
        if (isAoeMovementEffect)
        {
            ApplyMultiplyMovementSpeed(multiplier);
        }
        else
        {
            StartCoroutine(Coroutine_MultiplyMovementSpeed(multiplier, duration));
        }
    }
    
    private IEnumerator Coroutine_ModifyMovementSpeed(float modifiedSpeed, float duration)
    {
        float time = 0;
        isModifyingSpeed = true;
        CurrentMoveSpeed = modifiedSpeed;        
        while (time < duration)
        {
            time += Time.deltaTime;
            yield return null;
        }
        CurrentMoveSpeed = MaxMoveSpeed;
        currentSlowRatio = 0;
        isModifyingSpeed = false;
        moveModifyCoroutine = null;
    }
    
    public void ResetMultiplySpeed()
    {
        if (isModifyingSpeed)
            CurrentMoveSpeed = MaxMoveSpeed * (1f - currentSlowRatio) * 1;
        else
            CurrentMoveSpeed = MaxMoveSpeed * 1;
    }

    private IEnumerator Coroutine_MultiplyMovementSpeed(float multiplier, float duration)
    {
        float time = 0;
        while (time < duration)
        {
            ApplyMultiplyMovementSpeed(multiplier);

            time += Time.deltaTime;
            yield return null;
        }
        CurrentMoveSpeed = MaxMoveSpeed;
    }

    private void ApplyMultiplyMovementSpeed(float multiplier)
    {
        if (isModifyingSpeed)
            CurrentMoveSpeed = MaxMoveSpeed * (1f - currentSlowRatio) * multiplier;
        else
            CurrentMoveSpeed = MaxMoveSpeed * multiplier;
    }
}
