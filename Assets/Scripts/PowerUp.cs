using UnityEngine;

namespace PersonalStardust
{
    public enum PowerUpKind
    {
        Shield,
        Magnet,
        Time,
        Repair
    }

    public sealed class PowerUp : MonoBehaviour
    {
        public PowerUpKind Kind { get; private set; }
        public float Radius { get { return 0.34f; } }
        public float Age { get; private set; }

        private SpriteRenderer iconRenderer;
        private SpriteRenderer ringRenderer;
        private float bobOffset;

        public static PowerUp Create(PowerUpKind kind, Vector3 position, GameSettings settings)
        {
            GameObject obj = new GameObject(kind + " PowerUp");
            PowerUp powerUp = obj.AddComponent<PowerUp>();
            powerUp.Configure(kind, position, settings);
            return powerUp;
        }

        public void Configure(PowerUpKind kind, Vector3 position, GameSettings settings)
        {
            Kind = kind;
            Age = 0f;
            gameObject.name = kind + " PowerUp";
            transform.position = position;
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one * 0.62f;
            bobOffset = Random.Range(0f, 10f);

            if (ringRenderer == null)
            {
                ringRenderer = gameObject.AddComponent<SpriteRenderer>();
                ringRenderer.sortingOrder = 6;
            }

            ringRenderer.sprite = ProceduralSprites.Ring(96, new Color(1f, 1f, 1f, 0.12f), ColorForKind(kind, settings));

            if (iconRenderer == null)
            {
                GameObject icon = new GameObject("Icon");
                icon.transform.SetParent(transform, false);
                iconRenderer = icon.AddComponent<SpriteRenderer>();
                iconRenderer.sortingOrder = 7;
                icon.transform.localScale = Vector3.one * 0.56f;
            }

            iconRenderer.sprite = SpriteForKind(kind, settings);
            iconRenderer.color = Color.white;
            iconRenderer.transform.localPosition = Vector3.zero;
            iconRenderer.transform.localRotation = Quaternion.identity;
        }

        private void Update()
        {
            if (GameController.Instance == null || GameController.Instance.State != GameState.Playing)
            {
                return;
            }

            Age += Time.deltaTime;
            float pulse = 1f + Mathf.Sin(Time.time * 5f + bobOffset) * 0.08f;
            transform.localScale = Vector3.one * 0.62f * pulse;
            transform.Rotate(0f, 0f, 55f * Time.deltaTime);
        }

        private static Color ColorForKind(PowerUpKind kind, GameSettings settings)
        {
            if (kind == PowerUpKind.Shield)
            {
                return settings.PrimaryColor;
            }

            if (kind == PowerUpKind.Magnet)
            {
                return new Color(0.78f, 0.42f, 1f);
            }

            if (kind == PowerUpKind.Time)
            {
                return settings.AccentColor;
            }

            return new Color(0.36f, 1f, 0.56f);
        }

        private static Sprite SpriteForKind(PowerUpKind kind, GameSettings settings)
        {
            if (kind == PowerUpKind.Shield)
            {
                return ProceduralSprites.Diamond(64, settings.PrimaryColor, Color.white);
            }

            if (kind == PowerUpKind.Magnet)
            {
                return ProceduralSprites.Ring(64, new Color(0.78f, 0.42f, 1f, 0.28f), new Color(0.9f, 0.72f, 1f));
            }

            if (kind == PowerUpKind.Time)
            {
                return ProceduralSprites.Star(64, settings.AccentColor, Color.white);
            }

            return ProceduralSprites.Circle(64, new Color(0.36f, 1f, 0.56f), Color.white);
        }
    }
}
