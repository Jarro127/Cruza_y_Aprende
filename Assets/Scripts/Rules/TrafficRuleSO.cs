using System;
using UnityEngine;

namespace CruzaYAprende
{
    // El evaluador identifica las reglas por tipo; el Id y los textos viven en el asset.
    public enum RuleKind { TrafficLight, Crosswalk, RailBarrier, PedestrianBridge, StopSign, EmergencyYield }

    public enum RuleSeverity { Minor, Serious }

    [Flags]
    public enum GameModes { None = 0, Pedestrian = 1, Driver = 2 }

    [CreateAssetMenu(fileName = "Rule", menuName = "Cruza y Aprende/Regla de tránsito")]
    public sealed class TrafficRuleSO : ScriptableObject
    {
        [Header("Identificación")]
        [SerializeField] private string _id;
        [SerializeField] private RuleKind _kind;
        [SerializeField] private RuleSeverity _severity;
        [SerializeField] private GameModes _modes = GameModes.Pedestrian;

        // TODO-REGLA: verificar textos y fundamento contra el reglamento vigente.
        [Header("Textos")]
        [SerializeField] private UnityEngine.Localization.LocalizedString _displayName;
        [SerializeField] private UnityEngine.Localization.LocalizedString _message;

        // TODO-REGLA: las fichas son borradores generales de seguridad vial, sin artículos ni cifras.
        [Header("Ficha")]
        [SerializeField] private UnityEngine.Localization.LocalizedString _whatItSays;
        [SerializeField] private UnityEngine.Localization.LocalizedString _whyItMatters;
        [SerializeField] private UnityEngine.Localization.LocalizedString _howToDoIt;
        [SerializeField] private UnityEngine.Localization.LocalizedString _commonMistake;
        [SerializeField] private UnityEngine.Localization.LocalizedString _tip;
        [Tooltip("Opcional. Solo con una fuente verificada; si queda vacía no se muestra.")]
        [SerializeField] private UnityEngine.Localization.LocalizedString _citation;

        [Header("Presentación")]
        [Tooltip("Color del popup. Con alfa 0, el menú de la tarea 16 asigna uno inicial.")]
        [SerializeField] private Color _color;
        [Tooltip("Lo genera el menú de la tarea 25 desde un modelo Kenney.")]
        [SerializeField] private Sprite _icon;

        public UnityEngine.Localization.LocalizedString WhatItSays => _whatItSays;
        public UnityEngine.Localization.LocalizedString WhyItMatters => _whyItMatters;
        public UnityEngine.Localization.LocalizedString HowToDoIt => _howToDoIt;
        public UnityEngine.Localization.LocalizedString CommonMistake => _commonMistake;
        public UnityEngine.Localization.LocalizedString Tip => _tip;
        public bool HasTip => _tip != null && !_tip.IsEmpty;
        public UnityEngine.Localization.LocalizedString Citation => _citation;
        public bool HasCitation => _citation != null && !_citation.IsEmpty;
        public Sprite Icon => _icon;

        public Color Color => _color;
        public string Id => _id;
        public RuleKind Kind => _kind;
        public RuleSeverity Severity => _severity;
        public UnityEngine.Localization.LocalizedString DisplayName => _displayName;
        public UnityEngine.Localization.LocalizedString Message => _message;

        public bool AppliesTo(GameModes mode) => (_modes & mode) != 0;
    }
}
