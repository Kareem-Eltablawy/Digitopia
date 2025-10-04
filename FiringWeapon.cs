using System.Collections.Generic;
using UnityEngine;

public class FiringWeapon : MonoBehaviour
{
    private class Bullet
    {
        // Class to store and get the bullet information
        public float time;
        public Vector3 initialPosition;
        public Vector3 initialVelocity;
        public TrailRenderer tracerBullet;
    }
    [SerializeField] private AudioSource weaponAudioSource;
    [SerializeField] private AudioClip shootSound;

    [SerializeField] private AudioClip reloadSound;
    [SerializeField]
    private WeaponSlot weaponSlot;  // Slot weapon

    [Header("Weapon Configuration")]
    [SerializeField]
    private float fireRate = 2.0f;               // SLOWER: How fast the weapon can fire
    [SerializeField]
    private float bulletSpeed = 300f;            // SLOWER: Bullet velocity
    [SerializeField]
    private float bulletDrop = 0.0f;             // Fall force of the bullet
    [SerializeField]
    private float weaponDamage = 20f;            // Damage of the weapon
    [SerializeField]
    private int ammo = 10;                       // How many bullets in the magazine
    [SerializeField]
    private float bulletForce = 5.0f;            // Force of the bullet hit

    [Header("Raycast Settings")]
    [SerializeField]
    private float maxRaycastDistance = 400f;     // Maximum distance for raycast

    [Header("Visual Effects")]
    [SerializeField]
    private Transform raycastOrigin;             // Origin of the raycast -> the end of the canon of the weapon
    [SerializeField]
    private Transform raycastDestination;        // Destination of the raycast -> the crosshair
    [SerializeField]
    private TrailRenderer bulletEffect;          // Effect of the path of the bullet
    [SerializeField]
    private ParticleSystem muzzleEffect;         // Shoot effect
    [SerializeField]
    private ParticleSystem bulletHitEffect;      // Bullets hit effect

    public bool isFiring = false;
    public float WeaponDamage => weaponDamage;
    public WeaponSlot WeaponSlot => weaponSlot;

    private Ray m_Ray;
    private RaycastHit m_HitInfo;
    private float m_AccumulatedTime = 1.0f;
    private List<Bullet> bullets = new List<Bullet>();
    private float m_MaxBulletLifeTime = 4.0f;

    // Variables
    private RecoilWeapon recoil;
    private AstroWeapons playerWeapon;
    private int m_ClipAmmo;

    private Bullet CreateBullet(Vector3 position, Vector3 velocity)
    {
        Bullet bullet = new Bullet();
        bullet.initialPosition = position;
        bullet.initialVelocity = velocity;
        bullet.time = 0.0f;
        bullet.tracerBullet = Instantiate(bulletEffect, position, Quaternion.identity);
        bullet.tracerBullet.AddPosition(position);
        return bullet;
    }

