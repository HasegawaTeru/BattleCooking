using UnityEngine;

internal struct EnemyActivation
{
    private const double PlayerSearchInterval = 0.5;

    private bool hasActivated;
    private double nextPlayerSearch;

    public bool Check(ref Rigidbody2D player, Vector2 enemyPosition, float activationDistance)
    {
        if (player == null && Time.fixedTimeAsDouble >= nextPlayerSearch)
        {
            nextPlayerSearch = Time.fixedTimeAsDouble + PlayerSearchInterval;
            PlayerMove playerMove = Object.FindAnyObjectByType<PlayerMove>();
            if (playerMove != null)
            {
                player = playerMove.GetComponent<Rigidbody2D>();
            }
        }

        if (!hasActivated && player != null)
        {
            Vector2 offset = player.position - enemyPosition;
            hasActivated = offset.sqrMagnitude <= activationDistance * activationDistance;
        }

        return hasActivated;
    }
}
