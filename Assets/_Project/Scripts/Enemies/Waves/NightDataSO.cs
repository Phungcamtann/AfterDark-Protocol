using System.Collections.Generic;
using UnityEngine;

namespace AfterDarkProtocol.Enemies.Waves
{
    /// <summary>
    /// Data-driven configuration for a full Night encounter containing multiple sequential waves
    /// culminating in a night-end Boss, plus the Scrap bonus awarded upon surviving the night.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SO_Night_New",
        menuName = "AfterDark Protocol/Enemies/Night Data")]
    public class NightDataSO : ScriptableObject
    {
        [Header("Night Identity & Reward")]
        [SerializeField] private string _nightName = "Night 1: First Breach";
        [SerializeField, Min(0)] private int _nightClearBonusScrap = 250;

        [Header("Waves In This Night")]
        [SerializeField] private List<WaveDataSO> _waves = new List<WaveDataSO>();

        public string NightName => _nightName;
        public int NightClearBonusScrap => _nightClearBonusScrap;
        public IReadOnlyList<WaveDataSO> Waves => _waves;
    }
}
