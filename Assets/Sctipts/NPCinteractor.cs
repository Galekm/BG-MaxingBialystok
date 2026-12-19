using UnityEngine;

// Wspólna geometria i nawigacja dla dialogów (uGUI) i wydarzeń (IMGUI).
public class NPCinteractor : MonoBehaviour
{
    public const int MaxOptions = 4;
    public static readonly Color Highlight = new Color32(173, 216, 255, 255);

    // Współrzędne względne od lewego górnego rogu.
    public static Rect Cell(int index, int count)
    {
        bool single = count == 1 || (count == 3 && index == 2);
        float height = count > 2 ? .5f : 1f;
        return new Rect(single ? 0f : index % 2 * .5f, index / 2 * height,
            single ? 1f : .5f, height);
    }

    public static int Move(int index, int count, int dx, int dy)
    {
        if (dx != 0)
        {
            int target = index + dx;
            if (target >= 0 && target < count && target / 2 == index / 2) return target;
        }
        if (dy > 0 && index < 2 && count > 2) return Mathf.Min(index + 2, count - 1);
        if (dy < 0 && index >= 2) return index - 2;
        return index;
    }

    public static string Label(string text, bool selected)
    {
        // Rezerwuj identyczną szerokość znacznika po obu stronach tekstu.
        const string blank = "<color=#00000000>></color>";
        return (selected ? ">" : blank) + " " + text + " " + blank;
    }
}
