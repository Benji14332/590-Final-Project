using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// finished runs, kept in a small json file on the headset so they survive closing the app
public static class Leaderboard
{
    [Serializable]
    public sealed class Run
    {
        public int run;
        public int ms;
        public int score;
        public string utc;
        public string initials;
    }

    [Serializable]
    private sealed class Data
    {
        public int version = 1;
        public int nextRun = 1;
        public List<Run> runs = new List<Run>();
    }

    private const int MaxStored = 200;

    // tests point this at another file so they never touch the real list
    public static string FileName = "leaderboard.json";

    private static Data data;
    private static string loadedPath;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        data = null;
        loadedPath = null;
    }

    private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    public static int Count => Load().runs.Count;
    public static int NextRunNumber => Load().nextRun;

    // the one place that decides who is ahead: higher score first, then the faster time, then the earlier run
    public static int Compare(Run a, Run b)
    {
        if (a.score != b.score)
            return b.score.CompareTo(a.score);
        if (a.ms != b.ms)
            return a.ms.CompareTo(b.ms);
        return a.run.CompareTo(b.run);
    }

    // best run first
    public static List<Run> Ranked()
    {
        var list = new List<Run>(Load().runs);
        list.Sort(Compare);
        return list;
    }

    // saves right away, the headset can close the app without any warning
    public static Run Add(double seconds, int score)
    {
        var d = Load();
        var run = new Run
        {
            run = d.nextRun,
            ms = (int)Math.Round(Math.Max(0d, seconds) * 1000d),
            score = score,
            utc = DateTime.UtcNow.ToString("o"),
        };
        d.nextRun++;
        d.runs.Add(run);

        // keep the file small by dropping the worst runs
        if (d.runs.Count > MaxStored)
        {
            d.runs.Sort(Compare);
            d.runs.RemoveRange(MaxStored, d.runs.Count - MaxStored);
        }

        Save();
        return run;
    }

    // one based place of a run in the ranking, also works for a run that was not stored
    public static int RankOf(Run run)
    {
        int rank = 1;
        foreach (var other in Load().runs)
            if (other != run && Compare(other, run) < 0)
                rank++;
        return rank;
    }

    // Attach a name to the already saved run without adding a second score.
    public static void SetInitials(Run run, string initials)
    {
        if (run == null || initials == null || initials.Length != 3)
            throw new ArgumentException("Enter exactly three letters.", nameof(initials));
        initials = initials.ToUpperInvariant();
        foreach (char letter in initials)
            if (letter < 'A' || letter > 'Z')
                throw new ArgumentException("Initials must contain only A-Z.", nameof(initials));

        Load();
        run.initials = initials;
        Save();
    }

    public static string FormatTime(int ms)
    {
        int seconds = ms / 1000;
        return $"{seconds / 60:00}:{seconds % 60:00}";
    }

    public static string FormatScore(int score) => score > 0 ? "+" + score : score.ToString();

    private static Data Load()
    {
        string path = FilePath;
        if (data != null && loadedPath == path)
            return data;

        loadedPath = path;
        data = Read(path) ?? Read(path + ".tmp");
        if (data == null)
        {
            // keep a broken file for a look later instead of writing over it
            try
            {
                if (File.Exists(path))
                    File.Copy(path, path + ".bad", true);
            }
            catch (Exception e)
            {
                Debug.LogWarning("leaderboard: could not set the broken file aside: " + e.Message);
            }

            data = new Data();
        }

        if (data.runs == null)
            data.runs = new List<Run>();
        data.runs.RemoveAll(r => r == null);
        foreach (var r in data.runs)
            data.nextRun = Math.Max(data.nextRun, r.run + 1);
        if (data.nextRun < 1)
            data.nextRun = 1;
        return data;
    }

    private static Data Read(string path)
    {
        try
        {
            if (!File.Exists(path))
                return null;
            string json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json))
                return null;
            var read = JsonUtility.FromJson<Data>(json);
            return read != null && read.runs != null ? read : null;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"leaderboard: could not read {path}: {e.Message}");
            return null;
        }
    }

    // written to a second file first, so a crash in the middle never leaves only a half written list
    private static void Save()
    {
        try
        {
            string path = FilePath;
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));
            File.Copy(temp, path, true);
            File.Delete(temp);
        }
        catch (Exception e)
        {
            // the board still shows this session from memory
            Debug.LogWarning("leaderboard: could not save: " + e.Message);
        }
    }
}
