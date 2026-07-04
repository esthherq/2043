// PlayerController.cs
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class PlayerController : MonoBehaviour
{
    // Movement
    private float horizontal;
    [SerializeField] private float walkSpeed = 8f;
    [SerializeField] private float runSpeed = 12f;
    [SerializeField] private float jumpingPower = 16f;
    private bool isFacingRight = true;

    // State flags (требовалось добавить)
    [Header("State")]
    public bool isMoving = false;   // true когда персонаж идёт (по горизонтали и на земле)
    public bool isRunning = false;  // true когда зажат Shift и выполняется бег

    // Animator (добавлено)
    [Header("Animator")]
    [Tooltip("Перетащи Animator, если он на другом объекте. Если оставить пустым — будет попытка GetComponent в Awake.")]
    [SerializeField] private Animator animator;
    [Tooltip("Имя булевого параметра для движения (Walk).")]
    [SerializeField] private string isMovingParam = "isMoving";
    [Tooltip("Имя булевого параметра для бега (Run).")]
    [SerializeField] private string isRunningParam = "isRunning";
    [Tooltip("Имя float-параметра скорости (опционально для BlendTree).")]
    [SerializeField] private string speedParam = "Speed";
    [Tooltip("Если true, будет обновляться параметр Speed (rb.velocity.x — абсолютное значение).")]
    [SerializeField] private bool useSpeedParam = false;

    // Health
    public int maxHP = 3;
    private int currentHP;
    public Image[] hpImages;
    public Sprite fullHPSprite;
    public Sprite emptyHPSprite;
    public AudioSource damageSound;
    public float invulnerabilityDuration = 1f;
    private bool isInvulnerable;
    private CinemachineShake camShake;
    public SceneTransition sceneTransition;

    // Gems
    [SerializeField] private int gemsAmountBacking = 0;
    public int gemsAmount
    {
        get => gemsAmountBacking;
        set
        {
            gemsAmountBacking = value;
            UpdateGemsUI();
        }
    }
    [SerializeField] private Text gemsText;

    // Ammo
    [Header("Ammo Settings")]
    [SerializeField] public int maxAmmo = 5;
    [SerializeField] public int currentAmmo = 2;
    [SerializeField] private Text ammoText;
    [SerializeField] private Transform bulletSpawn;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private float bulletSpeed = 10f;
    private bool canShoot = true;
    private float shootCooldown = 0.2f;

    // --- Audio for shooting ---
    [Header("Shooting Audio (optional)")]
    [Tooltip("Перетащите компонент AudioSource (или GameObject с ним).")]
    [SerializeField] private AudioSource shootAudioSource;
    [Tooltip("Альтернативно можно указать AudioClip — он будет воспроизведён через PlayOneShot.")]
    [SerializeField] private AudioClip shootClip;
    // -------------------------------

    // --- Audio for movement (новое) ---
    [Header("Movement Audio (optional)")]
    [Tooltip("AudioSource для шага/ходьбы. Лучше включить Loop в компоненте.")]
    [SerializeField] private AudioSource walkAudioSource;
    [Tooltip("AudioSource для бега. Лучше включить Loop в компоненте.")]
    [SerializeField] private AudioSource runAudioSource;
    // ------------------------------------

    // Physics
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;

    private bool canMove = true;

    private void Awake()
    {
        // Rigidbody
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        // Animator: если не назначен в инспекторе — попытаемся получить автоматически
        if (animator == null)
            animator = GetComponent<Animator>();

        camShake = FindObjectOfType<CinemachineShake>();

        currentHP = maxHP;

        UpdateAmmoUI();
        UpdateGemsUI();
        UpdateHPUi();

        if (bulletSpawn == null)
            bulletSpawn = transform.Find("Bullet");
    }

    private void Update()
    {
        if (!canMove)
        {
            // когда движение заблокировано — убедимся, что аудио остановлено
            StopMovementAudio();
            // Также отправим в Animator нули, чтобы анимации остановились корректно
            if (animator != null)
            {
                animator.SetBool(isMovingParam, false);
                animator.SetBool(isRunningParam, false);
                if (useSpeedParam) animator.SetFloat(speedParam, 0f);
            }
            return;
        }

        horizontal = Input.GetAxisRaw("Horizontal");

        // Обновляем флаги движения
        UpdateMovementFlags();

        // Обновляем аудио, зависящее от флагов
        UpdateMovementAudio();

        // Прыжок: обнуляем вертикальную скорость и прыгаем (без манипуляций с родителем)
        if ((Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.W)) && IsGrounded())
        {
            rb.velocity = new Vector2(rb.velocity.x, 0f);
            rb.velocity = new Vector2(rb.velocity.x, jumpingPower);
        }

        if ((Input.GetButtonUp("Jump") || Input.GetKeyUp(KeyCode.W)) && rb.velocity.y > 0f)
            rb.velocity = new Vector2(rb.velocity.x, rb.velocity.y * 0.5f);

        Flip();

        if (canMove && canShoot && currentAmmo > 0 && Input.GetKeyDown(KeyCode.E))
            Shoot();
    }

    private void FixedUpdate()
    {
        if (!canMove) return;

        bool isRunningInput = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        float currentSpeed = isRunningInput ? runSpeed : walkSpeed;
        rb.velocity = new Vector2(horizontal * currentSpeed, rb.velocity.y);
    }

    private void UpdateMovementFlags()
    {
        // Требование: isMoving true когда персонаж просто ходит, isRunning когда зажат шифт и осуществляется бег.
        bool hasHorizontalInput = Mathf.Abs(horizontal) > 0.01f;
        bool grounded = IsGrounded();

        isMoving = hasHorizontalInput && grounded;
        isRunning = isMoving && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));

        // Отправляем параметры в Animator (если он есть)
        if (animator != null)
        {
            // Булевы параметры — прямо
            animator.SetBool(isMovingParam, isMoving);
            animator.SetBool(isRunningParam, isRunning);

            // Дополнительно можно подать Speed для BlendTree/плавных переходов
            if (useSpeedParam)
            {
                float speedValue = Mathf.Abs(rb != null ? rb.velocity.x : horizontal * (isRunning ? runSpeed : walkSpeed));
                animator.SetFloat(speedParam, speedValue);
            }
        }
    }

    private void UpdateMovementAudio()
    {
        // Логика: если бежит — включаем runAudioSource (и выключаем walk). Если идёт — walk, иначе стоп.
        if (isRunning)
        {
            if (runAudioSource != null && !runAudioSource.isPlaying) runAudioSource.Play();
            if (walkAudioSource != null && walkAudioSource.isPlaying) walkAudioSource.Stop();
        }
        else if (isMoving)
        {
            if (walkAudioSource != null && !walkAudioSource.isPlaying) walkAudioSource.Play();
            if (runAudioSource != null && runAudioSource.isPlaying) runAudioSource.Stop();
        }
        else
        {
            StopMovementAudio();
        }
    }

    private void StopMovementAudio()
    {
        if (walkAudioSource != null && walkAudioSource.isPlaying) walkAudioSource.Stop();
        if (runAudioSource != null && runAudioSource.isPlaying) runAudioSource.Stop();
    }

    private bool IsGrounded()
    {
        return Physics2D.OverlapCircle(groundCheck.position, 0.2f, groundLayer);
    }

    private void Flip()
    {
        if ((isFacingRight && horizontal < 0f) || (!isFacingRight && horizontal > 0f))
        {
            isFacingRight = !isFacingRight;
            Vector3 scale = transform.localScale;
            scale.x *= -1f;
            transform.localScale = scale;
        }
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, 0.2f);
        }
    }

    public void FreezeMovement()
    {
        canMove = false;
        canShoot = false;
        rb.velocity = Vector2.zero;
        StopMovementAudio(); // остановим звуки при заморозке

        // Обновим Animator: остановим движение визуально
        if (animator != null)
        {
            animator.SetBool(isMovingParam, false);
            animator.SetBool(isRunningParam, false);
            if (useSpeedParam) animator.SetFloat(speedParam, 0f);
        }
    }

    public void UnfreezeMovement()
    {
        canMove = true;
        StartCoroutine(EnableShootingAfterDelay());
    }

    private IEnumerator EnableShootingAfterDelay()
    {
        yield return new WaitForSeconds(2f);
        canShoot = true;
    }

    public void TakeDamage(int damage = 1)
    {
        if (isInvulnerable) return;

        damageSound.Play();
        camShake?.ShakeCamera();

        currentHP = Mathf.Max(currentHP - damage, 0);
        UpdateHPUi();

        if (currentHP <= 0)
            sceneTransition.StartFadeOut("Game");
        else
            StartCoroutine(InvulnerabilityCoroutine());
    }

    private IEnumerator InvulnerabilityCoroutine()
    {
        isInvulnerable = true;
        yield return new WaitForSeconds(invulnerabilityDuration);
        isInvulnerable = false;
    }

    public bool IsInvulnerable => isInvulnerable;

    private void UpdateHPUi()
    {
        for (int i = 0; i < hpImages.Length; i++)
            hpImages[i].sprite = i < currentHP ? fullHPSprite : emptyHPSprite;
    }

    public void UpdateAmmoUI()
    {
        if (ammoText != null)
            ammoText.text = $"{currentAmmo}/{maxAmmo}";
    }

    public void UpdateGemsUI()
    {
        if (gemsText != null)
            gemsText.text = $"x {gemsAmount}";
    }

    // Удобный метод для увеличения кол-ва драгоценных камней:
    public void AddGems(int amount)
    {
        gemsAmount += amount; // свойство обновит UI
    }

    private void Shoot()
    {
        // проигрываем звук ровно один раз при выстреле
        if (shootAudioSource != null)
        {
            if (shootClip != null)
                shootAudioSource.PlayOneShot(shootClip);
            else
                shootAudioSource.Play();
        }
        else if (shootClip != null)
        {
            Camera cam = Camera.main;
            Vector3 camPos = cam != null ? cam.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(shootClip, camPos);
        }

        GameObject bullet = Instantiate(bulletPrefab, bulletSpawn.position, Quaternion.identity);
        bullet.GetComponent<BulletController>().Initialize(
            isFacingRight ? Vector2.right : Vector2.left,
            bulletSpeed
        );

        currentAmmo--;
        UpdateAmmoUI();
        StartCoroutine(ShootCooldownCoroutine());
    }

    private IEnumerator ShootCooldownCoroutine()
    {
        canShoot = false;
        yield return new WaitForSeconds(shootCooldown);
        canShoot = true;
    }

    public int CurrentAmmo => currentAmmo;
    public int MaxAmmo => maxAmmo;

    public void AddAmmo(int amount)
    {
        currentAmmo = Mathf.Min(currentAmmo + amount, maxAmmo);
        UpdateAmmoUI();
    }
}