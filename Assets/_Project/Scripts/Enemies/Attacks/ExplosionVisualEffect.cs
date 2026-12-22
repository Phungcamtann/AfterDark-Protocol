using System.Collections.Generic;
using UnityEngine;

namespace AfterDarkProtocol.Enemies.Attacks
{
    /// <summary>
    /// Lightweight pooled expanding blast sphere visual for explosions and boss slams
    /// (placeholder until full VFX Graph/Particles). Uses a shared unlit material and
    /// MaterialPropertyBlock to avoid runtime Instantiate/Destroy and material leaks.
    /// </summary>
    public class ExplosionVisualEffect : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Stack<ExplosionVisualEffect> Pool = new Stack<ExplosionVisualEffect>();
        private static Material SharedMaterial;

        private Renderer _renderer;
        private MaterialPropertyBlock _propertyBlock;
        private float _targetDiameter;
        private float _duration;
        private float _elapsed;
        private Color _baseColor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Pool.Clear();
            SharedMaterial = null;
        }

        public static void Spawn(Vector3 position, float radius, Color color, float duration = 0.28f)
        {
            ExplosionVisualEffect effect = GetFromPool();
            effect.transform.position = position;
            effect.gameObject.SetActive(true);
            effect.Initialize(radius * 2f, color, duration);
        }

        private static ExplosionVisualEffect GetFromPool()
        {
            while (Pool.Count > 0)
            {
                ExplosionVisualEffect pooled = Pool.Pop();
                if (pooled != null)
                {
                    return pooled;
                }
            }

            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "VFX_ExplosionFlash";
            sphere.transform.localScale = Vector3.one * 0.25f;

            Collider col = sphere.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            Renderer renderer = sphere.GetComponent<Renderer>();
            if (renderer != null)
            {
                if (SharedMaterial == null)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                    if (shader != null)
                    {
                        SharedMaterial = new Material(shader);
                    }
                }

                if (SharedMaterial != null)
                {
                    renderer.sharedMaterial = SharedMaterial;
                }

                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            ExplosionVisualEffect created = sphere.AddComponent<ExplosionVisualEffect>();
            created._renderer = renderer;
            created._propertyBlock = new MaterialPropertyBlock();
            return created;
        }

        private void Initialize(float targetDiameter, Color color, float duration)
        {
            if (_renderer == null)
            {
                _renderer = GetComponent<Renderer>();
            }

            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            _targetDiameter = Mathf.Max(0.5f, targetDiameter);
            _duration = Mathf.Max(0.05f, duration);
            _elapsed = 0f;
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
                gameObject.SetActive(false);
                Pool.Push(this);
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
