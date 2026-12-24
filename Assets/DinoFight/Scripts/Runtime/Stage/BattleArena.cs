using UnityEngine;

namespace DinoFight.Stage
{
    /// <summary>Geografía de un escenario: dónde se aparece, dónde está el suelo y dónde se cae.</summary>
    public sealed class BattleArena : MonoBehaviour
    {
        [SerializeField] private Transform[] startPoints = new Transform[4];
        [SerializeField] private Transform[] respawnPoints = new Transform[4];
        [Tooltip("Suelo principal: la CPU lo usa para saber si está fuera del escenario.")]
        [SerializeField] private Collider mainFloor;
        [Tooltip("Salir de este rectángulo elimina al luchador.")]
        [SerializeField] private Rect blastZone = new(-15f, -7f, 30f, 20f);
        [SerializeField] private Rect cameraZone = new(-9f, -1f, 18f, 9f);

        public Rect BlastZone => blastZone;
        public Rect CameraZone => cameraZone;
        public float FloorLeft => mainFloor.bounds.min.x;
        public float FloorRight => mainFloor.bounds.max.x;
        public float FloorTop => mainFloor.bounds.max.y;

        public Vector3 StartPoint(int slot) => startPoints[slot].position;
        public Vector3 RespawnPoint(int slot) => respawnPoints[slot].position;
        public bool IsOutside(Vector3 position) => !blastZone.Contains(new Vector2(position.x, position.y));

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.2f);
            Gizmos.DrawWireCube(blastZone.center, blastZone.size);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(cameraZone.center, cameraZone.size);
        }
    }
}
