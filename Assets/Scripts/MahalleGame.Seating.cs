using UnityEngine;

public sealed partial class MahalleGame
{
    private NeighborhoodWorld.BenchSeat seated;

    private NeighborhoodWorld.BenchSeat FindPlayerBench()
    {
        Vector3 facing = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized;
        return NeighborhoodWorld.FindBench(player.transform.position, facing, 2.15f);
    }

    private bool InteractWithBench()
    {
        if (seated != null)
        {
            StandFromBench();
            return true;
        }
        var seat = FindPlayerBench();
        if (seat == null)
            return false;

        player.enabled = false;
        if (!TryStandingPosition(seat.Approach, out var feet) || !seat.Take(this))
        {
            player.enabled = true;
            ShowNotice("Bankın önü dolu. Biraz yanaş veya boşalan yeri bekle.");
            return true;
        }

        seated = seat;
        player.transform.position = feet;
        lookYaw = Quaternion.LookRotation(seat.Facing).eulerAngles.y;
        lookPitch = 0f;
        ApplyLookDelta(Vector2.zero);
        planarVelocity = Vector3.zero;
        walkBlend = 0f;
        PositionCamera(false);
        return true;
    }

    private void StandFromBench()
    {
        if (seated != null)
            PlacePlayer(player.transform.position);
    }

    private void ReleasePlayerBench()
    {
        if (seated == null)
            return;
        seated.Release(this);
        seated = null;
    }
}
