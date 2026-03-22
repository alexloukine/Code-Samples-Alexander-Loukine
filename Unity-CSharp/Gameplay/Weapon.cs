using System;
using UnityEngine;
using Photon.Pun;
using TMPro;
using System.Linq;
using System.Collections.Generic;
using Input = InputWrapper;
using Random = UnityEngine.Random;

public class Weapon : MonoBehaviourPun
{
    [Header("General")]
    public WeaponData currentWeaponData;
    public WeaponType weaponType;
    public ProjectileType projectileType;
    public Transform firePoint;
    public SpriteRenderer weaponSpriteRenderer;
    public float fireForce;
    public float fireRate;
    public float preloadTimeOnSwitched;
    public bool manualShooting;
    public AudioClip switchClip;
    public AudioClip attackClip;
    public bool canFire;
    [SerializeField] private WeaponCollection weaponCollection;
    [HideInInspector] public float preloadTimeComplete;
    private float nextFire;
    private Animator anim;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private AvatarMain _avatarMain;
    [SerializeField] private NetworkPlayer controller;
    [SerializeField] private LayerMask ignoreMask;

    [Header("Spray")]
    public int numBulletsInShot = 1;
    public bool randomSpread = false;
    public float sprayAngle = 0f;
    [SerializeField] private Vector2 randomShotOffset = Vector2.zero;
    
    [Header("Muzzle Flash")]
    public MuzzleFlashAnimatedTexture muzzleFlashAnimatedTexture;


    [Header("Reload")]
    public bool autoReload;
    public bool canReload;
    public int maxShotsInClip = 7;
    public int reloadAmount;
    public float reloadTime = 1f;
    public AudioClip startReloadClip;
    public AudioClip reloadClip;
    [SerializeField] private int shotsInClip;
    public float reloadTimer = 0f;
    public bool isReloading = false;
    private Dictionary<string, KeyCode> controls;
    private TextMeshProUGUI txtReloading = null;

    [Header("Movement")]
    [Range(0.0f, 1.0f)] public float slowdownRatio;
    public float slowdownTime;
    [Range(0.0f, 1.0f)] public float weaponSlowdownRatio;
    [SerializeField] private AvatarMovement movement;
    private float slowdownTimer = 0f;

    [Header("Particle")]
    public Transform bulletExit;
    public GameObject psPrefab;

    [HideInInspector] public float currentDamageMultiplier = 1;
    private float damageMultiplierStartMatchTime;
    private float damageMultiplierDuration;

    public void SetDamageMultiplier(float _multiplier, float _duration)
    {        
        currentDamageMultiplier = _multiplier;
        damageMultiplierDuration = _duration;
        damageMultiplierStartMatchTime = TimeManager.Instance.CurrentTime;
    }

    public void ResetDamageMultiplier()
    {
        SetDamageMultiplier(1,0);
    }

    
    void Awake()
    {
        anim = GetComponent<Animator>();

        shotsInClip = maxShotsInClip;
        canReload = true;

        if (photonView.IsMine)
        {
            txtReloading = GameObject.Find("Canvas/txtReloading").GetComponent<TextMeshProUGUI>();
        }
    }

    void OnDisable()
    {
        isReloading = false;
    }

    void Start()
    {
        controller = _avatarMain.controller;
        controls = KeybindController.Instance.Keybinds.Binds;
    }

    void Update()
    {
        if (!photonView.IsMine) return;

        float timeElapsedSinceDamageMultiplierStart = Mathf.Abs(TimeManager.Instance.CurrentTime - damageMultiplierStartMatchTime);

        if (Math.Abs(currentDamageMultiplier - 1f) > 0.05f && timeElapsedSinceDamageMultiplierStart >= damageMultiplierDuration)
        {
            ResetDamageMultiplier();
        }
        
        CheckReload();
        ProcessInputs();
        
        CheckWeight();
        DisplayText();
    }

    [PunRPC]
    void RPC_OnShot(PhotonMessageInfo info)
    {
        anim.SetTrigger("Fire");
        Instantiate(psPrefab, bulletExit.position, bulletExit.rotation);

        SoundManager.get.PlaySound(attackClip, 0.5f, firePoint.position);
        
        muzzleFlashAnimatedTexture.PlayOneShot(currentWeaponData);

    }

