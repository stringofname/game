using UnityEngine;

namespace PersonalStardust
{
    public enum CollectibleKind
    {
        Star,
        Gem
    }

    public sealed class Collectible : MonoBehaviour
    {
        public float Radius { get { return kind == CollectibleKind.Gem ? 0.24f : 0.2f; } }
        public int PointValue { get { return kind == CollectibleKind.Gem ? 35 : 10; } }
        public float Age { get; private set; }

        private CollectibleKind kind;
        private SpriteRenderer spriteRenderer;
        private Vector3 spawnPosition;
        private float bobOffset;
        private GameSettings settings;

        public static Collectible Create(CollectibleKind kind, Vector3 position, GameSettings settings)
        {
            GameObject obj = new GameObject(kind == CollectibleKind.Gem ? "Gem Cluster" : "Star Shard");
            Collectible collectible = obj.AddComponent<Collectible>();
            collectible.Configure(kind, position, settings);
            return collectible;
        }

        public void Configure(CollectibleKind collectibleKind, Vector3 position, GameSettings gameSettings)
        {
            kind = collectibleKind;
            settings = gameSettings;
            Age = 0f;
            gameObject.name = kind == CollectibleKind.Gem ? "Gem Cluster" : "Star Shard";
            transform.position = position;
            transform.rotation = Quaternion.identity;
            spawnPosition = position;
            bobOffset = Random.Range(0f, 10f);

            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
                spriteRenderer.sortingOrder = 5;
            }

            if (kind == CollectibleKind.Gem)
            {
                spriteRenderer.sprite = ProceduralSprites.Diamond(80, new Color(0.45f, 1f, 0.9f), Color.white);
                transform.localScale = Vector3.one * 0.48f;
            }
            else
            {
                spriteRenderer.sprite = ProceduralSprites.Star(80, settings.AccentColor, Color.white);
                transform.localScale = Vector3.one * 0.42f;
            }
        }

        private void Update()
        {
            if (GameController.Instance == null || GameController.Instance.State != GameState.Playing)
            {
                return;
            }

            Age += Time.deltaTime;
            transform.Rotate(0f, 0f, (kind == CollectibleKind.Gem ? -110f : 145f) * Time.deltaTime);

            PlayerShip player = GameController.Instance.Player;
            if (player != null && player.HasMagnet)
            {
                float distance = Vector2.Distance(transform.position, player.transform.position);
                if (distance < settings.MagnetRadius)
                {
                    transform.position = Vector3.MoveTowards(transform.position, player.transform.position, Time.deltaTime * Mathf.Lerp(8f, 2f, distance / settings.MagnetRadius));
                    spawnPosition = transform.position;
                    return;
                }
            }

            float bob = Mathf.Sin(Time.time * 2.2f + bobOffset) * 0.08f;
            transform.position = new Vector3(spawnPosition.x, spawnPosition.y + bob, 0f);
        }
    }
}
