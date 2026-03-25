using DomainPoint = jeuPoint.Models.Point;

namespace jeuPoint.Services.Rules;

public sealed class ProjectileSimulationService : IProjectileSimulationService
{
    public ProjectileShotResult SimulateShot(
        long shooterPlayerId,
        GridCell origin,
        GridCell target,
        int power,
        int boardWidth,
        int boardHeight,
        IReadOnlyDictionary<GridCell, DomainPoint> activePointsByCell,
        IReadOnlySet<GridCell> protectedCells)
    {
        if (power <= 0)
        {
            return ProjectileShotResult.Miss(Array.Empty<GridCell>(), "Invalid power.");
        }

        if (target.Y != origin.Y)
        {
            return ProjectileShotResult.Miss(Array.Empty<GridCell>(), "Le canon ne peut tirer qu'en ligne droite.");
        }

        var maxReach = Math.Max(1, boardWidth);
        var computedReach = (int)Math.Ceiling((power / 9.0) * maxReach);
        var reach = Math.Clamp(computedReach, 1, maxReach);

        var trajectory = BuildStraightTrajectory(origin, shooterPlayerId, reach, boardWidth, boardHeight);
        if (trajectory.Count == 0)
        {
            return ProjectileShotResult.Miss(trajectory, "Miss");
        }

        var targetDistance = GetHorizontalDistanceFromCannon(shooterPlayerId, target.X, boardWidth);
        if (targetDistance > reach)
        {
            return ProjectileShotResult.Miss(trajectory, "Puissance insuffisante pour atteindre la cible.");
        }

        if (!activePointsByCell.TryGetValue(target, out var targetPoint) || targetPoint.IsDestroyed)
        {
            return ProjectileShotResult.Miss(trajectory, "Miss");
        }

        if (targetPoint.PlayerId == shooterPlayerId)
        {
            return ProjectileShotResult.Miss(trajectory, "Miss");
        }

        if (protectedCells.Contains(target))
        {
            return ProjectileShotResult.Miss(trajectory, "Miss");
        }

        return ProjectileShotResult.HitTarget(targetPoint, target, trajectory);
    }

    private static int GetHorizontalDistanceFromCannon(long shooterPlayerId, int targetX, int boardWidth)
    {
        if (shooterPlayerId == 1)
        {
            return targetX + 1;
        }

        return boardWidth - targetX;
    }

    private static List<GridCell> BuildStraightTrajectory(GridCell origin, long shooterPlayerId, int reach, int boardWidth, int boardHeight)
    {
        if (reach <= 0)
        {
            return new List<GridCell>();
        }

        if (origin.Y < 0 || origin.Y >= boardHeight)
        {
            return new List<GridCell>();
        }

        var direction = shooterPlayerId == 1 ? 1 : -1;
        var trajectory = new List<GridCell>(reach);
        for (var step = 1; step <= reach; step++)
        {
            var x = origin.X + (direction * step);

            if (x < 0 || x >= boardWidth)
            {
                continue;
            }

            trajectory.Add(new GridCell(x, origin.Y));
        }

        return trajectory;
    }
}
