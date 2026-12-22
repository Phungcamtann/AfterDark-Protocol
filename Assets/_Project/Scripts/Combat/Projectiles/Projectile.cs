using System;
using System.Collections.Generic;
using AfterDarkProtocol.Core;
using UnityEngine;

namespace AfterDarkProtocol.Combat.Projectiles
{
    /// <summary>
    /// Pooled projectile using continuous SphereCast stepping to prevent high-speed tunneling.
    /// Supports straight or gravity-arced trajectories, piercing, and status-effect payloads.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly RaycastHit[] _hitBuffer = new RaycastHit[16];
        private readonly HashSet<Collider> _hitColliders = new HashSet<Collider>();

        private Renderer _renderer;
        private TrailRenderer _trailRenderer;
        private MaterialPropertyBlock _propertyBlock;

        private ProjectileDataSO _data;
        private GameObject _owner;
        private CombatTeam _ownerTeam;
        private Action<Projectile> _releaseCallback;
        private Vector3 _velocity;
        private float _totalDamage;
        private float _elapsedTime;
        private float _distanceTraveled;
        private int _remainingPierces;
        private bool _isReleased;

        private void Awake()
        {
            _renderer = GetComponentInChildren<Renderer>();
            _trailRenderer = GetComponentInChildren<TrailRenderer>();
            _propertyBlock = new MaterialPropertyBlock();
        }

        public void Initialize(
            ProjectileDataSO data,
            Vector3 position,
            Vector3 direction,
            float weaponDamage,
            GameObject owner,
            Action<Projectile> releaseCallback)
        {
            _data = data;
            _owner = owner;
            IDamageable ownerDamageable = owner != null ? owner.GetComponentInParent<IDamageable>() : null;
            _ownerTeam = ownerDamageable != null ? ownerDamageable.Team : CombatTeam.Neutral;
            _releaseCallback = releaseCallback;
            _totalDamage = Mathf.Max(0f, weaponDamage + data.BonusDamage);
            _elapsedTime = 0f;
            _distanceTraveled = 0f;
            _remainingPierces = data.PierceCount;
            _isReleased = false;
            _hitColliders.Clear();

            Vector3 normalizedDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            _velocity = normalizedDir * data.Speed;

            transform.SetPositionAndRotation(position, Quaternion.LookRotation(normalizedDir, Vector3.up));

            ApplyVisualTint(data.TintColor);

            if (_trailRenderer != null)
            {
                _trailRenderer.Clear();
            }
        }

        private void Update()
        {
            if (_isReleased || _data == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (_data.GravityMultiplier > 0f)
            {
                _velocity += Physics.gravity * (_data.GravityMultiplier * dt);
            }

            Vector3 step = _velocity * dt;
            float stepDistance = step.magnitude;

            if (stepDistance > 0.0001f)
            {
                Vector3 stepDir = step / stepDistance;
                if (ProcessCollisions(transform.position, stepDir, stepDistance))
                {
                    return;
                }

                transform.position += step;
                transform.rotation = Quaternion.LookRotation(stepDir, Vector3.up);
                _distanceTraveled += stepDistance;
            }

            _elapsedTime += dt;
            if (_elapsedTime >= _data.Lifetime || _distanceTraveled >= _data.MaxRange)
            {
                Release();
            }
        }

        private bool ProcessCollisions(Vector3 origin, Vector3 direction, float distance)
        {
            int hitCount = Physics.SphereCastNonAlloc(
                origin,
                _data.HitRadius,
                direction,
                _hitBuffer,
                distance,
                _data.HitMask,
                QueryTriggerInteraction.Ignore);

            if (hitCount <= 0)
            {
                return false;
            }

            SortHitsByDistance(hitCount);

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _hitBuffer[i];
                Collider col = hit.collider;

                if (col == null || _hitColliders.Contains(col))
                {
                    continue;
                }

                if (_owner != null && col.transform.IsChildOf(_owner.transform))
                {
                    continue;
                }

                _hitColliders.Add(col);

                IDamageable damageable = col.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    // Pass straight through allies of the same team (no friendly fire, no blocked shots).
                    if (_ownerTeam != CombatTeam.Neutral && damageable.Team == _ownerTeam)
                    {
                        continue;
                    }

                    if (!damageable.IsAlive)
                    {
                        continue;
                    }

                    DamageInfo damageInfo = new DamageInfo(
                        amount: _totalDamage,
                        damageType: _data.DamageType,
                        hitPoint: hit.point,
                        hitNormal: hit.normal,
                        knockbackForce: _data.KnockbackForce,
                        source: _owner,
                        statusEffects: _data.OnHitStatusEffects);

                    damageable.TakeDamage(damageInfo);

                    if (_remainingPierces > 0)
                    {
                        _remainingPierces--;
                        continue;
                    }

                    transform.position = hit.point;
                    Release();
                    return true;
                }

                // Non-damageable solid obstacle (walls, cover, terrain) always stops the projectile.
                transform.position = hit.point;
                Release();
                return true;
            }

            return false;
        }

        private void SortHitsByDistance(int count)
        {
            for (int i = 1; i < count; i++)
            {
                RaycastHit key = _hitBuffer[i];
                int j = i - 1;
                while (j >= 0 && _hitBuffer[j].distance > key.distance)
                {
                    _hitBuffer[j + 1] = _hitBuffer[j];
                    j--;
                }
                _hitBuffer[j + 1] = key;
            }
        }

        private void ApplyVisualTint(Color tint)
        {
            if (_renderer != null)
            {
                _renderer.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, tint);
                _propertyBlock.SetColor(ColorId, tint);
                _renderer.SetPropertyBlock(_propertyBlock);
            }

            if (_trailRenderer != null)
            {
                Color endColor = new Color(tint.r, tint.g, tint.b, 0f);
                _trailRenderer.startColor = tint;
                _trailRenderer.endColor = endColor;
            }
        }

        private void Release()
        {
            if (_isReleased)
            {
                return;
            }

            _isReleased = true;

            if (_releaseCallback != null)
            {
                _releaseCallback.Invoke(this);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
