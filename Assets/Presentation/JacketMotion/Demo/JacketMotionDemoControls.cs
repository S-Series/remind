using UnityEngine;
using REmind.Presentation.JacketMotion;

namespace REmind.Presentation.JacketMotion.Demo
{
    public sealed class JacketMotionDemoControls : MonoBehaviour
    {
        public JacketMotionDirector director;
        public JacketMotionPreset storyboard;
        public JacketMotionPreset ambient;
        public JacketMotionPreset easedDeformed;
        public Texture2D sampleA;
        public Texture2D sampleB;
        private bool alternate;
        private int presetIndex;
        private bool focused;
        private Sprite runtimeSprite;

        private void Start()
        {
            director.SetJacketTexture(sampleA);
            if (easedDeformed) SelectPreset(2);
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(15, 15, 390, 245), GUI.skin.box);
            GUILayout.Label("Song Jacket Motion");
            GUILayout.Label("Space: pause/resume   R: restart   J: jacket   P: preset   F: focus");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Play")) director.Play();
            if (GUILayout.Button("Pause")) director.Pause();
            if (GUILayout.Button("Resume")) director.Resume();
            if (GUILayout.Button("Stop")) director.Stop();
            if (GUILayout.Button("Restart")) director.Restart();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Jacket Texture")) SwapTexture();
            if (GUILayout.Button("Jacket Sprite")) SwapSprite();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Linear 2 s")) SelectPreset(0);
            if (GUILayout.Button("Ambient 8 s")) SelectPreset(1);
            if (easedDeformed && GUILayout.Button("Teardrop 1 s + Wait 3 s")) SelectPreset(2);
            GUILayout.EndHorizontal();
            bool nextFocus = GUILayout.Toggle(focused, "Focus");
            if (nextFocus != focused) { focused = nextFocus; director.SetFocused(focused); }
            JacketMotionPreset selectedPreset = presetIndex == 2 ? easedDeformed : presetIndex == 1 ? ambient : storyboard;
            float duration = selectedPreset.loopDurationSeconds + selectedPreset.repeatDelaySeconds;
            float phaseTime = Mathf.Repeat((float)director.TimeSeconds, duration);
            float selected = GUILayout.HorizontalSlider(phaseTime, 0, duration);
            if (Mathf.Abs(selected - phaseTime) > .001f) { director.Pause(); director.SetTime(selected); }
            GUILayout.Label("Slider pauses and evaluates absolute time, including the ribbon.");
            GUILayout.EndArea();
            var e = Event.current;
            if (e.type != EventType.KeyDown) return;
            switch (e.keyCode)
            {
                case KeyCode.Space: if (director.State == JacketMotionState.Paused) director.Resume(); else director.Pause(); break;
                case KeyCode.R: director.Restart(); break;
                case KeyCode.J: SwapTexture(); break;
                case KeyCode.P: SwapPreset(); break;
                case KeyCode.F: focused = !focused; director.SetFocused(focused); break;
                default: return;
            }
            e.Use();
        }

        private void SwapTexture()
        {
            alternate = !alternate;
            director.SetJacketTexture(alternate ? sampleB : sampleA);
        }

        private void SwapSprite()
        {
            if (runtimeSprite) Destroy(runtimeSprite);
            alternate = !alternate;
            var texture = alternate ? sampleB : sampleA;
            runtimeSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
            director.SetJacket(runtimeSprite);
        }

        private void SwapPreset()
        {
            SelectPreset((presetIndex + 1) % (easedDeformed ? 3 : 2));
        }

        private void SelectPreset(int index)
        {
            presetIndex = index;
            director.ApplyPreset(index == 2 ? easedDeformed : index == 1 ? ambient : storyboard);
            director.Play();
        }

        private void OnDestroy() { if (runtimeSprite) Destroy(runtimeSprite); }
    }
}
