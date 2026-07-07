using System;
using System.Collections.Generic;
using UnityEngine;

namespace PersonalStardust
{
    public enum GameState
    {
        Title,
        Playing,
        Paused,
        GameOver
    }

    [Serializable]
    public class GameSettings
    {
        public string OwnerName = "我的";
        public string GameTitle = "我的星尘冲刺";
        public Color BackgroundColor = new Color(0.015f, 0.018f, 0.04f);
        public Color PrimaryColor = new Color(0.2f, 0.85f, 1f);
        public Color AccentColor = new Color(1f, 0.72f, 0.25f);
        public Color DangerColor = new Color(1f, 0.27f, 0.22f);
        public float RunSeconds = 90f;
        public float PlayerMoveSpeed = 6.4f;
        public float PlayerDashSpeed = 13f;
        public float PlayerDashDuration = 0.16f;
        public float PlayerDashCooldown = 1.15f;
        public int PlayerHealth = 3;
        public float ComboWindow = 2.7f;
        public float MagnetRadius = 3.2f;
    }

    public sealed class GameController : MonoBehaviour
    {
        private const string HighScoreKey = "PersonalStardust.HighScore";

        public static GameController Instance { get; private set; }

        public readonly GameSettings Settings = new GameSettings();

        public GameState State { get; private set; }
        public PlayerShip Player { get { return player; } }
        public int Score { get { return score; } }
        public int HighScore { get { return highScore; } }
        public float WorldHalfWidth { get { return mainCamera.orthographicSize * mainCamera.aspect; } }
        public float WorldHalfHeight { get { return mainCamera.orthographicSize; } }

        private Camera mainCamera;
        private PlayerShip player;
        private Starfield starfield;
        private GameUi ui;
        private AudioLibrary audioLibrary;
        private Transform poolRoot;
        private ObjectPool<Collectible> collectiblePool;
        private ObjectPool<Hazard> hazardPool;
        private ObjectPool<PowerUp> powerUpPool;

        private readonly List<Collectible> collectibles = new List<Collectible>();
        private readonly List<Hazard> hazards = new List<Hazard>();
        private readonly List<PowerUp> powerUps = new List<PowerUp>();

        private int score;
        private int highScore;
        private int combo;
        private int wave;
        private float timeRemaining;
        private float comboTimer;
        private float collectSpawnTimer;
        private float hazardSpawnTimer;
        private float powerUpSpawnTimer;
        private float difficultyTimer;
        private float cameraShakeTimer;
        private float cameraShakeStrength;
        private bool muted;
        private Vector3 cameraHome;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;

            highScore = PlayerPrefs.GetInt(HighScoreKey, 0);
            CreateCamera();

            audioLibrary = gameObject.AddComponent<AudioLibrary>();
            audioLibrary.Initialize();

            starfield = Starfield.Create(mainCamera, Settings);
            ui = GameUi.Create(Settings, this);
            CreateObjectPools();

