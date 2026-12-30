using UnityEngine;

public partial class GuestPlayerManager
{

    private void CollectObjectsForPlayer(
        GuestPlayer player)
    {
        if (
            player == null ||
            player.CurrentGrid == null
        )
        {
            return;
        }

        Vector3 position =
            new Vector3(
                player.CurrentGrid.Position.x +
                    player.CursorOffset.x,

                player.CurrentGrid.Position.y +
                    player.CursorOffset.y,

                0f
            );

        QueryTriggerInteraction triggerMode =
            includeTriggerColliders
                ? QueryTriggerInteraction.Collide
                : QueryTriggerInteraction.Ignore;

        int count =
            Physics.OverlapSphereNonAlloc(
                position,
                collectRadius,
                collectColliderBuffer,
                Physics.AllLayers,
                triggerMode
            );

        for (
            int i = 0;
            i < count;
            i++
        )
        {
            Collider collider =
                collectColliderBuffer[i];

            if (collider == null)
                continue;

            Sun sun =
                collider.GetComponentInParent<Sun>();

            if (sun != null)
            {
                if (sun.CanGet)
                    sun.CollectSun();

                continue;
            }

            Allcoin coin =
                collider.GetComponentInParent<Allcoin>();

            if (coin != null)
                coin.OnMouseDown();
        }

        for (
            int i = 0;
            i < count;
            i++
        )
        {
            collectColliderBuffer[i] =
                null;
        }
    }
}
