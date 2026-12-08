using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;

// shows the leaderboard next to the start button, and after the win saves the run and puts up the end board with a restart button
public sealed class RunResults : MonoBehaviour
{
    private const string Rule = "Higher score wins. Same score: faster time.";

    private GameManager gameManager;
    private bool saved;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnFirstScene() => Ensure();

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure();

    // one per scene that has a game manager, made again after every restart
    private static void Ensure()
    {
        if (FindAnyObjectByType<GameManager>() == null || FindAnyObjectByType<RunResults>() != null)
            return;
        new GameObject("Run Results").AddComponent<RunResults>();
    }

    private void Start()
    {
        gameManager = FindAnyObjectByType<GameManager>();
        try
        {
            BuildStartBoard();
        }
        catch (System.Exception e)
        {
            // a missing board must never stop the game from starting
            Debug.LogException(e);
        }
    }

    private void Update()
    {
        if (saved || gameManager == null || !gameManager.HasWon)
            return;

        // the time is frozen at the win, so reading it one frame later gives the same value
        saved = true;
        try
        {
            var finishing = Resources.Load<AudioClip>("finishing");
            if (finishing != null)
                gameObject.AddComponent<AudioSource>().PlayOneShot(finishing);

            ShowResults();
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
        }
    }

    // on the wall beside the start button, so the next player sees what there is to beat
    private void BuildStartBoard()
    {
        var button = gameManager != null ? gameManager.StartButton : null;
        var origin = FindAnyObjectByType<XROrigin>();
        if (button == null || origin == null)
            return;

        // the wall faces the room, worked out from where the player stands and not from how the button is turned
        Vector3 toPlayer = origin.transform.position - button.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.01f)
            return;
        Vector3 normal = Mathf.Abs(toPlayer.x) > Mathf.Abs(toPlayer.z)
            ? new Vector3(Mathf.Sign(toPlayer.x), 0f, 0f)
            : new Vector3(0f, 0f, Mathf.Sign(toPlayer.z));
        Vector3 intoWall = -normal;
        Vector3 leftOfPlayer = -Vector3.Cross(Vector3.up, intoWall);

        const float width = 1f, height = 0.86f;
        float floorY = origin.transform.position.y;
        if (Physics.Raycast(button.position + normal * 0.4f, Vector3.down, out var floorHit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            floorY = floorHit.point.y;

        Vector3 center = button.position + leftOfPlayer * 0.72f;
        center.y = floorY + 1f + height * 0.5f;

        // only goes up if there really is a wall there, in case the room gets rearranged
        if (!Physics.Raycast(center + normal * 0.6f, intoWall, out var wallHit, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            Debug.LogWarning("leaderboard: no wall found beside the start button, skipping the start board");
            return;
        }

        var board = LeaderboardBoard.Create("Leaderboard - Start", wallHit.point + normal * 0.04f, Quaternion.LookRotation(intoWall), width, height);
        board.Show("LEADERBOARD", $"Next up: Run {Leaderboard.NextRunNumber}", Leaderboard.Ranked(), 5, null, Rule);
    }

    private void ShowResults()
    {
        var run = Leaderboard.Add(gameManager.ElapsedSeconds, gameManager.Score);
        Debug.Log($"run {run.run} saved: score {run.score}, time {Leaderboard.FormatTime(run.ms)}");

        var head = ScreenOverlay.PlayerCamera();
        var origin = FindAnyObjectByType<XROrigin>();
        if (head == null)
            return;

        // straight out of the door of the booth the player just used, about two steps away
        var booth = NearestBooth(head.transform.position);
        Vector3 away;
        Vector3 ground;
        if (booth != null)
        {
            away = -Flat(booth.forward);
            ground = booth.position + away * 2f;
        }
        else
        {
            away = Flat(head.transform.forward);
            ground = head.transform.position + away * 2f;
            ground.y = origin != null ? origin.transform.position.y : head.transform.position.y - 1.6f;
        }

        const float width = 1.1f, height = 1.3f;
        var rotation = Quaternion.LookRotation(away);
        var board = LeaderboardBoard.Create("Leaderboard - End", ground + Vector3.up * (0.95f + height * 0.5f), rotation, width, height);
        string result = $"Score {Leaderboard.FormatScore(run.score)}   Time {Leaderboard.FormatTime(run.ms)}   Place {Leaderboard.RankOf(run)} of {Leaderboard.Count}";
        board.Show("ENTER YOUR INITIALS", result, null, 0, null, "Select + / - to change each letter, then SUBMIT.");
        board.ShowFinalTips();
        // Replace the empty-ranking message with the three-letter selector.
        var empty = board.transform.Find("Empty");
        if (empty != null)
            empty.gameObject.SetActive(false);
        InitialsEntry.Create(board.transform, run, () =>
        {
            board.Show("LEADERBOARD", result, Leaderboard.Ranked(), 10, run, Rule);
            RestartButton.Create(ground - away * 0.35f, rotation, 2f);
        });

        Vector3 toBoard = Flat(board.transform.position - head.transform.position);
        if (Vector3.Angle(Flat(head.transform.forward), toBoard) > 50f)
            StartCoroutine(Hint("Turn around to see the leaderboard"));
    }

    private static Transform NearestBooth(Vector3 from)
    {
        Transform nearest = null;
        float best = float.MaxValue;
        foreach (var phone in FindObjectsByType<EmergencyTelephone>())
        {
            float distance = (phone.transform.position - from).sqrMagnitude;
            if (distance < best)
            {
                best = distance;
                nearest = phone.transform;
            }
        }
        return nearest;
    }

    private static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
    }

    private static IEnumerator Hint(string text)
    {
        var overlay = ScreenOverlay.Get("results hint", 5);
        if (overlay == null)
            yield break;

        overlay.ShowMessage(text);
        yield return new WaitForSecondsRealtime(5f);
        if (overlay != null)
            overlay.ShowMessage(null);
    }
}