    [PunRPC]
    void RPC_StartReload(PhotonMessageInfo info)
    {
        SoundManager.get.PlaySound(startReloadClip, 0.15f, firePoint.position);
    }

    [PunRPC]
    void RPC_OnReload(PhotonMessageInfo info)
    {
        SoundManager.get.PlaySound(reloadClip, 0.3f, firePoint.position);
    }

    [PunRPC]
    void RPC_SpawnParticles(bool blood, Vector3 pos, Quaternion rot, PhotonMessageInfo info)
    {
        Bullet bulletPrefab = ProjectileManager.get.projectilePrefabs[(int)projectileType].GetComponent<Bullet>();
        GameObject particlePrefab = null;
        if (blood)
            particlePrefab = ProjectileManager.get.particlePrefabs[(int)bulletPrefab.particleBlood];
        else
            particlePrefab = ProjectileManager.get.particlePrefabs[(int)bulletPrefab.particleDust];


        for (int i = 0; i < numBulletsInShot; ++i)
        {
            Instantiate(particlePrefab, pos, rot);
        }
    }

    private void HandleRoundCountDown()
    {
        canFire = false;
    }
    private void HandleRoundStart()
    {
        canFire = true;
    }

    void ProcessInputs()
    {
        if (!canFire) return;
        bool playerFires = false;

        if (manualShooting)
        {
            playerFires = Input.GetKeyDown(controls["shoot"]);
        }
        else
        {
            playerFires = Input.GetKey(controls["shoot"]);
        }

        if (playerFires && Time.time >= preloadTimeComplete && Time.time >= nextFire && shotsInClip > 0)
        {
            Fire();
            //UIManager.get.AddInfoText("Fire!!!");
            photonView.RPC("RPC_OnShot", RpcTarget.All);

            isReloading = false;
            --shotsInClip;
            nextFire = Time.time + fireRate;
            movement.ModifyMovementSpeed(slowdownRatio, slowdownTime);
        }

        if (ShouldStopReloading())
        {
            isReloading = false;
        }
        else if (Time.time > nextFire && shotsInClip < maxShotsInClip && !isReloading)
        {
            if ((!GameChat.Instance || !GameChat.IsTyping) && (Input.GetKeyDown(controls["reload"]) && !isReloading) || (shotsInClip == 0 && autoReload && canReload))
            {
                reloadTimer = 0f;
                isReloading = true;
                photonView.RPC("RPC_StartReload", RpcTarget.All);
            }
        }
    }

    void CheckReload()
    {
        if (!isReloading)
            return;

        reloadTimer += Time.deltaTime;
        if (reloadTimer >= reloadTime)
        {
            photonView.RPC("RPC_OnReload", RpcTarget.All);
            shotsInClip += reloadAmount;
            shotsInClip = Mathf.Min(shotsInClip, maxShotsInClip);
            reloadTimer -= reloadTime;
        }

        if (shotsInClip == maxShotsInClip)
        {
            isReloading = false;
        }
    }

    private bool ShouldStopReloading()
    {
        bool shouldStopReloading = false;

        if (!GameChat.Instance || !GameChat.IsTyping){
            if (Input.GetKeyDown(controls["cancelAction"]))
                shouldStopReloading = true;
            else if (Input.GetKeyDown(controls["heal"]))
                shouldStopReloading = true;
            else if (Input.GetKey(controls["shoot"]) && shotsInClip > 0)
                shouldStopReloading = true;
            else if (Input.GetKeyDown(controls["primary"]))
                shouldStopReloading = true;
            else if (Input.GetKeyDown(controls["secondary"]))
                shouldStopReloading = true;
            else if (Input.GetKeyDown(controls["melee"]))
                shouldStopReloading = true;
            else if (Input.GetKeyDown(controls["quickSwitch"]))
                shouldStopReloading = true;
            else if (Input.GetKeyDown(controls["upWeapon"]))
                shouldStopReloading = true;
            else if (Input.GetKeyDown(controls["downWeapon"]))
                shouldStopReloading = true;
    }

    return shouldStopReloading;
    }

