using UnityEngine;

namespace CruzaYAprende
{
    // Modo elegido en la portada. Sobrevive al cambio de escena; el estado de la partida no.
    public static class GameModeSelection
    {
        public static GameModes Current { get; set; } = GameModes.Pedestrian;
        // Práctica guiada: recorrido fijo con las normas del Peatón y sin perder vidas.
        public static bool Practice { get; set; }

        // Sin recarga de dominio, el Editor conservaría el modo de la sesión de Play anterior.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Current = GameModes.Pedestrian;
            Practice = false;
        }
    }
}
