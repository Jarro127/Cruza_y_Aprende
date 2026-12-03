using UnityEngine;

namespace CruzaYAprende
{
    public sealed class SandboxPoolProbe : MonoBehaviour
    {
        [Header("Pool de demostración")]
        [SerializeField] private SandboxPoolItem _prefab;
        [SerializeField, Min(2)] private int _prewarm = 2;
        [SerializeField, Min(2)] private int _maxCapacity = 4;
        [SerializeField, Min(1)] private int _growthBatch = 2;
        [SerializeField, Min(1)] private int _verificationCycles = 100;
        [SerializeField] private Vector3[] _displayPositions =
        {
            new Vector3(-4f, 0f, -3f), new Vector3(-4f, 0f, -4f)
        };

        private ObjectPool<SandboxPoolItem> _pool;
        private bool _started;

        public bool Passed { get; private set; }
        public int VerifiedCycles { get; private set; }
        public int CountAll => _pool == null ? 0 : _pool.CountAll;
        public int CountActive => _pool == null ? 0 : _pool.CountActive;

        private void Awake()
        {
            _pool = new ObjectPool<SandboxPoolItem>(_prefab, transform,
                _prewarm, _maxCapacity, _growthBatch);
        }

        private void OnEnable()
        {
            if (_started) DisplayItems();
        }

        private void Start()
        {
            Passed = _pool.CountAll == _prewarm && _pool.CountAvailable == _prewarm;
            for (int i = 0; i < _maxCapacity; i++) Passed &= _pool.Get() != null;
            Passed &= _pool.CountAll == _maxCapacity && !_pool.TryGet(out _);
            _pool.ReleaseAll();
            Passed &= _pool.CountActive == 0;
            Passed &= !_pool.Release(_prefab);

            for (int i = 0; i < _verificationCycles; i++)
            {
                SandboxPoolItem first = _pool.Get();
                Passed &= first.Marker == 0;
                first.MarkUsed(i + 1);
                first.transform.localScale *= 2f;
                Passed &= _pool.Release(first);
                Passed &= first.Marker == 0 && !first.gameObject.activeSelf;
                Passed &= !_pool.Release(first);
                SandboxPoolItem second = _pool.Get();
                Passed &= second == first && second.Marker == 0;
                Passed &= second.transform.localScale == _prefab.transform.localScale;
                Passed &= _pool.Release(second);
                VerifiedCycles++;
            }
            Passed &= _pool.CountAll == _maxCapacity;

            using (var fixedPool = new ObjectPool<SandboxPoolItem>(_prefab, transform, 1, 1, 1, false))
            {
                SandboxPoolItem item = fixedPool.Get();
                Passed &= !fixedPool.TryGet(out _);
                Passed &= fixedPool.Release(item);
            }
            if (!Passed) Debug.LogError("Sandbox: comprobación del pool fallida.");
            _started = true;
            DisplayItems();
        }

        private void DisplayItems()
        {
            foreach (Vector3 position in _displayPositions)
                if (_pool.TryGet(out SandboxPoolItem item))
                    item.transform.position = position + Vector3.up * _prefab.transform.localPosition.y;
        }

        private void OnDisable()
        {
            _pool?.ReleaseAll();
        }

        private void OnDestroy()
        {
            _pool?.Dispose();
        }
    }
}
