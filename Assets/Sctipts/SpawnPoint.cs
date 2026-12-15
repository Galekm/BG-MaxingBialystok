using UnityEngine;

/// <summary>
/// Punkt, w którym pojawia się gracz po przejściu przez drzwi z takim samym ID.
/// Postaw pusty obiekt tuż przy drzwiach i dodaj ten skrypt.
/// </summary>
public class SpawnPoint : MonoBehaviour
{
    public string id = "dom_wejscie";

    // Awake, żeby gracz był na miejscu, zanim kamera ustawi się na starcie
    void Awake()
    {
        if (string.IsNullOrEmpty(SceneDoor.PendingSpawnId) || SceneDoor.PendingSpawnId != id) return;
        SceneDoor.PendingSpawnId = null;

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("SpawnPoint: w scenie nie ma obiektu z tagiem Player.", this);
            return;
        }

        Vector3 position = transform.position;
        position.z = player.transform.position.z;
        player.transform.position = position;

        var body = player.GetComponent<Rigidbody2D>();
        if (body != null) body.position = position;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, 0.3f);
    }
}
