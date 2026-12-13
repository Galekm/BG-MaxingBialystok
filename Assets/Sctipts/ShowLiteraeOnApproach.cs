using UnityEngine;

/// <summary>
/// Pokazuje obiekt "literae" po podejsciu gracza do obiektu GG.
/// Domyślnie szuka dziecka o nazwie "Literae"; mozna rowniez przypisac recznie w inspektorze.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class ShowLiteraeOnApproach : MonoBehaviour
{
    [Header("Ustawienia")]
    [Tooltip("Odleglosc od gracza, przy ktorej litera pojawia sie (w jednostkach swiata).")]
    [Min(0f)] public float activationDistance = 2.5f;

    [Header("Odniesienie (opcjonalne)")]
    [Tooltip("Obiekt literae do pokazania/ukrycia. Jesli puste, szuka dziecka o nazwie 'Literae'.")]
    public GameObject literaeObject;

    private Transform player;
    private GameObject literae;

    void Awake()
    {
        literae = literaeObject;
        if (literae == null)
        {
            var child = transform.Find("Literae");
            if (child != null)
                literae = child.gameObject;
        }

        if (literae != null)
            literae.SetActive(false);
    }

    void Start()
    {
        var playerGo = GameObject.FindGameObjectWithTag("Player");
        if (playerGo != null)
            player = playerGo.transform;
    }

    void Update()
    {
        if (player == null || literae == null)
            return;

        float distance = Vector2.Distance(transform.position, player.position);
        bool show = distance <= activationDistance;

        if (literae.activeSelf != show)
            literae.SetActive(show);
    }
}
