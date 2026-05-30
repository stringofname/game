using UnityEngine;

namespace PersonalStardust
{
    public sealed class Hazard : MonoBehaviour
    {
        public float Radius { get; private set; }
        public int Damage { get { return 1; } }

        private Vector2 velocity;
        private float rotationSpeed;

        public static Hazard Create(Vector3 position, Vector2 velocity, float radius, GameSettings settings, int wave)
        {
            GameObject obj = new GameObject("Meteor");
            obj.transform.position = position;
            Hazard hazard = obj.AddComponent<Hazard>();
            hazard.Initialize(velocity, radius, settings, wave);
            return hazard;
        }

        private void Initialize(Vector2 startVelocity, float radius, GameSettings settings, int wave)
        {
            velocity = startVelocity;
            Radius = radius;
            rotationSpeed = Random.Range(-150f, 150f);

            SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = ProceduralSprites.Asteroid(96, new Color(0.72f, 0.62f, 0.52f), settings.DangerColor, Random.Range(0f, 100f));
            renderer.sortingOrder = 4;
            transform.localScale = Vector3.one * (radius * 2.2f);

            GameObject core = new GameObject("Hot Core");
            core.transform.SetParent(transform, false);
            SpriteRenderer coreRenderer = core.AddComponent<SpriteRenderer>();
            coreRenderer.sprite = ProceduralSprites.Circle(48, settings.DangerColor, new Color(1f, 0.75f, 0.2f));
            coreRenderer.sortingOrder = 3;
            core.transform.localScale = Vector3.one * Mathf.Lerp(0.16f, 0.24f, wave / 7f);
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