    void CheckWeight()
    {
        movement.UpdateMaxSpeed(movement.baseMoveSpeed * (1 - weaponSlowdownRatio));
        movement.UpdateMoveSpeed(movement.MaxMoveSpeed);
    }

    void DisplayText()
    {
        BottomUIManager.Instance.txtClip.text = $"{shotsInClip} / {maxShotsInClip}";
        BottomUIManager.Instance.clipFill.fillAmount = (float)shotsInClip / maxShotsInClip;
        txtReloading.enabled = isReloading;
    }

    public void OnSwitched()
    {
        if(photonView.IsMine)
        {
            preloadTimeComplete = Time.time + preloadTimeOnSwitched;
            BottomUIManager.Instance.txtClipParent.gameObject.SetActive(true);
            CheckWeight();
            movement.OverrideMoveSlow(movement.MaxMoveSpeed);

            if(switchClip != null)
                SoundManager.get.PlaySound(switchClip, 1f, transform.position);
        }
    }

    public void AddShotsToClip(int amount)
    {
        shotsInClip += amount;
        shotsInClip = Mathf.Clamp(shotsInClip, 0, maxShotsInClip);
    }

    void Fire()
    {
        float offsetRadius = Mathf.Sqrt(randomShotOffset.x * randomShotOffset.x + randomShotOffset.y * randomShotOffset.y); //pythagoras
        float safeoffsetRadius = offsetRadius * 1.1f;
        safeoffsetRadius = Mathf.Max(1f, safeoffsetRadius);//need to add projectile radius or something
        Vector2 direction = firePoint.position - playerTransform.position;
        float distance = Vector2.Distance(playerTransform.position, firePoint.position);


        RaycastHit2D[] hits = Physics2D.RaycastAll(playerTransform.position,direction, distance, ~ignoreMask);
        if (hits.Length == 0)
        {
            SpawnProjectiles(firePoint.position, firePoint.up, firePoint.rotation);
        }
        else
        {
            Vector2 playerPosition = new Vector2(playerTransform.position.x, playerTransform.position.y);
            RaycastHit2D closestHit = hits[0];
            for (int i = 1; i < hits.Length; ++i)
            {
                if ((hits[i].centroid - playerPosition).magnitude < (closestHit.centroid - playerPosition).magnitude)
                {
                    closestHit = hits[i];
                }
            }

            Vector2 playerToCentroid = closestHit.centroid - playerPosition;
            float playerRadius = playerTransform.GetComponent<CircleCollider2D>().radius;
            
            if (closestHit.collider.gameObject.CompareTag("Reflective"))
            {
                Vector2 reflectedDirection = Vector2.Reflect(firePoint.up, closestHit.normal);
                float reflectedAngle = Mathf.Atan2(reflectedDirection.x, reflectedDirection.y) * Mathf.Rad2Deg;
                Quaternion reflectedRotation = Quaternion.Euler(0f, 0f, reflectedAngle);

                SpawnProjectiles((Vector3)closestHit.centroid, reflectedDirection, reflectedRotation);
                photonView.RPC("RPC_SpawnParticles", RpcTarget.All, false, (Vector3)closestHit.centroid, firePoint.rotation);

                int damage = 0;
                for (int i = 0; i < numBulletsInShot; ++i)
                {
                    damage += ProjectileManager.get.projectilePrefabs[(int)projectileType].GetComponent<Bullet>().damage;
                }

                Destroyable destroyable = closestHit.collider.GetComponent<Destroyable>();
                Breakable breakable = closestHit.collider.GetComponent<Breakable>();
                Explosive explosive = closestHit.collider.GetComponent<Explosive>();
                if (destroyable != null)
                {
                    destroyable.GetComponent<PhotonView>().RPC("RPC_Master_TakeDamage", destroyable.GetComponent<PhotonView>().Controller, damage);
                }
                if (breakable != null)
                {
                    breakable.GetComponent<PhotonView>().RPC("RPC_Master_Breakable_TakeDamage", breakable.GetComponent<PhotonView>().Controller, damage);
                }
                else if (explosive != null)
                {
                    explosive.GetComponent<PhotonView>().RPC("RPC_Master_TakeDamage", explosive.GetComponent<PhotonView>().Controller, damage, controller.photonView.ViewID);
                }
            }
            else
            {
                if (playerToCentroid.magnitude > playerRadius + safeoffsetRadius)
                {
                    SpawnProjectiles((Vector3)closestHit.centroid, firePoint.up, firePoint.rotation);
                }
                else
                {
                    AvatarMain am = closestHit.collider.GetComponent<AvatarMain>();
                    CustomBotMain cbm = closestHit.collider.transform.root.GetComponent<CustomBotMain>();
                    Destroyable d = closestHit.collider.GetComponent<Destroyable>();
                    Breakable b = closestHit.collider.GetComponent<Breakable>();
                    Explosive e = closestHit.collider.GetComponent<Explosive>();

                    int damage = 0;
                    for (int i = 0; i < numBulletsInShot; ++i)
                    {
                        damage += ProjectileManager.get.projectilePrefabs[(int)projectileType].GetComponent<Bullet>().damage;
                    }
                    if(am != null)
                        photonView.RPC("RPC_SpawnParticles", RpcTarget.All, true, (Vector3)closestHit.centroid, firePoint.rotation);
                    else
                        photonView.RPC("RPC_SpawnParticles", RpcTarget.All, false, (Vector3)closestHit.centroid, firePoint.rotation);

                    if (am != null)
                    {
                        am.GetComponent<PhotonView>().RPC("RPC_TakeDamage", RpcTarget.All, damage, controller.photonView.ViewID);

                        if (GunStatsManager.Instance != null)
                        {
                            GunStatsManager.Instance.RegisterDamageDealt(damage);
                            GunStatsManager.Instance.RegisterShotHit(currentWeaponData.weaponName);
                            
                        }
                    }
                    else if (cbm != null)
                    {
                        cbm.GetComponent<PhotonView>().RPC("RPC_TakeDamage", RpcTarget.All, damage, controller.photonView.ViewID);

                        if (GunStatsManager.Instance != null)
                        {
                            GunStatsManager.Instance.RegisterDamageDealt(damage);
                            GunStatsManager.Instance.RegisterShotHit(currentWeaponData.weaponName);
                        }
                    }
                    else if (d != null)
                    {
                        d.GetComponent<PhotonView>().RPC("RPC_Master_TakeDamage", d.GetComponent<PhotonView>().Controller, damage);
                    }
                    if (b != null)
                    {
                        b.GetComponent<PhotonView>().RPC("RPC_Master_Breakable_TakeDamage", b.GetComponent<PhotonView>().Controller, damage);
                    }
                    else if (e != null)
                    {
                        e.GetComponent<PhotonView>().RPC("RPC_Master_TakeDamage", e.GetComponent<PhotonView>().Controller, damage, controller.photonView.ViewID);
                    }
                }
            }
        }
    }

