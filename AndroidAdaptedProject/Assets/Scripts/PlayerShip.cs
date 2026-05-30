using UnityEngine;

namespace PersonalStardust
{
    public sealed class PlayerShip : MonoBehaviour
    {
        public int CurrentHealth { get { return currentHealth; } }
        public int MaxHealth { get { return maxHealth; } }
        public float Radius { get { return 0.36f; } }
        public float DashReady01 { get { return Mathf.Clamp01(1f - dashCooldownTimer / settings.PlayerDashCooldown); } }
        public float ShieldSeconds { get { return Mathf.Max(0f, shieldTimer); } }
        public float MagnetSeconds { get { return Mathf.Max(0f, magnetTimer); } }
        public bool HasMagnet { get { return magnetTimer > 0f; } }

        private GameSettings settings;
        private Transform visualRoot;
        private SpriteRenderer bodyRenderer;
        private SpriteRenderer cockpitRenderer;
        private SpriteRenderer flameRenderer;
        private SpriteRenderer shieldRenderer;
        private int currentHealth;
        private int maxHealth;
        private float dashTimer;
        private float dashCooldownTimer;
        private float invulnerableTimer;
        private float shieldTimer;
        private float magnetTimer;
        private Vector2 dashDirection = Vector2.up;
        private Vector2 lastMoveDirection = Vector2.up;

        public static PlayerShip Create(GameSettings settings)
        {
            GameObject shipObject = new GameObject("Player Ship");
            PlayerShip ship = shipObject.AddComponent<PlayerShip>();
            ship.Initialize(settings);
            return ship;
        }

        public void Initialize(GameSettings gameSettings)
        {
            settings = gameSettings;
            maxHealth = settings.PlayerHealth;
            currentHealth = maxHealth;
            transform.position = Vector3.zero;
            BuildVisual();
        }

        private void Update()
        {
            if (GameController.Instance == null || GameController.Instance.State != GameState.Playing)
            {
                return;
            }

            float dt = Time.deltaTime;
            dashCooldownTimer = Mathf.Max(0f, dashCooldownTimer - dt);
            invulnerableTimer = Mathf.Max(0f, invulnerableTimer - dt);
            shieldTimer = Mathf.Max(0f, shieldTimer - dt);
            magnetTimer = Mathf.Max(0f, magnetTimer - dt);

            Vector2 moveInput = ReadMoveInput();
            if (moveInput.sqrMagnitude > 0.01f)
            {
                lastMoveDirection = moveInput.normalized;
            }

            bool dashRequested = Input.GetKeyDown(KeyCode.Space) || MobileInput.ConsumeDashPressed();
            if (dashRequested && dashCooldownTimer <= 0f)
            {
                dashDirection = lastMoveDirection;
                dashTimer = settings.PlayerDashDuration;
                dashCooldownTimer = settings.PlayerDashCooldown;
            }

            float speed = settings.PlayerMoveSpeed;
            Vector2 direction = moveInput;
            if (dashTimer > 0f)
            {
                dashTimer -= dt;
                direction = dashDirection;
                speed = settings.PlayerDashSpeed;
            }

            transform.position += (Vector3)(direction.normalized * speed * dt);
            ClampToWorld();
            UpdateVisual(moveInput, dt);
        }

        public bool TryTakeHit(int damage)
        {
            if (shieldTimer > 0f)
            {
                shieldTimer = 0f;
                invulnerableTimer = 0.65f;
                return false;
            }

            if (invulnerableTimer > 0f)
            {
                return false;
            }

            currentHealth = Mathf.Max(0, currentHealth - damage);
            invulnerableTimer = 1.1f;
            return true;
        }

        public void Heal(int amount)
        {
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        }

        public void ActivateShield(float seconds)
        {
            shieldTimer = Mathf.Max(shieldTimer, seconds);
        }

        public void ActivateMagnet(float seconds)
        {
            magnetTimer = Mathf.Max(magnetTimer, seconds);
        }