    private void Awake()
    {
        recoil = GetComponent<RecoilWeapon>();
        playerWeapon = GetComponentInParent<AstroWeapons>();
        m_ClipAmmo = ammo; // Start with full magazine
        weaponAudioSource = GetComponent<AudioSource>();
        if (weaponAudioSource == null)
        {
            // Add one if it doesn't exist
            weaponAudioSource = gameObject.AddComponent<AudioSource>();
        }
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.RegisterWeaponAudioSource(weaponAudioSource);
        }
    }

    private void OnDestroy()
    {
        // Unregister when destroyed
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.UnregisterWeaponAudioSource(weaponAudioSource);
        }
    }
    private void Update()
    {
        if (m_AccumulatedTime <= 1)
        {
            m_AccumulatedTime += Time.deltaTime;
        }
    }

    public void StartFiring()
    {
        FiringUpdate();
    }

    public void FiringUpdate()
    {
        if (m_AccumulatedTime >= 1 / fireRate)
        {
            WeaponFiring();
            m_AccumulatedTime = 0;
        }
    }

    private void WeaponFiring()
    {
        if (m_ClipAmmo <= 0)
        {
            ReloadWeapon();
        }
        else
        {
            muzzleEffect.Emit(1);
            recoil.GenerateRecoil();

            if (weaponAudioSource != null && shootSound != null)
            {
                weaponAudioSource.PlayOneShot(shootSound);
            }
            Vector3 fireDirection = (raycastDestination.position - raycastOrigin.position).normalized;
            Vector3 fireVelocity = fireDirection * bulletSpeed;

            var bullet = CreateBullet(raycastOrigin.position, fireVelocity);
            bullets.Add(bullet);
            m_ClipAmmo--; // Still consume magazine ammo
        }
    }

    public void BulletUpdate()
    {
        BulletSimulation();
        DestroyBullet();
    }

    private void BulletSimulation()
    {
        bullets.ForEach(bullet =>
        {
            Vector3 p0 = GetPositionBullet(bullet);
            bullet.time += Time.deltaTime;
            Vector3 p1 = GetPositionBullet(bullet);
            RaycastBulletSegment(p0, p1, bullet);
        });
    }

    private void DestroyBullet()
    {
        bullets.RemoveAll(bullet => bullet.time >= m_MaxBulletLifeTime);
    }

    private void RaycastBulletSegment(Vector3 origin, Vector3 end, Bullet bullet)
    {
        Vector3 direction = (end - origin);
        float distance = direction.magnitude;
        direction.Normalize();

        // SIMPLE RAYCAST LIKE ORIGINAL - No SphereCast, no complex debugging
        if (Physics.Raycast(origin, direction, out m_HitInfo, Mathf.Min(distance, maxRaycastDistance)))
        {
            bool staticObject = true;

            // Apply force to rigidbodies (EXCEPT MONSTERS)
            Rigidbody body = m_HitInfo.collider.GetComponent<Rigidbody>();
            if (body && body.GetComponent<Monster>() == null) // Only apply force to non-monster rigidbodies
            {
                body.AddForceAtPosition(direction * bulletForce, m_HitInfo.point, ForceMode.Impulse);
                staticObject = false;
            }

            // SIMPLE ENEMY DETECTION - Just check for Monster component
            Monster monster = m_HitInfo.collider.GetComponent<Monster>();
            if (monster != null && !monster.isDead)
            {
                Debug.Log("det enemy");
                monster.TakeDamage((int)weaponDamage);
                staticObject = false;

                if (monster.isDead)
                {
                    Debug.Log("killed");
                }
            }

            // Hit effect for static objects
            if (staticObject)
            {
                bulletHitEffect.transform.position = m_HitInfo.point;
                bulletHitEffect.transform.forward = m_HitInfo.normal;
                bulletHitEffect.Emit(1);
            }

            // SIMPLE DEBUG LINE - Red when hit
            Debug.DrawLine(origin, m_HitInfo.point, Color.red, 1.0f);

            bullet.tracerBullet.transform.position = m_HitInfo.point;
            bullet.time = m_MaxBulletLifeTime;
        }
        else
        {
            // SIMPLE DEBUG LINE - Green when no hit
            Debug.DrawLine(origin, end, Color.green, 0.5f);
            bullet.tracerBullet.transform.position = end;
        }
    }

    private Vector3 GetPositionBullet(Bullet bullet)
    {
        Vector3 gravity = Vector3.down * bulletDrop;
        return (bullet.initialPosition) + (bullet.initialVelocity * bullet.time) + (0.5f * gravity * bullet.time * bullet.time);
    }

    public void ReloadWeapon()
    {
        if (m_ClipAmmo != ammo) // Only reload if magazine isn't full
        {
            playerWeapon.Reloading();
            m_ClipAmmo = ammo; // Always refill to full magazine
            if (weaponAudioSource != null && reloadSound != null)
            {
                weaponAudioSource.PlayOneShot(reloadSound);
            }
        }
    }

    public int GetCurrentClip()
    {
        return m_ClipAmmo;
    }

    public int GetCurrentAmmo()
    {
        // Return -1 to represent infinite reserve ammo
        return -1;
    }
}