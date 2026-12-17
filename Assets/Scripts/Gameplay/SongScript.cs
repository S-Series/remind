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

    /// <summary>How a play gets from one song into the next (<see cref="SongPlay.GoToSong"/>).</summary>
    public enum SongTransition
    {
        /// <summary>The next song starts at once.</summary>
        Immediate = 0,
        /// <summary>The game's transition screen is shown first, then the next song starts.</summary>
        Screen = 1,
        /// <summary>
        /// This song ends as usual and its result screen is shown; whichever
        /// button the player then presses starts the next song. Always
        /// happens at the end of the song.
        /// </summary>
        AfterResult = 2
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
        /// Songs played to the end before this one since the game was
        /// started, oldest first. Auto Play and course stages are left out.
        /// </summary>
        public IReadOnlyList<string> RecentSongs { get; set; } = Array.Empty<string>();

        /// <summary>
        /// True when the songs played just before this one were exactly
        /// these, in this order: the last name is the song played right before.
        /// </summary>
        public bool PlayedJustBefore(params string[] musicIds)
        {
            if (musicIds == null || musicIds.Length > RecentSongs.Count) return false;
            int offset = RecentSongs.Count - musicIds.Length;
            for (int i = 0; i < musicIds.Length; i++)
                if (!string.Equals(RecentSongs[offset + i], musicIds[i], StringComparison.Ordinal))
                    return false;
            return true;
        }
        /// <summary>
        /// This song's own background, VFX or HUD: the Presentation Prefab of
        /// its SongData, created hidden. The script shows and hides it. Null
        /// when the song has none.
        /// </summary>
        public GameObject Presentation { get; set; }

        /// <summary>
        /// A component of this song's Presentation Prefab, such as its
        /// ScreenShatter, or null when there is none. Inactive parts count.
        /// </summary>
        public T Find<T>() where T : Component =>
            Presentation ? Presentation.GetComponentInChildren<T>(true) : null;
        /// <summary>Set by the game: reads an extra note group's count.</summary>
        public Func<string, ExtraNoteCount> NoteCounts { get; set; }
        /// <summary>Set by the game: shows (true) or hides (false) an extra note group.</summary>
        public Action<string, bool> NoteSwitch { get; set; }
        /// <summary>Set by the game: asks for a handover to a song; true means at the end of this song.</summary>
        public Action<string, SongTransition, bool> SongRequest { get; set; }

        public double HealthPercent =>
            MaxHealth > 0d ? Health / MaxHealth * 100d : 0d;

        /// <summary>
        /// How the chart's extra note group has gone so far: notes in it,
        /// notes finished without a Miss, and notes missed. All zero when the
        /// chart has no such group.
        /// </summary>
        public ExtraNoteCount Notes(string group) =>
            NoteCounts != null ? NoteCounts(group) : default;

        /// <summary>
        /// Brings an extra note group into play from now on. A note that has
        /// already started is skipped, so call this before the group's first note.
        /// </summary>
        public void ShowNotes(string group) => NoteSwitch?.Invoke(group, true);

        /// <summary>
        /// Runs on into another song on the same difficulty, with no result
        /// screen between them. Called from <see cref="SongScript.Go"/> it
        /// happens right there, at the chart's go point; with atSongEnd, or
        /// called from anywhere else, it happens when this song has been
        /// played to its end. The song must be this script's
        /// <see cref="SongScript.NextMusicId"/> or one of its
        /// <see cref="SongScript.NextMusicIds"/>. Nothing happens in Auto
        /// Play or when that song's difficulty is already open. The
        /// transition says whether the next song starts at once or after
        /// the game's transition screen.
        /// </summary>
        public void GoToSong(string musicId,
            SongTransition transition = SongTransition.Immediate, bool atSongEnd = false) =>
            SongRequest?.Invoke(musicId, transition, atSongEnd);

        /// <summary>Takes an extra note group out of play: its notes vanish and cannot be missed.</summary>
        public void HideNotes(string group) => NoteSwitch?.Invoke(group, false);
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
        /// Song this one can run on into (<see cref="SongPlay.GoToSong"/>),
        /// on the same difficulty and with no result screen between them;
        /// null for none. That song stays closed to direct play until it has
        /// been played to its end this way. Must not depend on the state of a play.
        /// </summary>
        public virtual string NextMusicId => null;

        /// <summary>
        /// Every song this one can run on into, when there is more than
        /// one; the script picks among them when it calls
        /// <see cref="SongPlay.GoToSong"/>. Defaults to <see cref="NextMusicId"/>
        /// alone. Must not depend on the state of a play.
        /// </summary>
        public virtual IReadOnlyList<string> NextMusicIds =>
            NextMusicId != null ? new[] { NextMusicId } : Array.Empty<string>();

        /// <summary>
        /// When a go point hands over in the middle of the song: how long this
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
        /// The chart reached a "Song script check" Event Note: is the
        /// condition named key met right now? Only answer; change nothing
        /// here. The answer is kept until the same key is checked again.
        /// </summary>
        public virtual bool Check(SongPlay play, string key) => false;

        /// <summary>
        /// The chart reached a "Song script go" Event Note whose key passed
        /// its last check: do what follows from it. Not called when the
        /// check failed or was never reached.
        /// </summary>
        public virtual void Go(SongPlay play, string key) { }

        /// <summary>The play is over: finished, failed, handed over, restarted or left.</summary>
        public virtual void OnSongEnded(SongPlay play) { }

        /// <summary>
        /// This song's own changes to judgement, health, score, combo, fail
        /// and clear for one attempt; null for none. It is applied after the
        /// character's rules, so where both change the same thing the song wins.
        /// </summary>
        public virtual PlayRuleSession CreateRuleSession() => null;
    }

    /// <summary>
    /// Keeps deciding apart from doing for one attempt: a check stores the
    /// script's answer for its key, and a go reaches the script only when
    /// that key's last check passed.
    /// </summary>
    public sealed class SongScriptGate
    {
        private readonly HashSet<string> passed = new HashSet<string>(StringComparer.Ordinal);

        public void Clear() => passed.Clear();

        /// <summary>
        /// The key a name was checked under: a go named "key/step" belongs
        /// to the check named "key", so one check can gate several steps.
        /// </summary>
        public static string CheckKeyOf(string name)
        {
            int slash = name == null ? -1 : name.IndexOf('/');
            return slash < 0 ? name : name.Substring(0, slash);
        }

        public void Check(SongScript script, SongPlay play, string key)
        {
            // A check that throws counts as not passed.
            passed.Remove(key);
            if (script.Check(play, key)) passed.Add(key);
        }

        /// <summary>Returns true when the script's Go ran.</summary>
        public bool Go(SongScript script, SongPlay play, string key)
        {
            if (!passed.Contains(CheckKeyOf(key))) return false;
            script.Go(play, key);
            return true;
        }
    }

    /// <summary>The song scripts compiled into the game, by music ID.</summary>
    public static class SongScripts
    {
        // Built once from the compiled classes and never changed afterwards.
        private static Dictionary<string, Type> types;
        private static Dictionary<string, string[]> nextBySource;
        private static HashSet<string> withoutCharacter;

        /// <summary>A new script for one attempt of the song, or null when the song has none.</summary>
        public static SongScript Create(string musicId)
        {
            Load();
            return musicId != null && types.TryGetValue(musicId, out Type type)
                ? (SongScript)Activator.CreateInstance(type) : null;
        }

        /// <summary>The first song this one can run on into, or null.</summary>
        public static string NextOf(string musicId)
        {
            IReadOnlyList<string> all = NextSongsOf(musicId);
            return all.Count > 0 ? all[0] : null;
        }

        /// <summary>Every song this one can run on into; empty for none.</summary>
        public static IReadOnlyList<string> NextSongsOf(string musicId)
        {
            Load();
            return musicId != null &&
                nextBySource.TryGetValue(musicId, out string[] next)
                    ? next : Array.Empty<string>();
        }

        /// <summary>True when some song runs on into this one.</summary>
        public static bool IsNextOfAnySong(string musicId)
        {
            Load();
            foreach (string[] targets in nextBySource.Values)
                if (Array.IndexOf(targets, musicId) >= 0) return true;
            return false;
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
            var next = new Dictionary<string, string[]>(StringComparer.Ordinal);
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
                var targets = new List<string>();
                foreach (string target in script.NextMusicIds ?? Array.Empty<string>())
                {
                    if (string.IsNullOrWhiteSpace(target) || targets.Contains(target)) continue;
                    if (string.Equals(target, mark.MusicId, StringComparison.Ordinal))
                        throw new InvalidOperationException(type.FullName +
                            " cannot run on into its own song.");
                    targets.Add(target);
                }
                if (targets.Count > 0) next.Add(mark.MusicId, targets.ToArray());
            }
            nextBySource = next;
            withoutCharacter = replacing;
            types = found;
        }
    }
}
