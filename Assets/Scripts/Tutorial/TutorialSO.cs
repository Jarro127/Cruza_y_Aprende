using System;
using System.Collections.Generic;
using UnityEngine;

namespace CruzaYAprende
{
    // Paradas de la práctica guiada, en orden. Las filas deben ser de pasto en el recorrido fijo.
    [CreateAssetMenu(fileName = "Tutorial", menuName = "Cruza y Aprende/Práctica guiada")]
    public sealed class TutorialSO : ScriptableObject
    {
        [Serializable]
        public sealed class Step
        {
            [Tooltip("Al llegar a esta fila se explica la norma.")]
            [SerializeField] private int _lessonRow;
            [Tooltip("Llegar a esta fila significa que el cruce se hizo bien.")]
            [SerializeField] private int _goalRow;
            [SerializeField] private TrafficRuleSO[] _rules = Array.Empty<TrafficRuleSO>();
            [SerializeField] private string _taskKey;

            public int LessonRow => _lessonRow;
            public int GoalRow => _goalRow;
            public IReadOnlyList<TrafficRuleSO> Rules => _rules;
            public string TaskKey => _taskKey;
        }

        [SerializeField] private Step[] _steps = Array.Empty<Step>();
        [Tooltip("Segundos que se muestra el aviso de acierto.")]
        [SerializeField, Min(0.5f)] private float _successTime = 2.5f;

        public IReadOnlyList<Step> Steps => _steps;
        public float SuccessTime => Mathf.Max(0.5f, _successTime);
    }
}
