using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class LeaderboardChecks
{
    [MenuItem("Tools/Checks/Initials Leaderboard")]
    public static void Run()
    {
        string originalFile = Leaderboard.FileName;
        string testFile = Path.Combine(Application.temporaryCachePath, "initials-check-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            Leaderboard.FileName = testFile;
            // A pre-initials save must remain readable and retain its run number.
            File.WriteAllText(testFile, "{\"version\":1,\"nextRun\":2,\"runs\":[{\"run\":1,\"ms\":60000,\"score\":10}]}");
            Require(Leaderboard.Count == 1 && Leaderboard.NextRunNumber == 2, "Legacy save failed to load.");
            Require(string.IsNullOrEmpty(Leaderboard.Ranked()[0].initials), "Legacy name fallback changed.");
            var run = Leaderboard.Add(30, 20);
            Leaderboard.SetInitials(run, "abc");
            typeof(Leaderboard).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            run = Leaderboard.Ranked()[0];
            Require(run.initials == "ABC" && run.ms == 30000 && run.score == 20, "Named run did not survive reload.");
            Require(Leaderboard.Count == 2 && Leaderboard.NextRunNumber == 3, "Naming duplicated a run.");
            bool rejected = false;
            try { Leaderboard.SetInitials(run, "A1!"); }
            catch (ArgumentException) { rejected = true; }
            Require(rejected && run.initials == "ABC", "Invalid initials were accepted.");

            Debug.Log("Initials leaderboard checks passed: legacy saves, persistence, validation, and no duplicate scores.");
        }
        finally
        {
            Leaderboard.FileName = originalFile;
            typeof(Leaderboard).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            if (File.Exists(testFile)) File.Delete(testFile);
            if (File.Exists(testFile + ".tmp")) File.Delete(testFile + ".tmp");
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