    void SpawnProjectiles(Vector3 spawnCenter, Vector3 spawnUp, Quaternion spawnRotation)
    {
        // Update current weapon for FFA stat tracking in Proj manager (so instantiated bullet can track hit/damage)
        ProjectileManager.get.setByLocalPlayerWeaponName = currentWeaponData.weaponName;

        if (numBulletsInShot == 1)
        {
            float randomX = Random.Range(-randomShotOffset.x, randomShotOffset.x);
            float randomY = Random.Range(-randomShotOffset.y, randomShotOffset.y);
            Vector3 spawnOffsetLocation = new Vector3(randomX, randomY, 0);
            Vector3 spawnLocation = spawnCenter + spawnOffsetLocation;

            float randomSprayAngle = Random.Range(-sprayAngle, sprayAngle);
            Quaternion newRot = Quaternion.Euler(0, 0, randomSprayAngle);
            
            if (GunStatsManager.Instance != null)
            { 
                GunStatsManager.Instance.RegisterShotFired(currentWeaponData.weaponName);
            }

            ProjectileManager.get.SpawnProjectile(projectileType, controller.photonView.ViewID, spawnLocation, newRot * spawnRotation, newRot * spawnUp * fireForce,-1,currentDamageMultiplier);
        }
        else
        {
            if (!randomSpread)
            {
                for (int i = 0; i < numBulletsInShot; ++i)
                {
                    float randomX = Random.Range(-randomShotOffset.x, randomShotOffset.x);
                    float randomY = Random.Range(-randomShotOffset.y, randomShotOffset.y);
                    Vector3 spawnOffsetLocation = new Vector3(randomX, randomY, 0);
                    Vector3 spawnLocation = spawnCenter + spawnOffsetLocation;

                    float angleOffset = -sprayAngle / 2f;
                    float angleIncrement = sprayAngle / (numBulletsInShot - 1);
                    Quaternion newRot = Quaternion.Euler(0, 0, angleOffset + i * (angleIncrement));
                    
                    if (GunStatsManager.Instance != null)
                    { 
                        GunStatsManager.Instance.RegisterShotFired(currentWeaponData.weaponName);
                    }

                    ProjectileManager.get.SpawnProjectile(projectileType, controller.photonView.ViewID, spawnLocation, newRot * spawnRotation, newRot * spawnUp * fireForce,-1,currentDamageMultiplier);
                }
            }
            else
            {
                for (int i = 0; i < numBulletsInShot; ++i)
                {

                    float randomX = Random.Range(-randomShotOffset.x, randomShotOffset.x);
                    float randomY = Random.Range(-randomShotOffset.y, randomShotOffset.y);
                    Vector3 spawnOffsetLocation = new Vector3(randomX, randomY, 0);
                    Vector3 spawnLocation = spawnCenter + spawnOffsetLocation;

                    float angle = Random.Range(-sprayAngle / 2f, sprayAngle / 2f);
                    Quaternion newRot = Quaternion.Euler(0, 0, angle);
                    
                    if (GunStatsManager.Instance != null)
                    { 
                        GunStatsManager.Instance.RegisterShotFired(currentWeaponData.weaponName);
                    }

                    ProjectileManager.get.SpawnProjectile(projectileType, controller.photonView.ViewID, spawnLocation, newRot * spawnRotation, newRot * spawnUp * fireForce,-1,currentDamageMultiplier);
                }
            }
        }
    }

