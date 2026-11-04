using UnityEditor;
using UnityEngine;

namespace REmind.Presentation.JacketMotion.Editor
{
    public static class JacketMotionPlacementGizmos
    {
        [DrawGizmo(GizmoType.Selected)]
        private static void DrawDirector(JacketMotionDirector director, GizmoType gizmoType)
        {
            if (Application.isPlaying || !director.preset || director.preset.orbitTracks == null || director.rig?.tracks == null) return;
            int count = Mathf.Min(32, Mathf.Min(director.preset.orbitTracks.Length, director.rig.tracks.Length));
            for (int index = 0; index < count; index++)
                DrawTrack(director.rig.tracks[index], director.preset.orbitTracks[index], director.preset.loopDurationSeconds);
        }

        [DrawGizmo(GizmoType.Selected)]
        private static void DrawSelectedTrack(OrbitTrackPresenter presenter, GizmoType gizmoType)
        {
            if (Application.isPlaying) return;
            JacketMotionDirector director = presenter.GetComponentInParent<JacketMotionDirector>(true);
            if (!director || !director.preset || director.preset.orbitTracks == null || director.rig?.tracks == null) return;
            int count = Mathf.Min(32, Mathf.Min(director.preset.orbitTracks.Length, director.rig.tracks.Length));
            for (int index = 0; index < count; index++)
            {
                if (director.rig.tracks[index] != presenter) continue;
                DrawTrack(presenter, director.preset.orbitTracks[index], director.preset.loopDurationSeconds);
                return;
            }
        }

        private static void DrawTrack(OrbitTrackPresenter presenter, OrbitTrackSettings track, double duration)
        {
            if (!presenter || !track.enabled || !EllipseOrbitEvaluator.IsValid(track, 0d, duration)) return;
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Color previousColor = Gizmos.color;
            try
            {
                // Runtime geometry is relative to the placed track, not the shared OrbitRoot.
                Gizmos.matrix = presenter.transform.localToWorldMatrix;
                Gizmos.color = track.guideLineColor;
                OrbitTrackSettings shape = track;
                shape.revolutionsPerLoop = 1;
                Vector3 start = EllipseOrbitEvaluator.EvaluatePhase(shape, 0d).Position;
                Vector3 previous = start;
                for (int segment = 1; segment <= 64; segment++)
                {
                    Vector3 point = EllipseOrbitEvaluator.EvaluatePhase(shape, segment / 64d).Position;
                    Gizmos.DrawLine(previous, point);
                    previous = point;
                }
                Gizmos.DrawWireSphere(start, Mathf.Max(0.05f, track.cometHeadSize * 0.5f));
                Handles.Label(presenter.transform.TransformPoint(start), "Start");
            }
            finally
            {
                Gizmos.matrix = previousMatrix;
                Gizmos.color = previousColor;
            }
        }
    }
}
