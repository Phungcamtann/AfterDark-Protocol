using UnityEngine;

namespace AfterDarkProtocol.Enemies.Attacks
{
    /// <summary>
    /// Lightweight expanding blast sphere visual for explosions (placeholder until full VFX Graph/Particles).
    /// </summary>
    public class ExplosionVisualEffect : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private Renderer _renderer;
        private MaterialPropertyBlock _propertyBlock;
        private float _targetDiameter;
        private float _duration;
        private float _elapsed;
        private Color _baseColor;

        public static void Spawn(Vector3 position, float radius, Color color, float duration = 0.28f)
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "VFX_ExplosionFlash";
            sphere.transform.position = position;
            sphere.transform.localScale = Vector3.one * 0.25f;

            Collider col = sphere.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            Renderer renderer = sphere.GetComponent<Renderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            if (renderer != null && shader != null)
            {
                renderer.material = new Material(shader);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            ExplosionVisualEffect effect = sphere.AddComponent<ExplosionVisualEffect>();
            effect.Initialize(radius * 2f, color, duration);
        }

        private void Initialize(float targetDiameter, Color color, float duration)
        {
            _renderer = GetComponent<Renderer>();
            _propertyBlock = new MaterialPropertyBlock();
            _targetDiameter = Mathf.Max(0.5f, targetDiameter);
            _duration = Mathf.Max(0.05f, duration);
            _baseColor = color;
            ApplyVisual(0f);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            ApplyVisual(t);

            if (t >= 1f)
            {
                if (_renderer != null && _renderer.material != null)
                {
                    Destroy(_renderer.material);
                }

                Destroy(gameObject);
            }
        }

        private void ApplyVisual(float t)
        {
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            float scale = Mathf.Lerp(0.25f, _targetDiameter, eased);
            transform.localScale = Vector3.one * scale;

            if (_renderer != null)
            {
                Color faded = Color.Lerp(_baseColor, new Color(_baseColor.r * 0.2f, _baseColor.g * 0.1f, 0f, 1f), t);
                _renderer.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, faded);
                _propertyBlock.SetColor(ColorId, faded);
                _renderer.SetPropertyBlock(_propertyBlock);
            }
        }
    }
}
