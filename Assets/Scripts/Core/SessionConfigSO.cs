using UnityEngine;

namespace CruzaYAprende
{
    [CreateAssetMenu(fileName = "Session_Default", menuName = "Cruza y Aprende/Sesión")]
    public sealed class SessionConfigSO : ScriptableObject
    {
        [Header("Partida")]
        [SerializeField, Min(1)] private int _lives = 3;
        [Tooltip("Espera, en segundos reales, entre perder una vida y reaparecer.")]
        [SerializeField, Min(0.1f)] private float _respawnDelay = 1f;
        [SerializeField] private string _menuScene = "MainMenu";
        [SerializeField] private string _gameScene = "Game";

        [Header("Golpe")]
        [SerializeField, Min(0.01f)] private float _hitDuration = 0.15f;
        [SerializeField] private Vector3 _hitScale = new Vector3(1.2f, 0.25f, 1.2f);

        public int Lives => Mathf.Max(1, _lives);
        public float RespawnDelay => Mathf.Max(HitDuration, _respawnDelay);
        public string MenuScene => _menuScene;
        public string GameScene => _gameScene;
        public float HitDuration => Mathf.Max(0.01f, _hitDuration);
        public Vector3 HitScale => _hitScale;
    }
}
