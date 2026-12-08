using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

// a flat board with the ranking on it, built from code so nothing has to be placed in the scene
public sealed class LeaderboardBoard : MonoBehaviour
{
    private const string Blue = "#9CD9FF";
    private const string Yellow = "#FFD75E";
    private const string Grey = "#B8C2CC";

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private float width, height;

    // the readable side faces back along the forward of the rotation, towards whoever looks at it
    public static LeaderboardBoard Create(string name, Vector3 center, Quaternion rotation, float width, float height)
    {
        var go = new GameObject(name);
        go.transform.SetPositionAndRotation(center, rotation);
        var board = go.AddComponent<LeaderboardBoard>();
        board.width = width;
        board.height = height;

        var panel = Slab(go.transform, "Panel", new Vector3(0f, 0f, 0.02f), new Vector3(width, height, 0.02f), new Color(0.03f, 0.05f, 0.07f));
        Slab(panel.transform.parent, "Frame", new Vector3(0f, 0f, 0.024f), new Vector3(width + 0.04f, height + 0.04f, 0.02f), new Color(0.45f, 0.5f, 0.55f));
        return board;
    }

    // a box with no collider and no lighting, so it reads the same in the dark hallway and outside
    public static GameObject Slab(Transform parent, string name, Vector3 localPosition, Vector3 size, Color color)
    {
        var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
        slab.name = name;
        Destroy(slab.GetComponent<Collider>());
        slab.transform.SetParent(parent, false);
        slab.transform.localPosition = localPosition;
        slab.transform.localScale = size;

        var renderer = slab.GetComponent<Renderer>();
        var material = Resources.Load<Material>("LeaderboardPanel");
        if (material != null)
            renderer.sharedMaterial = material;
        Tint(renderer, color);
        return slab;
    }

    public static void Tint(Renderer renderer, Color color)
    {
        var block = new MaterialPropertyBlock();
        block.SetColor(BaseColorId, color);
        renderer.SetPropertyBlock(block);
    }

    public void ShowFinalTips()
    {
        var image = Resources.Load<Texture2D>("Final Tips");
        if (image == null)
            return;

        float posterWidth = height * image.width / image.height;
        var poster = GameObject.CreatePrimitive(PrimitiveType.Quad);
        poster.name = "Final Tips";
        Destroy(poster.GetComponent<Collider>());
        poster.transform.SetParent(transform, false);
        poster.transform.localPosition = Vector3.right * ((width + posterWidth) * 0.5f + 0.08f);
        poster.transform.localScale = new Vector3(posterWidth, height, 1f);

        var renderer = poster.GetComponent<Renderer>();
        renderer.sharedMaterial = Resources.Load<Material>("LeaderboardPanel");
        var block = new MaterialPropertyBlock();
        block.SetTexture("_BaseMap", image);
        renderer.SetPropertyBlock(block);
    }

    // highlight can be a run outside the shown rows, it is then added under them with its real place
    public void Show(string title, string subtitle, List<Leaderboard.Run> ranked, int maxRows, Leaderboard.Run highlight, string footer)
    {
        foreach (var old in GetComponentsInChildren<TextMeshPro>())
            Destroy(old.gameObject);

        float left = -width * 0.5f + 0.06f;
        float right = width * 0.5f - 0.06f;
        float inner = right - left;
        float y = height * 0.5f - 0.05f;

        Text("Title", title, 0f, y, inner, 0.12f, 0.9f, TextAlignmentOptions.Top, Color.white);
        y -= 0.13f;

        if (!string.IsNullOrEmpty(subtitle))
        {
            Text("Subtitle", subtitle, 0f, y, inner, 0.09f, 0.5f, TextAlignmentOptions.Top, Color.white);
            y -= 0.1f;
        }

        if (!string.IsNullOrEmpty(footer))
            Text("Footer", $"<color={Grey}>{footer}</color>", 0f, -height * 0.5f + 0.1f, inner, 0.08f, 0.32f, TextAlignmentOptions.Bottom, Color.white);

        if (ranked == null || ranked.Count == 0)
        {
            Text("Empty", $"<color={Grey}>No escapes yet.\nBe the first one out.</color>", 0f, y - 0.08f, inner, 0.2f, 0.55f, TextAlignmentOptions.Top, Color.white);
            return;
        }

        // four columns, one text each so the numbers line up
        var place = new StringBuilder($"<color={Blue}>#</color>");
        var run = new StringBuilder($"<color={Blue}>PLAYER</color>");
        var score = new StringBuilder($"<color={Blue}>SCORE</color>");
        var time = new StringBuilder($"<color={Blue}>TIME</color>");

        bool highlightShown = false;
        int rows = Mathf.Min(maxRows, ranked.Count);
        for (int i = 0; i < rows; i++)
        {
            bool mine = highlight != null && ranked[i].run == highlight.run;
            highlightShown |= mine;
            Row(place, run, score, time, i + 1, ranked[i], mine);
        }

        if (highlight != null && !highlightShown)
        {
            place.Append('\n'); run.Append('\n'); score.Append('\n'); time.Append('\n');
            Row(place, run, score, time, Leaderboard.RankOf(highlight), highlight, true);
        }

        float block = (rows + 3) * 0.07f;
        float size = 0.52f;
        Text("Places", place.ToString(), left + inner * 0.06f, y, inner * 0.12f, block, size, TextAlignmentOptions.TopRight, Color.white);
        Text("Runs", run.ToString(), left + inner * 0.36f, y, inner * 0.40f, block, size, TextAlignmentOptions.TopLeft, Color.white);
        Text("Scores", score.ToString(), left + inner * 0.64f, y, inner * 0.22f, block, size, TextAlignmentOptions.TopRight, Color.white);
        Text("Times", time.ToString(), left + inner * 0.89f, y, inner * 0.22f, block, size, TextAlignmentOptions.TopRight, Color.white);
    }

    private static void Row(StringBuilder place, StringBuilder run, StringBuilder score, StringBuilder time, int rank, Leaderboard.Run entry, bool mine)
    {
        string open = mine ? $"<color={Yellow}>" : "";
        string close = mine ? "</color>" : "";
        place.Append('\n').Append(open).Append(rank).Append(close);
        string name = string.IsNullOrEmpty(entry.initials) ? "Run " + entry.run : entry.initials;
        run.Append('\n').Append(open).Append(name).Append(mine ? "  (you)" : "").Append(close);
        score.Append('\n').Append(open).Append(Leaderboard.FormatScore(entry.score)).Append(close);
        time.Append('\n').Append(open).Append(Leaderboard.FormatTime(entry.ms)).Append(close);
    }

    // x is the middle of the text box and y is its top edge, both on the board
    private TextMeshPro Text(string name, string content, float x, float top, float boxWidth, float boxHeight, float fontSize, TextAlignmentOptions alignment, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(x, top - boxHeight * 0.5f, 0f);

        var text = go.AddComponent<TextMeshPro>();
        text.rectTransform.sizeDelta = new Vector2(boxWidth, boxHeight);
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.color = color;
        text.text = content;
        return text;
    }
}