        private Vector2 ReadMoveInput()
        {
            float x = 0f;
            float y = 0f;

            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            {
                x -= 1f;
            }

            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            {
                x += 1f;
            }

            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
            {
                y -= 1f;
            }

            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
            {
                y += 1f;
            }

            Vector2 input = new Vector2(x, y);
            if (MobileInput.Move.sqrMagnitude > input.sqrMagnitude)
            {
                input = MobileInput.Move;
            }

            if (input.sqrMagnitude > 1f)
            {
                input.Normalize();
            }

            return input;
        }

        private void ClampToWorld()
        {
            float margin = 0.5f;
            float halfWidth = GameController.Instance.WorldHalfWidth - margin;
            float halfHeight = GameController.Instance.WorldHalfHeight - margin;
            Vector3 position = transform.position;
            position.x = Mathf.Clamp(position.x, -halfWidth, halfWidth);
            position.y = Mathf.Clamp(position.y, -halfHeight, halfHeight);
            transform.position = position;
        }

        private void BuildVisual()
        {
            visualRoot = new GameObject("Visual").transform;
            visualRoot.SetParent(transform, false);

            bodyRenderer = CreateChildRenderer("Body", 0, ProceduralSprites.Triangle(96, settings.PrimaryColor, Color.white));
            bodyRenderer.transform.localScale = new Vector3(0.86f, 0.98f, 1f);

            cockpitRenderer = CreateChildRenderer("Cockpit", 1, ProceduralSprites.Circle(64, Color.white, settings.PrimaryColor));
            cockpitRenderer.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            cockpitRenderer.transform.localScale = new Vector3(0.25f, 0.25f, 1f);
            cockpitRenderer.color = new Color(0.9f, 1f, 1f, 0.92f);

            flameRenderer = CreateChildRenderer("Dash Flame", -1, ProceduralSprites.Triangle(64, settings.AccentColor, new Color(1f, 0.2f, 0.06f)));
            flameRenderer.transform.localPosition = new Vector3(0f, -0.52f, 0f);
            flameRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            flameRenderer.transform.localScale = new Vector3(0.34f, 0.44f, 1f);

            shieldRenderer = CreateChildRenderer("Shield", 2, ProceduralSprites.Ring(96, new Color(0.55f, 0.9f, 1f, 0.24f), new Color(0.55f, 0.9f, 1f, 0.78f)));
            shieldRenderer.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            shieldRenderer.enabled = false;
        }

        private SpriteRenderer CreateChildRenderer(string childName, int sortingOrder, Sprite sprite)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(visualRoot, false);
            SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private void UpdateVisual(Vector2 moveInput, float dt)
        {
            if (moveInput.sqrMagnitude > 0.01f)
            {
                float angle = Mathf.Atan2(lastMoveDirection.y, lastMoveDirection.x) * Mathf.Rad2Deg - 90f;
                visualRoot.rotation = Quaternion.Lerp(visualRoot.rotation, Quaternion.Euler(0f, 0f, angle), dt * 14f);
            }

            float flicker = invulnerableTimer > 0f ? 0.48f + Mathf.Sin(Time.time * 34f) * 0.24f : 1f;
            bodyRenderer.color = new Color(1f, 1f, 1f, flicker);
            cockpitRenderer.color = new Color(0.9f, 1f, 1f, Mathf.Clamp01(flicker + 0.12f));

            bool boosting = dashTimer > 0f || moveInput.sqrMagnitude > 0.01f;
            float flameScale = boosting ? 1f + Mathf.Sin(Time.time * 28f) * 0.16f : 0.42f;
            flameRenderer.transform.localScale = new Vector3(0.34f, 0.44f * flameScale, 1f);
            flameRenderer.color = new Color(1f, 1f, 1f, boosting ? 0.95f : 0.38f);

            shieldRenderer.enabled = shieldTimer > 0f || invulnerableTimer > 0f;
            if (shieldRenderer.enabled)
            {
                float pulse = 1.5f + Mathf.Sin(Time.time * 7f) * 0.08f;
                shieldRenderer.transform.localScale = new Vector3(pulse, pulse, 1f);
            }
        }
    }
}
