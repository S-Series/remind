using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace REmind.Gameplay.Tests
{
    public sealed class SongScriptGateTests
    {
        // Passes "red-done" while at most two red notes are missed, then turns on the "anomaly" notes.
        private sealed class RedNotes : SongScript
        {
            public readonly List<string> Went = new List<string>();

            public override bool Check(SongPlay play, string key)
            {
                if (key == "broken") throw new InvalidOperationException("broken check");
                return key == "red-done" && play.Notes("red").Missed <= 2;
            }

            public override void Go(SongPlay play, string key)
            {
                Went.Add(key);
                play.ShowNotes("anomaly");
            }
        }

        private static SongPlay Play(int missedRed, List<string> switched) => new SongPlay
        {
            NoteCounts = group => group == "red"
                ? new ExtraNoteCount(5, 5 - missedRed, missedRed) : default,
            NoteSwitch = (group, shown) => switched.Add(group + (shown ? ":on" : ":off"))
        };

        [Test]
        public void GoRunsOnlyForAKeyWhoseCheckPassed()
        {
            var script = new RedNotes();
            var gate = new SongScriptGate();
            var switched = new List<string>();

            Assert.That(gate.Go(script, Play(0, switched), "red-done"), Is.False,
                "Never checked.");
            gate.Check(script, Play(3, switched), "red-done");
            Assert.That(gate.Go(script, Play(3, switched), "red-done"), Is.False,
                "Checked and failed.");
            Assert.That(script.Went, Is.Empty);

            gate.Check(script, Play(2, switched), "red-done");
            Assert.That(gate.Go(script, Play(2, switched), "red-done"), Is.True);
            Assert.That(gate.Go(script, Play(2, switched), "other"), Is.False);

            Assert.That(script.Went, Is.EqualTo(new[] { "red-done" }));
            Assert.That(switched, Is.EqualTo(new[] { "anomaly:on" }));
        }

        [Test]
        public void OneCheckGatesEveryStepNamedUnderItsKey()
        {
            var script = new RedNotes();
            var gate = new SongScriptGate();
            SongPlay play = Play(0, new List<string>());

            Assert.That(gate.Go(script, play, "red-done/first"), Is.False);
            gate.Check(script, play, "red-done");
            Assert.That(gate.Go(script, play, "red-done/first"), Is.True);
            Assert.That(gate.Go(script, play, "red-done"), Is.True);
            Assert.That(gate.Go(script, play, "other/first"), Is.False);
            Assert.That(script.Went, Is.EqualTo(new[] { "red-done/first", "red-done" }),
                "The script is told the whole name, step included.");
        }

        // Runs on into "b" after "x" then "y" were played, otherwise into "a".
        private sealed class TwoWays : SongScript
        {
            public override IReadOnlyList<string> NextMusicIds => new[] { "a", "b" };
            public override bool Check(SongPlay play, string key) => true;
            public override void Go(SongPlay play, string key) =>
                play.GoToSong(play.PlayedJustBefore("x", "y") ? "b" : "a");
        }

        [Test]
        public void AScriptPicksItsNextSongFromTheSongsPlayedJustBefore()
        {
            var asked = new List<string>();
            var play = new SongPlay { SongRequest = (music, _, __) => asked.Add(music) };
            var script = new TwoWays();

            script.Go(play, "end");
            play.RecentSongs = new[] { "x", "y", "z" };
            script.Go(play, "end");
            play.RecentSongs = new[] { "q", "x", "y" };
            script.Go(play, "end");

            Assert.That(asked, Is.EqualTo(new[] { "a", "a", "b" }));
            Assert.That(play.PlayedJustBefore(), Is.True);
            Assert.That(play.PlayedJustBefore("q", "x", "y", "z"), Is.False);
            Assert.That(new LamentRainLike().NextMusicIds, Is.EqualTo(new[] { "designant" }));
        }

        private sealed class LamentRainLike : SongScript
        {
            public override string NextMusicId => "designant";
        }

        [Test]
        public void ALaterCheckReplacesTheAnswerAndClearForgetsAll()
        {
            var script = new RedNotes();
            var gate = new SongScriptGate();
            var switched = new List<string>();

            gate.Check(script, Play(0, switched), "red-done");
            gate.Check(script, Play(5, switched), "red-done");
            Assert.That(gate.Go(script, Play(5, switched), "red-done"), Is.False);

            gate.Check(script, Play(0, switched), "red-done");
            gate.Clear();
            Assert.That(gate.Go(script, Play(0, switched), "red-done"), Is.False);
        }

        [Test]
        public void ACheckThatThrowsCountsAsNotPassed()
        {
            var script = new RedNotes();
            var gate = new SongScriptGate();
            var switched = new List<string>();

            Assert.Throws<InvalidOperationException>(
                () => gate.Check(script, Play(0, switched), "broken"));
            Assert.That(gate.Go(script, Play(0, switched), "broken"), Is.False);
        }

        [Test]
        public void APlayWithoutAGameBehindItReadsZeroAndIgnoresSwitches()
        {
            var play = new SongPlay();

            Assert.That(play.Notes("red").Total, Is.Zero);
            Assert.DoesNotThrow(() => play.ShowNotes("red"));
            Assert.DoesNotThrow(() => play.HideNotes("red"));
        }

        [Test]
        public void AScriptThatOverridesNeitherPassesNothing()
        {
            var gate = new SongScriptGate();
            var script = new Plain();

            gate.Check(script, new SongPlay(), "anything");

            Assert.That(gate.Go(script, new SongPlay(), "anything"), Is.False);
        }

        private sealed class Plain : SongScript { }
    }
}
