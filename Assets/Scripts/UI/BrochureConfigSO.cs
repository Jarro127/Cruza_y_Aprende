using System;
using System.Collections.Generic;
using UnityEngine;

namespace CruzaYAprende
{
    // Qué normas salen en el folleto, en qué sección y en qué orden.
    [CreateAssetMenu(fileName = "Brochure", menuName = "Cruza y Aprende/Folleto")]
    public sealed class BrochureConfigSO : ScriptableObject
    {
        [Serializable]
        public sealed class Section
        {
            [SerializeField] private string _titleKey;
            [SerializeField] private GameModes _mode;
            [SerializeField] private TrafficRuleSO[] _rules = Array.Empty<TrafficRuleSO>();

            public string TitleKey => _titleKey;
            public GameModes Mode => _mode;
            public IReadOnlyList<TrafficRuleSO> Rules => _rules;
        }

        [SerializeField] private Section[] _sections = Array.Empty<Section>();

        public IReadOnlyList<Section> Sections => _sections;
    }
}
