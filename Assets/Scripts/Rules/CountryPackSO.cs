using System;
using UnityEngine;

namespace CruzaYAprende
{
    [CreateAssetMenu(fileName = "CountryPack", menuName = "Cruza y Aprende/Paquete de país")]
    public sealed class CountryPackSO : ScriptableObject
    {
        [SerializeField] private TrafficRuleSO[] _rules = Array.Empty<TrafficRuleSO>();

        public TrafficRuleSO FindRule(RuleKind kind, GameModes mode)
        {
            foreach (TrafficRuleSO rule in _rules)
                if (rule != null && rule.Kind == kind && rule.AppliesTo(mode)) return rule;
            return null;
        }
    }
}