            ShowTitle();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.M))
            {
                muted = !muted;
                audioLibrary.SetMuted(muted);
                ui.SetMuted(muted);
            }

            if (State == GameState.Title)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                {
                    StartRun();
                }
            }
            else if (State == GameState.Playing)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
                {
                    PauseRun();
                    return;
                }

                UpdatePlaying(Time.deltaTime);
            }
            else if (State == GameState.Paused)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
                {
                    ResumeRun();
                }
            }
            else if (State == GameState.GameOver)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                {
                    StartRun();
                }
            }

            UpdateCameraShake(Time.unscaledDeltaTime);
        }

        public void StartRun()
        {
            Time.timeScale = 1f;
            ClearRoundObjects();

            score = 0;
            combo = 0;
            wave = 1;
            difficultyTimer = 0f;
            comboTimer = 0f;
            timeRemaining = Settings.RunSeconds;
            collectSpawnTimer = 0.2f;
            hazardSpawnTimer = 1.1f;
            powerUpSpawnTimer = 6f;

            player = PlayerShip.Create(Settings);
            State = GameState.Playing;
            ui.ShowHud();
            ui.UpdateHud(score, highScore, timeRemaining, player.CurrentHealth, player.MaxHealth, combo, wave, player.DashReady01, player.ShieldSeconds, player.MagnetSeconds);
            audioLibrary.PlayStart();
        }

        public void ShowTitle()
        {
            Time.timeScale = 1f;
            State = GameState.Title;
            ClearRoundObjects();
            ui.ShowTitle(highScore);
        }

        public void PauseRun()
        {
            if (State != GameState.Playing)
            {
                return;
            }

            State = GameState.Paused;
            Time.timeScale = 0f;
            ui.ShowPause(score, highScore);
            audioLibrary.PlayClick();
        }

        public void ResumeRun()
        {
            if (State != GameState.Paused)
            {
                return;
            }

            State = GameState.Playing;
            Time.timeScale = 1f;
            ui.ShowHud();
            audioLibrary.PlayClick();
        }

        public void QuitToTitle()
        {
            ShowTitle();
            audioLibrary.PlayClick();
        }

        public void AddCameraShake(float strength, float seconds)
        {
            cameraShakeStrength = Mathf.Max(cameraShakeStrength, strength);
            cameraShakeTimer = Mathf.Max(cameraShakeTimer, seconds);
        }

        public Vector3 RandomPlayablePosition(float margin)
        {
            for (int i = 0; i < 16; i++)
            {
                Vector3 position = new Vector3(
                    UnityEngine.Random.Range(-WorldHalfWidth + margin, WorldHalfWidth - margin),
                    UnityEngine.Random.Range(-WorldHalfHeight + margin, WorldHalfHeight - margin),
                    0f);

                if (player == null || Vector3.Distance(position, player.transform.position) > 2.4f)
                {
                    return position;
                }
            }

            return Vector3.zero;
        }

        private void CreateCamera()
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                mainCamera = cameraObject.AddComponent<Camera>();
            }

            mainCamera.orthographic = true;
            mainCamera.orthographicSize = 5.4f;
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = Settings.BackgroundColor;
            mainCamera.transform.position = new Vector3(0f, 0f, -10f);
            cameraHome = mainCamera.transform.position;
            DontDestroyOnLoad(mainCamera.gameObject);

        }

        private void CreateObjectPools()
        {
            GameObject root = new GameObject("Object Pools");
            root.transform.SetParent(transform, false);
            poolRoot = root.transform;

            collectiblePool = new ObjectPool<Collectible>(
                delegate { return Collectible.Create(CollectibleKind.Star, Vector3.zero, Settings); },
                CreatePoolContainer("Collectibles"));
            hazardPool = new ObjectPool<Hazard>(
                delegate { return Hazard.Create(Vector3.zero, Vector2.zero, 0.4f, Settings, 1); },
                CreatePoolContainer("Hazards"));
            powerUpPool = new ObjectPool<PowerUp>(
                delegate { return PowerUp.Create(PowerUpKind.Shield, Vector3.zero, Settings); },
                CreatePoolContainer("PowerUps"));
        }

        private Transform CreatePoolContainer(string name)
        {
            GameObject container = new GameObject(name);
            container.transform.SetParent(poolRoot, false);
            return container.transform;
        }

        private void UpdatePlaying(float dt)
        {
            timeRemaining -= dt;
            difficultyTimer += dt;
            wave = Mathf.Clamp(1 + Mathf.FloorToInt(difficultyTimer / 15f), 1, 7);

            if (combo > 0)
            {
                comboTimer -= dt;
                if (comboTimer <= 0f)
                {
                    combo = 0;
                }
            }

            UpdateSpawning(dt);
            UpdateCollectibleContacts();
            UpdateHazardContacts();
            if (State != GameState.Playing)
            {
                return;
            }

            UpdatePowerUpContacts();
            RemoveExpiredObjects();

            if (timeRemaining <= 0f)
            {
                timeRemaining = 0f;
                EndRun(true);
                return;
            }

            if (player != null)
            {
                ui.UpdateHud(score, highScore, timeRemaining, player.CurrentHealth, player.MaxHealth, combo, wave, player.DashReady01, player.ShieldSeconds, player.MagnetSeconds);
            }
        }

        private void UpdateSpawning(float dt)
        {
            collectSpawnTimer -= dt;
            hazardSpawnTimer -= dt;
            powerUpSpawnTimer -= dt;

            if (collectSpawnTimer <= 0f)
            {
                SpawnCollectible();
                float interval = Mathf.Lerp(0.75f, 0.32f, (wave - 1f) / 6f);
                collectSpawnTimer = interval * UnityEngine.Random.Range(0.75f, 1.25f);
            }

            if (hazardSpawnTimer <= 0f)
            {
                SpawnHazard();
                float interval = Mathf.Lerp(1.35f, 0.52f, (wave - 1f) / 6f);
                hazardSpawnTimer = interval * UnityEngine.Random.Range(0.75f, 1.2f);
            }

            if (powerUpSpawnTimer <= 0f)
            {
                SpawnPowerUp();
                powerUpSpawnTimer = UnityEngine.Random.Range(8f, 13f);
            }
        }

        private void SpawnCollectible()
        {
            float roll = UnityEngine.Random.value;
            CollectibleKind kind = roll > 0.86f ? CollectibleKind.Gem : CollectibleKind.Star;
            Collectible collectible = collectiblePool.Get();
            collectible.Configure(kind, RandomPlayablePosition(0.7f), Settings);
            collectibles.Add(collectible);
        }

        private void SpawnHazard()
        {
            int side = UnityEngine.Random.Range(0, 4);
            float padding = 0.9f;
            Vector3 position;
            if (side == 0)
            {
                position = new Vector3(-WorldHalfWidth - padding, UnityEngine.Random.Range(-WorldHalfHeight, WorldHalfHeight), 0f);
            }
            else if (side == 1)
            {
                position = new Vector3(WorldHalfWidth + padding, UnityEngine.Random.Range(-WorldHalfHeight, WorldHalfHeight), 0f);
            }
            else if (side == 2)
            {
                position = new Vector3(UnityEngine.Random.Range(-WorldHalfWidth, WorldHalfWidth), WorldHalfHeight + padding, 0f);
            }
            else
            {
                position = new Vector3(UnityEngine.Random.Range(-WorldHalfWidth, WorldHalfWidth), -WorldHalfHeight - padding, 0f);
            }

            Vector3 target = RandomPlayablePosition(0.5f);
            Vector2 velocity = ((Vector2)(target - position)).normalized * UnityEngine.Random.Range(1.5f + wave * 0.18f, 2.4f + wave * 0.28f);
            float radius = UnityEngine.Random.Range(0.34f, 0.58f + wave * 0.035f);
            Hazard hazard = hazardPool.Get();
            hazard.Configure(position, velocity, radius, Settings, wave);
            hazards.Add(hazard);
        }

        private void SpawnPowerUp()
        {
            Array values = Enum.GetValues(typeof(PowerUpKind));
            PowerUpKind kind = (PowerUpKind)values.GetValue(UnityEngine.Random.Range(0, values.Length));
            PowerUp powerUp = powerUpPool.Get();
            powerUp.Configure(kind, RandomPlayablePosition(0.8f), Settings);
            powerUps.Add(powerUp);
        }

        private void UpdateCollectibleContacts()
        {
            if (player == null)
            {
                return;
            }

            for (int i = collectibles.Count - 1; i >= 0; i--)
            {
                Collectible collectible = collectibles[i];
                if (collectible == null)
                {
                    collectibles.RemoveAt(i);
                    continue;
                }

                if (Vector2.Distance(player.transform.position, collectible.transform.position) <= player.Radius + collectible.Radius)
                {
                    int multiplier = Mathf.Max(1, combo);
                    int gained = collectible.PointValue * multiplier;
                    score += gained;
                    combo++;
                    comboTimer = Settings.ComboWindow;
                    ui.PulseScore();
                    audioLibrary.PlayCollect(Mathf.Min(combo, 8));
                    ReleaseCollectible(collectible);
                    collectibles.RemoveAt(i);
                }
            }
        }

        private void UpdateHazardContacts()
        {
            if (player == null)
            {
                return;
            }

            for (int i = hazards.Count - 1; i >= 0; i--)
            {
                Hazard hazard = hazards[i];
                if (hazard == null)
                {
                    hazards.RemoveAt(i);
                    continue;
                }

                if (Vector2.Distance(player.transform.position, hazard.transform.position) <= player.Radius + hazard.Radius)
                {
                    bool damaged = player.TryTakeHit(hazard.Damage);
                    if (damaged)
                    {
                        combo = 0;
                        AddCameraShake(0.18f, 0.28f);
                        audioLibrary.PlayHit();
                    }
                    else
                    {
                        score += 15;
                        AddCameraShake(0.08f, 0.12f);
                        audioLibrary.PlayShield();
                    }

                    ReleaseHazard(hazard);
                    hazards.RemoveAt(i);

                    if (player.CurrentHealth <= 0)
                    {
                        EndRun(false);
                        return;
                    }
                }
            }
        }

        private void UpdatePowerUpContacts()
        {
            if (player == null)
            {
                return;
            }

            for (int i = powerUps.Count - 1; i >= 0; i--)
            {
                PowerUp powerUp = powerUps[i];
                if (powerUp == null)
                {
                    powerUps.RemoveAt(i);
                    continue;
                }

                if (Vector2.Distance(player.transform.position, powerUp.transform.position) <= player.Radius + powerUp.Radius)
                {
                    ApplyPowerUp(powerUp.Kind);
                    ReleasePowerUp(powerUp);
                    powerUps.RemoveAt(i);
                }
            }
        }

        private void ApplyPowerUp(PowerUpKind kind)
        {
            if (kind == PowerUpKind.Shield)
            {
                player.ActivateShield(8f);
            }
            else if (kind == PowerUpKind.Magnet)
            {
                player.ActivateMagnet(8f);
            }
            else if (kind == PowerUpKind.Time)
            {
                timeRemaining = Mathf.Min(Settings.RunSeconds, timeRemaining + 8f);
            }
            else if (kind == PowerUpKind.Repair)
            {
                player.Heal(1);
            }

            score += 25;
            ui.PulseScore();
            audioLibrary.PlayPowerUp();
        }

        private void RemoveExpiredObjects()
        {
            for (int i = collectibles.Count - 1; i >= 0; i--)
            {
                if (collectibles[i] == null || collectibles[i].Age > 13f)
                {
                    if (collectibles[i] != null)
                    {
                        ReleaseCollectible(collectibles[i]);
                    }

                    collectibles.RemoveAt(i);
                }
            }

            for (int i = hazards.Count - 1; i >= 0; i--)
            {
                Hazard hazard = hazards[i];
                if (hazard == null || IsOutsideWorld(hazard.transform.position, 2.4f))
                {
                    if (hazard != null)
                    {
                        ReleaseHazard(hazard);
                    }

                    hazards.RemoveAt(i);
                }
            }

            for (int i = powerUps.Count - 1; i >= 0; i--)
            {
                if (powerUps[i] == null || powerUps[i].Age > 12f)
                {
                    if (powerUps[i] != null)
                    {
                        ReleasePowerUp(powerUps[i]);
                    }

                    powerUps.RemoveAt(i);
                }
            }
        }

        private bool IsOutsideWorld(Vector3 position, float padding)
        {
            return position.x < -WorldHalfWidth - padding ||
                position.x > WorldHalfWidth + padding ||
                position.y < -WorldHalfHeight - padding ||
                position.y > WorldHalfHeight + padding;
        }

        private void EndRun(bool survived)
        {
            State = GameState.GameOver;
            Time.timeScale = 1f;

            if (score > highScore)
            {
                highScore = score;
                PlayerPrefs.SetInt(HighScoreKey, highScore);
                PlayerPrefs.Save();
            }

            ui.ShowGameOver(score, highScore, survived, wave);
            audioLibrary.PlayGameOver();
        }

        private void ClearRoundObjects()
        {
            for (int i = 0; i < collectibles.Count; i++)
            {
                if (collectibles[i] != null)
                {
                    ReleaseCollectible(collectibles[i]);
                }
            }

            for (int i = 0; i < hazards.Count; i++)
            {
                if (hazards[i] != null)
                {
                    ReleaseHazard(hazards[i]);
                }
            }

            for (int i = 0; i < powerUps.Count; i++)
            {
                if (powerUps[i] != null)
                {
                    ReleasePowerUp(powerUps[i]);
                }
            }

            collectibles.Clear();
            hazards.Clear();
            powerUps.Clear();

            if (player != null)
            {
                Destroy(player.gameObject);
                player = null;
            }
        }

        private void ReleaseCollectible(Collectible collectible)
        {
            collectiblePool.Release(collectible);
        }

        private void ReleaseHazard(Hazard hazard)
        {
            hazardPool.Release(hazard);
        }

        private void ReleasePowerUp(PowerUp powerUp)
        {
            powerUpPool.Release(powerUp);
        }

        private void UpdateCameraShake(float dt)
        {
            if (mainCamera == null)
            {
                return;
            }

            if (cameraShakeTimer > 0f)
            {
                cameraShakeTimer -= dt;
                Vector2 offset = UnityEngine.Random.insideUnitCircle * cameraShakeStrength;
                mainCamera.transform.position = cameraHome + new Vector3(offset.x, offset.y, 0f);
                cameraShakeStrength = Mathf.Lerp(cameraShakeStrength, 0f, dt * 7f);
            }
            else
            {
                mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, cameraHome, dt * 10f);
                cameraShakeStrength = 0f;
            }
        }

        private sealed class ObjectPool<T> where T : Component
        {
            private readonly Stack<T> inactive = new Stack<T>();
            private readonly Func<T> factory;
            private readonly Transform container;

            public ObjectPool(Func<T> factory, Transform container)
            {
                this.factory = factory;
                this.container = container;
            }

            public T Get()
            {
                T item = inactive.Count > 0 ? inactive.Pop() : factory();
                item.transform.SetParent(container, false);
                item.gameObject.SetActive(true);
                return item;
            }

            public void Release(T item)
            {
                if (item == null)
                {
                    return;
                }

                item.transform.SetParent(container, false);
                item.gameObject.SetActive(false);
                inactive.Push(item);
            }
        }
    }
}