    public void SetupWeapon(WeaponData weaponData)
    {
        photonView.RPC("RPC_SetupWeapon", RpcTarget.AllBuffered, weaponData.weaponId);
        currentWeaponData = weaponData;
        weaponType = weaponData.weaponType;
        projectileType = weaponData.projectileType;
        firePoint.localPosition = weaponData.firePointPosition;
        fireForce = weaponData.fireForce;
        fireRate = weaponData.fireRate;
        preloadTimeOnSwitched = weaponData.preloadTimeOnSwitched;
        manualShooting = weaponData.manualShooting;
        switchClip = weaponData.switchClip;
        attackClip = weaponData.attackClip;
        ignoreMask = weaponData.ignoreMask;

        numBulletsInShot = weaponData.numBulletsInShot;
        randomSpread = weaponData.randomSpread;
        sprayAngle = weaponData.sprayAngle;
        randomShotOffset = weaponData.randomShotOffset;

        autoReload = weaponData.autoReload;
        reloadAmount = weaponData.reloadAmount;
        maxShotsInClip = weaponData.maxShotsInClip;
        shotsInClip = maxShotsInClip;
        reloadTime = weaponData.reloadTime;
        startReloadClip = weaponData.startReloadClip;
        reloadClip = weaponData.reloadClip;

        slowdownRatio = weaponData.slowdownRatio;
        slowdownTime = weaponData.slowdownTime;
        weaponSlowdownRatio = weaponData.weaponSlowdownRatio;
        psPrefab = weaponData.psPrefab;        
    }

    [PunRPC]
    private void RPC_SetupWeapon(string weaponId, PhotonMessageInfo info)
    {
        var weapon = weaponCollection.Weapons.FirstOrDefault(w => w.weaponId == weaponId);

        weaponType = weapon.weaponType;
        weaponSpriteRenderer.sprite = weapon?.weaponImage;
        attackClip = weapon?.attackClip;
        startReloadClip = weapon?.startReloadClip;
        reloadClip = weapon?.reloadClip;
        psPrefab = weapon?.psPrefab;
    }
}