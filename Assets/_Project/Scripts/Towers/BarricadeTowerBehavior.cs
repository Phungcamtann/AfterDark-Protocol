using AfterDarkProtocol.Core;
using UnityEngine;

namespace AfterDarkProtocol.Towers
{
    /// <summary>
    /// Heavy defensive barricade behavior: absorbs enemy attacks at chokepoints and optionally
    /// reflects thorns damage back to melee attackers when configured on <see cref="TowerDataSO"/>.
    /// </summary>
    [RequireComponent(typeof(TowerBase))]
    public class BarricadeTowerBehavior : MonoBehaviour
    {
        private TowerBase _towerBase;

        private void Awake()
        {
            _towerBase = GetComponent<TowerBase>();
        }

        private void OnEnable()
        {
            if (_towerBase != null)
            {
                _towerBase.OnTowerDamaged += HandleTowerDamaged;
            }
        }

        private void OnDisable()
        {
            if (_towerBase != null)
            {
                _towerBase.OnTowerDamaged -= HandleTowerDamaged;
            }
        }

        private void HandleTowerDamaged(TowerBase tower, DamageInfo damageInfo)
        {
            if (tower.Data == null || tower.Data.ThornsReflectDamage <= 0f || damageInfo.Source == null)
            {
                return;
            }

            IDamageable attacker = damageInfo.Source.GetComponentInParent<IDamageable>();
            if (attacker != null && attacker.IsAlive && attacker.Team != CombatTeam.Player)
            {
                DamageInfo thorns = new DamageInfo(
                    amount: tower.Data.ThornsReflectDamage,
                    damageType: DamageType.Physical,
                    hitPoint: damageInfo.Source.transform.position,
                    hitNormal: Vector3.up,
                    source: gameObject);

                attacker.TakeDamage(thorns);
            }
        }
    }
}
