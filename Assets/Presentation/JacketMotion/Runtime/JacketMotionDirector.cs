using System;
using UnityEngine;

namespace REmind.Presentation.JacketMotion
{
    [DisallowMultipleComponent]
    public sealed class JacketMotionDirector : MonoBehaviour
    {
        public JacketMotionPreset preset;
        public JacketRigReferences rig = new JacketRigReferences();
        public bool playOnEnable = true;

        private JacketMotionSnapshot snapshot;
        private OrbitTrackPresenter[] presenters = Array.Empty<OrbitTrackPresenter>();
        private bool[] owned = Array.Empty<bool>();
        private Transform baseTransform;
        private Vector3 basePosition, baseScale;
        private Quaternion baseRotation;
        private double elapsed;
        private bool focused;
        public double TimeSeconds => elapsed;
        public JacketMotionState State { get; private set; }
        public bool IsFocused => focused;
        public int TrackCount => snapshot?.Tracks.Length ?? 0;

        private void OnEnable()
        {
            ApplyPreset(preset);
            if (playOnEnable) Play();
        }
        private void OnDisable() => Stop();
        private void Update()
        {
            if (State != JacketMotionState.Playing || snapshot == null) return;
            Advance(snapshot.Unscaled ? Time.unscaledDeltaTime : Time.deltaTime);
        }

        public void ApplyPreset(JacketMotionPreset value)
        {
            RestoreBasePose();
            preset = value;
            snapshot = value ? new JacketMotionSnapshot(value) : null;
            elapsed = 0d;
            if (rig != null) EnsureTracks(0);
            if (!PrepareRig() || snapshot == null)
            {
                State = JacketMotionState.Stopped;
                HideTracks();
                if (rig?.jacketVisual) rig.jacketVisual.SetVisible(false);
                return;
            }
            EnsureTracks(snapshot.Tracks.Length);
            for (int index = 0; index < presenters.Length; index++)
            {
                OrbitTrackPresenter presenter = presenters[index];
                if (!presenter) continue;
                presenter.ClearTrail();
                if (index < snapshot.Tracks.Length)
                    presenter.Configure(snapshot.Tracks[index], snapshot.Duration, rig.viewCamera, snapshot.Ease, snapshot.Delay);
                else presenter.SetVisible(false);
            }
            if (State == JacketMotionState.Stopped)
            {
                HideTracks();
                rig.jacketVisual.SetVisible(true);
            }
            else EvaluateCurrent();
        }

        [ContextMenu("Reapply Jacket Motion Preset")]
        public void ReapplyPreset() => ApplyPreset(preset);

        private bool PrepareRig()
        {
            if (rig == null || !rig.cardMotionRoot || !rig.orbitRoot || !rig.jacketVisual ||
                rig.orbitRoot == rig.cardMotionRoot || rig.orbitRoot.IsChildOf(rig.cardMotionRoot)) return false;
            if (baseTransform != rig.cardMotionRoot)
            {
                RestoreBasePose();
                baseTransform = rig.cardMotionRoot;
                basePosition = baseTransform.localPosition; baseRotation = baseTransform.localRotation;
                baseScale = baseTransform.localScale;
            }
            rig.jacketVisual.Initialize();
            return true;
        }

        private void EnsureTracks(int count)
        {
            int supplied = rig.tracks?.Length ?? 0;
            int capacity = Math.Max(count, Math.Max(supplied, presenters.Length));
            if (capacity > presenters.Length)
            {
                Array.Resize(ref presenters, capacity);
                Array.Resize(ref owned, capacity);
            }
            for (int index = 0; index < capacity; index++)
            {
                if (presenters[index]) continue;
                if (index < supplied && rig.tracks[index]) presenters[index] = rig.tracks[index];
                else if (index < count && rig.trackTemplate)
                {
                    presenters[index] = Instantiate(rig.trackTemplate, rig.orbitRoot, false);
                    presenters[index].name = "Orbit Track " + (index + 1);
                    owned[index] = true;
                    presenters[index].gameObject.SetActive(true);
                }
            }
        }

