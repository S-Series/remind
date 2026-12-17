using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace REmind.Gameplay
{
    /// <summary>Names the song a <see cref="SongScript"/> class belongs to.</summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class SongScriptAttribute : Attribute
    {
        public string MusicId { get; }
        public SongScriptAttribute(string musicId) { MusicId = musicId; }
    }

    /// <summary>
    /// What a song script can see of the play it runs in. The game refreshes
    /// the values just before each call into the script.
    /// </summary>
    public sealed class SongPlay
    {
        public string MusicId { get; set; }
        public string DifficultyId { get; set; }
        /// <summary>Song this play ran on from without a result screen; null for a normal start.</summary>
        public string EnteredFromMusicId { get; set; }
        public HealthGaugeType GaugeType { get; set; }
        public double Health { get; set; }
        public double MaxHealth { get; set; }
        public double Score { get; set; }
        public int Combo { get; set; }
        /// <summary>
        /// This song's own background, VFX or HUD: the Presentation Prefab of
        /// its SongData, created hidden. The script shows and hides it. Null
        /// when the song has none.
        /// </summary>
        public GameObject Presentation { get; set; }

        public double HealthPercent =>
            MaxHealth > 0d ? Health / MaxHealth * 100d : 0d;
    }

    /// <summary>
    /// One song's own rules, conditions and presentation, written as code.
    /// Put a subclass beside the song's charts
    /// (Assets/Data/Music/&lt;musicId&gt;/) and mark it with
    /// <see cref="SongScriptAttribute"/>. Override only what the song needs.
    /// A new object is made for every start, so fields hold the state of one
    /// attempt and a restart begins clean. Numbers live in the code; prefabs
    /// come from the song's SongData.
    /// </summary>
    [RequireDerived]
    public abstract class SongScript
    {
        /// <summary>
        /// Song this one can run on into, on the same difficulty and with no
        /// result screen between them; null for none. That song stays closed
        /// to direct play until it has been played to its end this way.
        /// Must not depend on the state of a play.
        /// </summary>
        public virtual string NextMusicId => null;

        /// <summary>
        /// When the chart hands over in the middle of the song: how long this
        /// song keeps sounding and fades out under the next one. 0 cuts it.
        /// </summary>
        public virtual float NextFadeOutSeconds => 0f;

        /// <summary>
        /// True when this song is played without the equipped character: no
        /// character ability, and the game's default gauge in place of the
        /// character's. Must not depend on the state of a play.
        /// </summary>
        public virtual bool ReplacesCharacterRule => false;

        /// <summary>The play has started, from the beginning.</summary>
        public virtual void OnSongStarted(SongPlay play) { }

        /// <summary>One note got its final result. Health, score and combo may not include it yet.</summary>
        public virtual void OnJudgement(SongPlay play, JudgeResult result) { }

        /// <summary>
        /// The chart reached a "Song script event" Event Note; name is the
        /// one written on it. Also runs in Auto Play.
        /// </summary>
        public virtual void OnChartEvent(SongPlay play, string name) { }

        /// <summary>
        /// Asked at the chart's "Song takeover point", or at the end of the
        /// song when the chart has none: run on into <see cref="NextMusicId"/>?
        /// </summary>
        public virtual bool ShouldContinueIntoNext(SongPlay play) => false;

        /// <summary>The play is over: finished, failed, handed over, restarted or left.</summary>
        public virtual void OnSongEnded(SongPlay play) { }

        /// <summary>
        /// This song's own changes to judgement, health, score, combo, fail
        /// and clear for one attempt; null for none. It is applied after the
        /// character's rules, so where both change the same thing the song wins.
        /// </summary>
        public virtual PlayRuleSession CreateRuleSession() => null;
    }

    /// <summary>The song scripts compiled into the game, by music ID.</summary>
    public static class SongScripts
    {
        // Built once from the compiled classes and never changed afterwards.
        private static Dictionary<string, Type> types;
        private static Dictionary<string, string> nextBySource;
        private static HashSet<string> withoutCharacter;

        /// <summary>A new script for one attempt of the song, or null when the song has none.</summary>
        public static SongScript Create(string musicId)
        {
            Load();
            return musicId != null && types.TryGetValue(musicId, out Type type)
                ? (SongScript)Activator.CreateInstance(type) : null;
        }

        /// <summary>The song this one can run on into, or null.</summary>
        public static string NextOf(string musicId)
        {
            Load();
            return musicId != null &&
                nextBySource.TryGetValue(musicId, out string next) ? next : null;
        }

        /// <summary>True when some song runs on into this one.</summary>
        public static bool IsNextOfAnySong(string musicId)
        {
            Load();
            return nextBySource.ContainsValue(musicId);
        }

        /// <summary>True when the song is played without the equipped character.</summary>
        public static bool ReplacesCharacterRule(string musicId)
        {
            Load();
            return musicId != null && withoutCharacter.Contains(musicId);
        }

        private static void Load()
        {
            if (types != null) return;
            var found = new Dictionary<string, Type>(StringComparer.Ordinal);
            var next = new Dictionary<string, string>(StringComparer.Ordinal);
            var replacing = new HashSet<string>(StringComparer.Ordinal);
            // Song scripts are compiled into this assembly (an asmref in
            // Assets/Data/Music), so no other assembly needs searching.
            foreach (Type type in typeof(SongScript).Assembly.GetTypes())
            {
                if (type.IsAbstract || !typeof(SongScript).IsAssignableFrom(type))
                    continue;
                var mark = (SongScriptAttribute)Attribute.GetCustomAttribute(
                    type, typeof(SongScriptAttribute));
                if (mark == null || string.IsNullOrWhiteSpace(mark.MusicId))
                    throw new InvalidOperationException(type.FullName +
                        " needs [SongScript(\"musicId\")].");
                if (found.ContainsKey(mark.MusicId))
                    throw new InvalidOperationException(
                        "Two song scripts name the song '" + mark.MusicId + "'.");
                found.Add(mark.MusicId, type);
                var script = (SongScript)Activator.CreateInstance(type);
                if (script.ReplacesCharacterRule) replacing.Add(mark.MusicId);
                string target = script.NextMusicId;
                if (string.IsNullOrWhiteSpace(target)) continue;
                if (string.Equals(target, mark.MusicId, StringComparison.Ordinal))
                    throw new InvalidOperationException(type.FullName +
                        " cannot run on into its own song.");
                next.Add(mark.MusicId, target);
            }
            nextBySource = next;
            withoutCharacter = replacing;
            types = found;
        }
    }
}
