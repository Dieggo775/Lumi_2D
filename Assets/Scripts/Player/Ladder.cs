using UnityEngine;

/// <summary>
/// Marca um objeto como escada/parede escalável.
/// Coloque num objeto com um Collider2D marcado como "Is Trigger".
/// O PlayerController detecta este componente e libera a escalada.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Ladder : MonoBehaviour
{
    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }
}
