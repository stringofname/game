using UnityEngine;

namespace PersonalStardust
{
    public sealed class Hazard : MonoBehaviour
    {
        public float Radius { get; private set; }
        public int Damage { get { return 1; } }

        private Vector2 velocity;
        private float rotationSpeed;
        private SpriteRenderer spriteRenderer;
        private Transform coreTransform;
        private SpriteRenderer coreRenderer;

        public static Hazard Create(Vector3 position, Vector2 velocity, float radius, GameSettings settings, int wave)
        {
            GameObject obj = new GameObject("Meteor");
            Hazard hazard = obj.AddComponent<Hazard>();
            hazard.Configure(position, velocity, radius, settings, wave);
            return hazard;
        }

        public void Configure(Vector3 position, Vector2 startVelocity, float radius, GameSettings settings, int wave)
        {
            gameObject.name = "Meteor";
            transform.position = position;
            transform.rotation = Quaternion.identity;
            velocity = startVelocity;
            Radius = radius;
            rotationSpeed = Random.Range(-150f, 150f);

            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
                spriteRenderer.sortingOrder = 4;
            }

            spriteRenderer.sprite = ProceduralSprites.Asteroid(96, new Color(0.72f, 0.62f, 0.52f), settings.DangerColor, Random.Range(0f, 100f));
            transform.localScale = Vector3.one * (radius * 2.2f);

            if (coreTransform == null)
            {
                GameObject core = new GameObject("Hot Core");
                coreTransform = core.transform;
                coreTransform.SetParent(transform, false);
                coreRenderer = core.AddComponent<SpriteRenderer>();
                coreRenderer.sortingOrder = 3;
            }

            coreRenderer.sprite = ProceduralSprites.Circle(48, settings.DangerColor, new Color(1f, 0.75f, 0.2f));
            coreTransform.localPosition = Vector3.zero;
            coreTransform.localRotation = Quaternion.identity;
            coreTransform.localScale = Vector3.one * Mathf.Lerp(0.16f, 0.24f, wave / 7f);
        }

        private void Update()
        {
            if (GameController.Instance == null || GameController.Instance.State != GameState.Playing)
            {
                return;
            }

            transform.position += (Vector3)(velocity * Time.deltaTime);
            transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);
        }
    }
}