        public void SetJacket(Sprite sprite)
        {
            if (rig?.jacketVisual) rig.jacketVisual.SetJacket(sprite);
            RefreshAfterImageChange();
        }
        public void SetJacketTexture(Texture texture)
        {
            if (rig?.jacketVisual) rig.jacketVisual.SetJacketTexture(texture);
            RefreshAfterImageChange();
        }
        private void RefreshAfterImageChange()
        {
            for (int index = 0; index < presenters.Length; index++) if (presenters[index]) presenters[index].ClearTrail();
            if (snapshot != null && State != JacketMotionState.Stopped) EvaluateCurrent();
            else
            {
                HideTracks();
                if (rig?.jacketVisual) rig.jacketVisual.SetVisible(snapshot != null);
            }
        }

        public void Play()
        {
            // Explicit API use is valid before Unity has invoked OnEnable (e.g. an editor preview).
            if (snapshot == null && preset) ApplyPreset(preset);
            if (snapshot == null || !PrepareRig()) return;
            State = JacketMotionState.Playing;
            EvaluateCurrent();
        }
        public void Pause() { if (State == JacketMotionState.Playing) State = JacketMotionState.Paused; }
        public void Resume() { if (State == JacketMotionState.Paused) Play(); }
        public void Stop()
        {
            State = JacketMotionState.Stopped; elapsed = 0d;
            RestoreBasePose(); HideTracks();
            if (rig?.jacketVisual) rig.jacketVisual.SetVisible(isActiveAndEnabled && snapshot != null);
        }
        public void Restart()
        {
            elapsed = 0d;
            for (int index = 0; index < presenters.Length; index++) if (presenters[index]) presenters[index].ClearTrail();
            Play();
        }
        public void SetFocused(bool value)
        {
            focused = value;
            if (snapshot != null && State != JacketMotionState.Stopped) EvaluateCurrent();
        }
        public void SetTime(double elapsedSeconds)
        {
            if (!MotionMath.Finite(elapsedSeconds)) return;
            elapsed = Math.Max(0d, elapsedSeconds);
            if (snapshot != null && baseTransform) EvaluateCurrent();
        }

        public void Advance(double deltaSeconds)
        {
            if (State != JacketMotionState.Playing || snapshot == null || !MotionMath.Finite(deltaSeconds) || deltaSeconds < 0d) return;
            double next = elapsed + deltaSeconds * snapshot.Speed * (focused ? snapshot.Focus.speedMultiplier : 1f);
            if (!MotionMath.Finite(next)) return;
            elapsed = next;
            EvaluateCurrent();
        }

        private void EvaluateCurrent()
        {
            if (snapshot == null || !baseTransform || !rig.jacketVisual) return;
            bool show = rig.jacketVisual.HasJacket;
            rig.jacketVisual.SetVisible(true);
            if (!show) { RestoreBasePose(); HideTracks(); return; }
            CardPose card = CardMotionEvaluator.Evaluate(snapshot.Card, basePosition, baseRotation, baseScale,
                elapsed, snapshot.Duration, focused ? snapshot.Focus.scaleMultiplier : 1f, snapshot.Ease, snapshot.Delay);
            baseTransform.localPosition = card.Position; baseTransform.localRotation = card.Rotation; baseTransform.localScale = card.Scale;
            float intensity = focused ? snapshot.Focus.intensityMultiplier : 1f;
            for (int index = 0; index < presenters.Length; index++)
            {
                if (!presenters[index]) continue;
                bool active = index < snapshot.Tracks.Length && snapshot.Tracks[index].enabled;
                presenters[index].SetVisible(active);
                if (active) presenters[index].EvaluateAt(elapsed, intensity);
            }
        }

        private void RestoreBasePose()
        {
            if (!baseTransform) return;
            baseTransform.localPosition = basePosition; baseTransform.localRotation = baseRotation; baseTransform.localScale = baseScale;
        }
        private void HideTracks()
        {
            for (int index = 0; index < presenters.Length; index++)
                if (presenters[index]) { presenters[index].SetVisible(false); presenters[index].ClearTrail(); }
        }
        private void OnDestroy()
        {
            RestoreBasePose();
            for (int index = 0; index < presenters.Length; index++)
                if (owned[index] && presenters[index]) MotionResource.Destroy(presenters[index].gameObject);
        }

    }
}
