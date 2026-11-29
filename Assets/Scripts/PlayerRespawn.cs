using UnityEngine;

public class PlayerRespawn : MonoBehaviour
{
    private Vector3 checkpoint;
    private Rigidbody2D body;

    private void Awake()
    {
        checkpoint = transform.position;
        body = GetComponent<Rigidbody2D>();
    }

    public void SetCheckpoint(Vector3 position) => checkpoint = position;

    public void Respawn()
    {
        transform.position = checkpoint;

        // Обов'язково: інакше персонаж з'явиться на точці з накопиченою
        // швидкістю падіння й одразу полетить униз
        if (body != null)
            body.linearVelocity = Vector2.zero;
    }
}
