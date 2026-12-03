using System;
using UnityEngine;

namespace CruzaYAprende
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class PlayerCollision : MonoBehaviour
    {
        public event Action OnVehicleHit;
        public event Action OnTrainHit;

        private GridMovement _movement;

        private void Awake() => _movement = GetComponent<GridMovement>();

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<Vehicle>() != null)
            {
                // Sobre el puente los vehículos pasan por debajo.
                if (_movement == null || !_movement.IsElevated) OnVehicleHit?.Invoke();
            }
            else if (other.GetComponentInParent<TrainHazard>() != null)
                OnTrainHit?.Invoke();
        }
    }
}
