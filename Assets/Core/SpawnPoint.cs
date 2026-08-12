using UnityEngine;

// Marker dropped in a gameplay scene at a candidate spawn location.
// GameManager looks these up by name (matching a MapEntry.spawnPointNames
// entry chosen in the main menu) after loading the scene.
public class SpawnPoint : MonoBehaviour
{
    public string pointName = "Default";

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(transform.position, 0.5f);

        Gizmos.DrawLine(
            transform.position,
            transform.position + transform.forward * 1f
        );
    }
}
