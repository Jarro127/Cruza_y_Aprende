using UnityEngine;

namespace CruzaYAprende
{
    public sealed class SandboxPoolItem : MonoBehaviour, IPoolable
    {
        public int Marker { get; private set; }
        public int GetCalls { get; private set; }
        public int ReleaseCalls { get; private set; }

        public void MarkUsed(int value)
        {
            Marker = value;
        }

        public void OnPoolGet()
        {
            Marker = 0;
            GetCalls++;
        }

        public void OnPoolRelease()
        {
            Marker = 0;
            ReleaseCalls++;
        }
    }
}
