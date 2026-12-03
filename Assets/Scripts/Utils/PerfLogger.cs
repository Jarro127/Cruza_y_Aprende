using System;
using UnityEngine;

namespace CruzaYAprende
{
    // Medición de rendimiento para el cierre: solo existe si el ejecutable arranca con -perf.
    // Escribe en Player.log; no muestra nada en pantalla ni toca las escenas.
    public sealed class PerfLogger : MonoBehaviour
    {
        private const string Argument = "-perf";
        private const float IntervalSeconds = 30f;
        // Un cuadro más lento que esto no alcanza 60 FPS (con 5 % de margen).
        private const float SlowFrameSeconds = 1.05f / 60f;
        // Los primeros segundos incluyen la carga y falsearían el peor cuadro.
        private const float WarmupSeconds = 3f;

        private float _elapsed;
        private float _worst;
        private int _frames;
        private int _slowFrames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateIfRequested()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), Argument) < 0) return;
            var host = new GameObject(nameof(PerfLogger));
            DontDestroyOnLoad(host);
            host.AddComponent<PerfLogger>();
        }

        private void Start()
        {
            Debug.Log($"[PERF] CPU: {SystemInfo.processorType} | GPU: {SystemInfo.graphicsDeviceName} " +
                      $"({SystemInfo.graphicsDeviceType}) | RAM: {SystemInfo.systemMemorySize} MB | " +
                      $"SO: {SystemInfo.operatingSystem} | Calidad: " +
                      $"{QualitySettings.names[QualitySettings.GetQualityLevel()]} | vSync: {QualitySettings.vSyncCount}");
        }

        private void Update()
        {
            if (Time.realtimeSinceStartup < WarmupSeconds) return;

            // Tiempo real: la pausa (timeScale 0) no altera la medición.
            float delta = Time.unscaledDeltaTime;
            _elapsed += delta;
            _frames++;
            if (delta > _worst) _worst = delta;
            if (delta > SlowFrameSeconds) _slowFrames++;
            if (_elapsed >= IntervalSeconds) Report();
        }

        private void OnApplicationQuit() => Report();

        private void Report()
        {
            if (_frames == 0) return;
            Debug.Log($"[PERF] {Screen.width}x{Screen.height} | {_elapsed:F0} s | " +
                      $"media {_frames / _elapsed:F0} FPS | peor cuadro {_worst * 1000f:F1} ms | " +
                      $"cuadros bajo 60 FPS: {100f * _slowFrames / _frames:F1} % | " +
                      $"memoria Unity {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024)} MB");
            _elapsed = 0f;
            _worst = 0f;
            _frames = 0;
            _slowFrames = 0;
        }
    }
}
