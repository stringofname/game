using UnityEngine;

namespace PersonalStardust
{
    public sealed class Starfield : MonoBehaviour
    {
        private struct Star
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public float Speed;
            public float Twinkle;
            public float BaseScale;
        }

        private Camera targetCamera;
        private GameSettings settings;
        private Star[] stars;

        public static Starfield Create(Camera camera, GameSettings settings)
        {
            GameObject obj = new GameObject("Procedural Starfield");
            Starfield starfield = obj.AddComponent<Starfield>();
            starfield.Initialize(camera, settings);
            UnityEngine.Object.DontDestroyOnLoad(obj);
            return starfield;
        }

        private void Initialize(Camera camera, GameSettings gameSettings)
        {
            targetCamera = camera;
            settings = gameSettings;
            stars = new Star[96];

            for (int i = 0; i < stars.Length; i++)
            {
                GameObject starObj = new GameObject("Star " + i.ToString("00"));
                starObj.transform.SetParent(transform, false);

                SpriteRenderer renderer = starObj.AddComponent<SpriteRenderer>();
                renderer.sprite = ProceduralSprites.Circle(24, Color.white, settings.PrimaryColor);
                renderer.sortingOrder = -20;

                float scale = Random.Range(0.025f, 0.085f);
                starObj.transform.localScale = Vector3.one * scale;
                starObj.transform.position = RandomStarPosition();

                Color color = Color.Lerp(new Color(0.45f, 0.66f, 0.95f), Color.white, Random.value);
                color.a = Random.Range(0.25f, 0.82f);
                renderer.color = color;

                stars[i] = new Star
                {
                    Transform = starObj.transform,
                    Renderer = renderer,
                    Speed = Random.Range(0.12f, 0.5f),
                    Twinkle = Random.Range(1.3f, 4.2f),
                    BaseScale = scale
                };
            }
        }

        private void Update()
        {
            if (targetCamera == null || stars == null)
            {
                return;
            }

            float halfWidth = targetCamera.orthographicSize * targetCamera.aspect;
            float halfHeight = targetCamera.orthographicSize;

            for (int i = 0; i < stars.Length; i++)
            {
                Star star = stars[i];
                if (star.Transform == null)
                {
                    continue;
                }

                Vector3 position = star.Transform.position;
                position.y -= star.Speed * Time.unscaledDeltaTime;

                if (position.y < -halfHeight - 0.4f)
                {
                    position.y = halfHeight + Random.Range(0.1f, 0.8f);
                    position.x = Random.Range(-halfWidth - 0.2f, halfWidth + 0.2f);
                }

                star.Transform.position = position;
                float pulse = 0.82f + Mathf.Sin(Time.unscaledTime * star.Twinkle + i) * 0.18f;
                star.Transform.localScale = Vector3.one * star.BaseScale * pulse;
            }
        }

        private Vector3 RandomStarPosition()
        {
            float halfWidth = targetCamera.orthographicSize * targetCamera.aspect;
            float halfHeight = targetCamera.orthographicSize;
            return new Vector3(Random.Range(-halfWidth, halfWidth), Random.Range(-halfHeight, halfHeight), 1f);
        }
    }
}
