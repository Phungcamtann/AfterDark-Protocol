using System.Collections.Generic;
using UnityEngine;

namespace AfterDarkProtocol.Enemies.Boss
{
    /// <summary>
    /// Pooled ground telegraph indicator for boss skills (expanding circle for Slam/Summon,
    /// directional bar for Acid Barrage). Uses shared unlit material + MaterialPropertyBlock.
    /// </summary>
    public class BossTelegraphIndicator : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Stack<BossTelegraphIndicator> CirclePool = new Stack<BossTelegraphIndicator>();
        private static readonly Stack<BossTelegraphIndicator> BarPool = new Stack<BossTelegraphIndicator>();
        private static Material SharedMaterial;

        private bool _isCircle;
        private Renderer _renderer;
        private MaterialPropertyBlock _propertyBlock;
        private Color _baseColor;
        private float _targetDiameter;
        private float _targetLength;
        private float _targetWidth;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            CirclePool.Clear();
            BarPool.Clear();
            SharedMaterial = null;
        }

        public static BossTelegraphIndicator SpawnCircle(Vector3 center, float radius, Color color)
        {
            BossTelegraphIndicator indicator = GetFromPool(isCircle: true);
            indicator.transform.position = new Vector3(center.x, 0.05f, center.z);
            indicator.transform.rotation = Quaternion.identity;
            indicator._targetDiameter = Mathf.Max(0.5f, radius * 2f);
            indicator._baseColor = color;
            indicator.gameObject.SetActive(true);
            indicator.SetProgress(0f);
            return indicator;
        }

        public static BossTelegraphIndicator SpawnDirectionalBar(
            Vector3 origin,
            Vector3 direction,
            float length,
            float width,
            Color color)
        {
            BossTelegraphIndicator indicator = GetFromPool(isCircle: false);
            indicator._targetLength = Mathf.Max(1f, length);
            indicator._targetWidth = Mathf.Max(0.4f, width);
            indicator._baseColor = color;
            indicator.UpdateDirection(origin, direction);
            indicator.gameObject.SetActive(true);
            indicator.SetProgress(0f);
            return indicator;
        }

        public void UpdateDirection(Vector3 origin, Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = Vector3.forward;
            }
            else
            {
                direction.Normalize();
            }

            Vector3 midPoint = origin + direction * (_targetLength * 0.5f);
            transform.position = new Vector3(midPoint.x, 0.05f, midPoint.z);
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }

        public void SetProgress(float normalizedProgress)
        {
            float t = Mathf.Clamp01(normalizedProgress);

            if (_isCircle)
            {
                float diameter = Mathf.Lerp(_targetDiameter * 0.2f, _targetDiameter, t);
                transform.localScale = new Vector3(diameter, 0.02f, diameter);
            }
            else
            {
                float width = Mathf.Lerp(_targetWidth * 0.35f, _targetWidth, t);
                transform.localScale = new Vector3(width, 0.02f, _targetLength);
            }

            if (_renderer != null)
            {
                Color c = Color.Lerp(_baseColor * 0.45f, _baseColor, t);
                c.a = 1f;
                _renderer.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, c);
                _propertyBlock.SetColor(ColorId, c);
                _renderer.SetPropertyBlock(_propertyBlock);
            }
        }

        public void Release()
        {
            gameObject.SetActive(false);
            if (_isCircle)
            {
                CirclePool.Push(this);
            }
            else
            {
                BarPool.Push(this);
            }
        }

        private static BossTelegraphIndicator GetFromPool(bool isCircle)
        {
            Stack<BossTelegraphIndicator> stack = isCircle ? CirclePool : BarPool;
            while (stack.Count > 0)
            {
                BossTelegraphIndicator pooled = stack.Pop();
                if (pooled != null)
                {
                    return pooled;
                }
            }

            PrimitiveType primitive = isCircle ? PrimitiveType.Cylinder : PrimitiveType.Cube;
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = isCircle ? "VFX_TelegraphCircle" : "VFX_TelegraphBar";

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            Renderer renderer = go.GetComponent<Renderer>();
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

            BossTelegraphIndicator indicator = go.AddComponent<BossTelegraphIndicator>();
            indicator._isCircle = isCircle;
            indicator._renderer = renderer;
            indicator._propertyBlock = new MaterialPropertyBlock();
            return indicator;
        }
    }
}
