using System;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// End-game initials entry adapted from EscapeRoomA06: three wrapping A-Z selectors and a single submission.
// Built with the same XR select controls as the project's start and restart buttons.
public sealed class InitialsEntry : MonoBehaviour
{
    private readonly char[] letters = { 'A', 'A', 'A' };
    private readonly TextMeshPro[] labels = new TextMeshPro[3];
    private Leaderboard.Run pendingRun;
    private Action submitted;
    private bool acceptingInput;

    public static InitialsEntry Create(Transform board, Leaderboard.Run run, Action onSubmitted)
    {
        var go = new GameObject("Initials Entry");
        go.transform.SetParent(board, false);
        var entry = go.AddComponent<InitialsEntry>();
        entry.pendingRun = run;
        entry.submitted = onSubmitted;
        entry.Build();
        entry.acceptingInput = true;
        return entry;
    }

    private void Build()
    {
        for (int i = 0; i < letters.Length; i++)
        {
            int index = i;
            float x = (i - 1) * 0.25f;
            Button("Letter " + (i + 1) + " Up", "+", x, 0.15f, 0.17f, () => ChangeLetter(index, 1));
            labels[i] = Text("Letter " + (i + 1), "A", transform, new Vector3(x, -0.02f, -0.04f), 0.17f, 1.3f);
            Button("Letter " + (i + 1) + " Down", "-", x, -0.19f, 0.17f, () => ChangeLetter(index, -1));
        }
        Button("Submit Initials", "SUBMIT", 0f, -0.4f, 0.6f, SubmitScore);
    }

    private void ChangeLetter(int index, int direction)
    {
        if (!acceptingInput)
            return;
        letters[index] = (char)('A' + (letters[index] - 'A' + direction + 26) % 26);
        labels[index].text = letters[index].ToString();
    }

    public void FirstUp() => ChangeLetter(0, 1);
    public void FirstDown() => ChangeLetter(0, -1);
    public void SecondUp() => ChangeLetter(1, 1);
    public void SecondDown() => ChangeLetter(1, -1);
    public void ThirdUp() => ChangeLetter(2, 1);
    public void ThirdDown() => ChangeLetter(2, -1);

    public void SubmitScore()
    {
        if (!acceptingInput)
            return;
        acceptingInput = false;
        Leaderboard.SetInitials(pendingRun, new string(letters));
        gameObject.SetActive(false);
        submitted?.Invoke();
        Destroy(gameObject);
    }

    private void Button(string name, string caption, float x, float y, float width, Action action)
    {
        var button = new GameObject(name);
        button.transform.SetParent(transform, false);
        button.transform.localPosition = new Vector3(x, y, -0.04f);
        LeaderboardBoard.Slab(button.transform, "Face", Vector3.zero,
            new Vector3(width, 0.13f, 0.04f), new Color(0.08f, 0.25f, 0.36f));
        button.AddComponent<BoxCollider>().size = new Vector3(width, 0.13f, 0.04f);
        var interactable = button.AddComponent<XRSimpleInteractable>();
        interactable.selectEntered.AddListener(_ => action());
        var face = button.GetComponentInChildren<Renderer>();
        interactable.hoverEntered.AddListener(_ => LeaderboardBoard.Tint(face, new Color(0.15f, 0.45f, 0.6f)));
        interactable.hoverExited.AddListener(_ => LeaderboardBoard.Tint(face, new Color(0.08f, 0.25f, 0.36f)));
        Text("Label", caption, button.transform, new Vector3(0f, 0f, -0.025f), width, 0.65f);
    }

    private static TextMeshPro Text(string name, string content, Transform parent, Vector3 position, float width, float size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        var text = go.AddComponent<TextMeshPro>();
        text.rectTransform.sizeDelta = new Vector2(width, 0.14f);
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.color = Color.white;
        text.text = content;
        return text;
    }
}
