using System;
using Bastion.Gameplay.Levels;
using UnityEngine;

namespace Bastion.Editor.Battle
{
    public static class BattleCameraFraming
    {
        public const float SafeViewportMinX = 0.225f;
        public const float SafeViewportMaxX = 0.775f;
        public const float SafeViewportMinY = 0.155f;
        public const float SafeViewportMaxY = 0.89f;

        public const float SafeViewportCenterX = (SafeViewportMinX + SafeViewportMaxX) * 0.5f;
        public const float SafeViewportCenterY = (SafeViewportMinY + SafeViewportMaxY) * 0.5f;

        public const float FramingAspect = 16f / 9f;

        public sealed class FramingResult
        {
            public FramingResult(bool success, Vector3 cameraPosition, string diagnostic)
            {
                Success = success;
                CameraPosition = cameraPosition;
                Diagnostic = diagnostic;
            }

            public bool Success { get; }
            public Vector3 CameraPosition { get; }
            public string Diagnostic { get; }
        }

        public static FramingResult Fit(Camera camera, BattleGridGeometry grid, float groundPlaneY = 0f)
        {
            if (camera == null) throw new ArgumentNullException(nameof(camera));
            if (grid == null) throw new ArgumentNullException(nameof(grid));

            const float padding = BattleGridGeometry.CellSize * 0.5f;
            float halfWidth = grid.Width * BattleGridGeometry.CellSize * 0.5f + padding;
            float halfHeight = grid.Height * BattleGridGeometry.CellSize * 0.5f + padding;
            var center = new Vector3(
                (grid.Minimum.X + grid.Maximum.X) * 0.5f,
                groundPlaneY,
                (grid.Minimum.Y + grid.Maximum.Y) * 0.5f);
            Vector3[] corners =
            {
                center + new Vector3(-halfWidth, 0f, -halfHeight),
                center + new Vector3(halfWidth, 0f, -halfHeight),
                center + new Vector3(halfWidth, 0f, halfHeight),
                center + new Vector3(-halfWidth, 0f, halfHeight)
            };

            Vector3 centerRayDirection;
            if (camera.orthographic)
            {
                centerRayDirection = camera.transform.forward;
            }
            else
            {
                centerRayDirection = PerspectiveRayDirection(camera, SafeViewportCenterX, SafeViewportCenterY);
            }

            if (centerRayDirection.y >= -1e-6f)
            {
                return new FramingResult(false, camera.transform.position,
                    $"Camera direction cannot intersect the ground plane (map {grid.Width}x{grid.Height}).");
            }

            if (camera.orthographic)
            {
                return FitOrthographic(camera, center, corners, grid);
            }

            float distance = 4f;
            for (int iteration = 0; iteration < 400 && distance < 20000f; iteration++)
            {
                Vector3 candidate = center - centerRayDirection * distance;
                if (AllCornersInside(camera, candidate, corners) &&
                    ProjectsToSafeCenter(camera, candidate, center))
                {
                    return new FramingResult(true, candidate, string.Empty);
                }

                distance *= 1.05f;
            }

            return new FramingResult(false, camera.transform.position,
                $"No finite distance fits map {grid.Width}x{grid.Height} inside the safe viewport.");
        }

        private static FramingResult FitOrthographic(
            Camera camera, Vector3 center, Vector3[] corners, BattleGridGeometry grid)
        {
            Vector3 forward = camera.transform.forward;
            float t = (camera.transform.position.y - center.y) / -forward.y;
            Vector3 candidate = camera.transform.position + forward * t;
            if (!AllCornersInside(camera, candidate, corners))
            {
                return new FramingResult(false, camera.transform.position,
                    $"Map {grid.Width}x{grid.Height} does not fit inside the safe viewport at the authored orthographic size.");
            }

            return new FramingResult(true, candidate, string.Empty);
        }

        private static Vector3 PerspectiveRayDirection(Camera camera, float viewportX, float viewportY)
        {
            float halfHeightTan = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidthTan = halfHeightTan * camera.aspect;
            var local = new Vector3(
                (viewportX * 2f - 1f) * halfWidthTan,
                (viewportY * 2f - 1f) * halfHeightTan,
                1f);
            return camera.transform.TransformDirection(local.normalized);
        }

        private static bool AllCornersInside(Camera camera, Vector3 candidatePosition, Vector3[] corners)
        {
            for (int index = 0; index < corners.Length; index++)
            {
                Vector3 viewport = ProjectToViewport(camera, candidatePosition, corners[index]);
                if (viewport.z <= 0f ||
                    viewport.x < SafeViewportMinX - 1e-4f ||
                    viewport.x > SafeViewportMaxX + 1e-4f ||
                    viewport.y < SafeViewportMinY - 1e-4f ||
                    viewport.y > SafeViewportMaxY + 1e-4f)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool ProjectsToSafeCenter(Camera camera, Vector3 candidatePosition, Vector3 center)
        {
            Vector3 viewport = ProjectToViewport(camera, candidatePosition, center);
            return Mathf.Abs(viewport.x - SafeViewportCenterX) < 1e-3f &&
                Mathf.Abs(viewport.y - SafeViewportCenterY) < 1e-3f;
        }

        private static Vector3 ProjectToViewport(Camera camera, Vector3 cameraPosition, Vector3 worldPoint)
        {
            Vector3 local = Quaternion.Inverse(camera.transform.rotation) *
                (worldPoint - cameraPosition);
            if (camera.orthographic)
            {
                float halfHeight = camera.orthographicSize;
                float halfWidth = halfHeight * camera.aspect;
                return new Vector3(
                    (local.x / halfWidth) * 0.5f + 0.5f,
                    (local.y / halfHeight) * 0.5f + 0.5f,
                    local.z);
            }

            if (local.z <= 0f)
                return new Vector3(0f, 0f, -1f);

            float halfHeightTan = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidthTan = halfHeightTan * camera.aspect;
            return new Vector3(
                (local.x / local.z) / (2f * halfWidthTan) + 0.5f,
                (local.y / local.z) / (2f * halfHeightTan) + 0.5f,
                local.z);
        }
    }
}
