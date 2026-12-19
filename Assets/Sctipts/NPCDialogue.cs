using System;
using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Dialog w stylu Undertale: E otwiera, Enter zatwierdza, strzałki wybierają opcję.
/// </summary>
public class NPCDialogue : MonoBehaviour
{
    public enum PartType { Zwykly, ZOpcjami }
    public enum Speaker { Postac, Mysli, Otoczenie }

    [Serializable]
    public class Option
    {
        [TextArea(1, 5)] public string label = "Opcja";
        public int goTo; // 0 = następna część, -1 = koniec, 1+ = numer części
        public UnityEvent onSelected;
    }

    [Serializable]
    public class Part
    {
        public Speaker speaker;
        public PartType type;
        public AudioClip typingSound;
        [Min(0f)] public float speed; // liter na sekundę, 0 = domyślna
        [TextArea(2, 5)] public string text;
        public Option[] options;
        public int goTo; // używane w zwykłej części, wartości jak w Option
    }

    [Serializable]
    public class Conversation
    {
        [Min(0)] public int maxUses = 1;     // 0 = bez limitu
        public bool autoStart;               // start po samym podejściu
        public string requiredFlags;         // wszystkie muszą być spełnione
        public string blockingFlags;         // dowolny wyłącza rozmowę
        public string flagOnEnd;             // spełniany po zakończeniu
        public Part[] parts;
        [NonSerialized] public int used;
    }

    [Header("Treść dialogu")]
    public string speakerName = "GG";
    public Conversation[] conversations;
    [HideInInspector] public Part[] parts; // stary format, przenoszony automatycznie

    [Header("Wygląd")]
    [Tooltip("Przeciągnij plik czcionki .ttf / .otf")]
    public Font dialogueFont;
    [Min(1)] public int fontSize = 16;
    public Color textColor = Color.white;
    public Color highlightColor = NPCinteractor.Highlight;

    [Header("Dźwięki wyboru")]
    public AudioClip moveSound;
    public AudioClip confirmSound;
    [Range(0f, 1f)] public float choiceVolume = 1f;

    [Header("Ustawienia")]
    [Tooltip("Domyślna liczba liter na sekundę")]
    [Min(1f)] public float lettersPerSecond = 30f;
    [Range(0f, 1f)] public float typingVolume = 0.5f;
    [Tooltip("Pauza po , ; liczona w czasie pisania tylu liter")]
    [Min(0f)] public float commaPause = 4f;
    [Tooltip("Pauza po . ? ! liczona w czasie pisania tylu liter")]
    [Min(0f)] public float sentencePause = 10f;
    [Min(0f)] public float interactDistance = 2.5f;

    [Header("Okno dialogu")]
    public GameObject dialoguePanel;
    public UnityEngine.UI.Text nameText;
    public UnityEngine.UI.Text bodyText;
    public UnityEngine.UI.Text[] optionTexts;

    Transform player;
    PlayerMovement movement;
    bool isOpen;
    bool choosing;
    int index;
    int selected;
    int optionCount;
    float typed;
    AudioSource voice;
    float bodyTop;
    float panelGrowth;
    float pause;
    Part[] active;          // części trwającej rozmowy
    int conversation;
    bool armed = true;      // auto-start: gotowy po wejściu w zasięg

    static readonly System.Collections.Generic.List<NPCDialogue> all =
        new System.Collections.Generic.List<NPCDialogue>();
    static NPCDialogue current; // jednocześnie działa tylko jeden dialog

    /// <summary>Klatka, w której ostatnio zamknięto dialog (inne skrypty nie reagują wtedy na ten sam klawisz).</summary>
    public static int LastClosedFrame { get; private set; } = -1;

    void Reset()
    {
        speakerName = gameObject.name;
    }

    void OnEnable()
    {
        all.Add(this);
    }

    void Awake()
    {
        Migrate();
    }

    public bool Migrate()
    {
        if (parts == null || parts.Length == 0 || (conversations != null && conversations.Length > 0))
            return false;

        conversations = new[] { new Conversation { maxUses = 0, parts = parts } };
        parts = new Part[0];
        return true;
    }

    /// <summary>Do podpięcia w akcjach (UnityEvent), np. po minigrze lub zebraniu klucza.</summary>
    public void SetFlag(string flag)
    {
        DialogueFlags.Set(flag);
    }

    // Pierwsza od góry rozmowa, która ma jeszcze użycia i spełnione warunki; -1 = żadna
    int NextConversation()
    {
        if (conversations == null) return -1;

        for (int i = 0; i < conversations.Length; i++)
        {
            Conversation c = conversations[i];
            if (c.parts == null || c.parts.Length == 0) continue;
            if (c.maxUses > 0 && c.used >= c.maxUses) continue;
            if (!DialogueFlags.HasAll(c.requiredFlags) || DialogueFlags.HasAny(c.blockingFlags)) continue;
            return i;
        }
        return -1;
    }

    void Start()
    {
        FindPlayer();
        if (dialoguePanel == null || bodyText == null) BorrowWindow();

        if (dialoguePanel == null || bodyText == null)
        {
            Debug.LogWarning("NPCDialogue: brak okna dialogu. Przypisz je w Inspectorze.", this);
            enabled = false;
            return;
        }

        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 0f;

        dialoguePanel.SetActive(false);
    }

    void FindPlayer()
    {
        var playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null) return;
        player = playerObject.transform;
        movement = playerObject.GetComponent<PlayerMovement>();
    }

    // Postacie bez własnego okna (np. z prefabu) korzystają z okna innej postaci
    void BorrowWindow()
    {
        foreach (var other in all)
        {
            if (other == this || other.dialoguePanel == null || other.bodyText == null) continue;
            dialoguePanel = other.dialoguePanel;
            nameText = other.nameText;
            bodyText = other.bodyText;
            optionTexts = other.optionTexts;
            return;
        }
    }

    [ContextMenu("Zastosuj wygląd")]
    public void ApplyStyle()
    {
        Style(nameText);
        Style(bodyText);
        if (optionTexts != null)
            foreach (var option in optionTexts) Style(option);
    }

    void Style(UnityEngine.UI.Text target)
    {
        if (target == null) return;
        if (dialogueFont != null) target.font = dialogueFont;
        target.fontSize = fontSize;
        target.color = textColor;
        target.supportRichText = true;
        target.horizontalOverflow = HorizontalWrapMode.Wrap;
        target.verticalOverflow = VerticalWrapMode.Truncate;
        target.resizeTextForBestFit = true;
        target.resizeTextMinSize = Mathf.Min(6, fontSize);
        target.resizeTextMaxSize = fontSize;
    }

    void Update()
    {
        if (MenuManager.IsMenuOrPauseOpen || Time.timeScale == 0f) return;

        if (!isOpen)
        {
            TryStart();
            return;
        }

        if (choosing) UpdateChoice();
        else UpdateText();
    }

    void TryStart()
    {
        if (player == null) FindPlayer(); // gracz mógł pojawić się później
        if (player == null) return;

        if (!PlayerIsClose()) { armed = true; return; }

        // Trwa inny dialog lub minigra (wyłączony ruch)
        if (current != null || (movement != null && !movement.enabled)) return;

        int next = NextConversation();
        if (next < 0) return;

        bool auto = conversations[next].autoStart && armed;
        if (auto || (Pressed(Key2.Interact) && IsClosest())) Open(next);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactDistance);
    }

    bool PlayerIsClose()
    {
        return player != null &&
               Vector2.Distance(transform.position, player.position) <= interactDistance;
    }

    // Gdy zasięgi się nakładają, wygrywa najbliższa postać
    bool IsClosest()
    {
        float mine = Vector2.Distance(transform.position, player.position);
        foreach (var other in all)
        {
            if (other == this || !other.enabled || other.NextConversation() < 0) continue;
            float distance = Vector2.Distance(other.transform.position, player.position);
            if (distance <= other.interactDistance && distance < mine) return false;
        }
        return true;
    }

    void Open(int number)
    {
        conversation = number;
        active = conversations[number].parts;
        armed = false;

        isOpen = true;
        current = this;
        bodyTop = bodyText.rectTransform.anchorMax.y;
        ApplyStyle(); // okno może być wspólne, więc styl ustawiamy przy każdym otwarciu
        if (movement != null) movement.enabled = false;
        dialoguePanel.SetActive(true);
        ShowPart(0);
    }

    void ShowPart(int newIndex)
    {
        if (newIndex < 0 || newIndex >= active.Length) { Close(); return; }

        index = newIndex;
        typed = 0f;
        pause = 0f;
        choosing = false;
        HideOptions();
        bodyText.gameObject.SetActive(true);
        bodyText.text = "";
        ShowName(active[index].speaker == Speaker.Postac);

        string line = active[index].text;
        if (string.IsNullOrEmpty(line))
        {
            if (HasOptions()) ShowOptions();
            return;
        }

        // Zmierz całą kwestię przed animacją, aby okno nie rosło przy każdej literze.
        bodyText.text = line;
        FitPanel(bodyText.preferredHeight);
        bodyText.text = "";
    }

    // Myśli i otoczenie nie mają nazwy, więc tekst zajmuje też jej miejsce
    void ShowName(bool visible)
    {
        if (nameText == null) return;
        if (bodyText == null) return;
        nameText.gameObject.SetActive(visible);
        nameText.text = speakerName;

        Vector2 top = bodyText.rectTransform.anchorMax;
        top.y = visible ? bodyTop : Mathf.Max(bodyTop, nameText.rectTransform.anchorMax.y);
        bodyText.rectTransform.anchorMax = top;
    }

    void PlayLetterSound(string line, int from, int to)
    {
        AudioClip clip = active[index].typingSound;
        if (clip == null) return;

        for (int i = from; i < to; i++)
        {
            if (char.IsWhiteSpace(line[i])) continue;
            voice.PlayOneShot(clip, typingVolume);
            return; // najwyżej jeden dźwięk na klatkę
        }
    }

    void UpdateText()
    {
        string line = active[index].text ?? "";

        if (Pressed(Key2.Confirm))
        {
            if (typed < line.Length) typed = line.Length;
            else if (HasOptions()) { ShowOptions(); return; }
            else { ShowPart(Target(active[index].goTo)); return; }
        }
        else
        {
            Type(line);
        }

        int count = Mathf.FloorToInt(typed);
        // Niewidoczna reszta tekstu: słowa nie przeskakują między wierszami
        bodyText.text = line.Substring(0, count) +
                        "<color=#00000000>" + line.Substring(count) + "</color>";
    }

    void Type(string line)
    {
        float time = Time.deltaTime;
        if (pause > 0f)
        {
            pause -= time;
            if (pause > 0f) return;
            time = -pause; // reszta klatki po pauzie
            pause = 0f;
        }

        float speed = active[index].speed > 0f ? active[index].speed : lettersPerSecond;
        int before = Mathf.FloorToInt(typed);
        float next = Mathf.Min(typed + speed * time, line.Length);

        // Zatrzymujemy się na pierwszym znaku interpunkcyjnym po drodze
        for (int i = before; i < Mathf.FloorToInt(next); i++)
        {
            float length = PauseAfter(line, i);
            if (length <= 0f) continue;
            pause = length / speed;
            next = i + 1;
            break;
        }

        typed = next;
        PlayLetterSound(line, before, Mathf.FloorToInt(typed));
    }

    // Pauza tylko przed spacją, więc "..." i "3.5" nie zacinają tekstu
    float PauseAfter(string line, int i)
    {
        if (i + 1 >= line.Length || !char.IsWhiteSpace(line[i + 1])) return 0f;

        switch (line[i])
        {
            case ',':
            case ';': return commaPause;
            case '.':
            case '?':
            case '!':
            case '…': return sentencePause;
            default: return 0f;
        }
    }

    bool HasOptions()
    {
        return active[index].type == PartType.ZOpcjami && active[index].options != null && active[index].options.Length > 0;
    }

    int Target(int goTo)
    {
        if (goTo == 0) return index + 1;
        return goTo > 0 ? goTo - 1 : -1; // -1 kończy dialog
    }

    void ShowOptions()
    {
        RestorePanel();
        choosing = true;
        selected = 0;
        optionCount = Mathf.Min(active[index].options.Length, NPCinteractor.MaxOptions);
        bodyText.gameObject.SetActive(false);
        EnsureOptionFields();
        RefreshOptions();

        float required = 0f;
        for (int i = 0; i < optionCount; i++)
        {
            var field = optionTexts[i];
            field.gameObject.SetActive(true);
            LayoutOption(field, i, optionCount, bodyText.rectTransform);
            required = Mathf.Max(required, field.preferredHeight + 4f);
        }
        FitPanel(required * (optionCount > 2 ? 2 : 1));
    }

    // Powiększ okno w górę, zanim Best Fit zmniejszy litery.
    void FitPanel(float requiredHeight)
    {
        var panel = dialoguePanel.transform as RectTransform;
        var area = bodyText.rectTransform;
        if (panel && panel.parent is RectTransform canvas && area.anchorMax.y > area.anchorMin.y)
        {
            float missing = requiredHeight - area.rect.height;
            panelGrowth = Mathf.Clamp(missing / (area.anchorMax.y - area.anchorMin.y),
                0f, Mathf.Max(0f, canvas.rect.height - panel.offsetMax.y - 12f));
            panel.offsetMax += Vector2.up * panelGrowth;
        }
    }

    void EnsureOptionFields()
    {
        if (optionTexts == null || optionTexts.Length < optionCount)
            Array.Resize(ref optionTexts, optionCount);
        var parent = bodyText.transform.parent;
        for (int i = 0; i < optionCount; i++)
        {
            if (optionTexts[i]) continue;
            // Wspólne okno może już mieć pola dodane przez inną postać.
            string id = "RuntimeOption" + (i + 1);
            var child = parent.Find(id);
            if (!child)
            {
                child = new GameObject(id, typeof(RectTransform), typeof(UnityEngine.UI.Text)).transform;
                child.SetParent(parent, false);
            }
            var field = child.GetComponent<UnityEngine.UI.Text>();
            field.font = bodyText.font;
            field.raycastTarget = false;
            Style(field);
            optionTexts[i] = field;
        }
    }

    public static void LayoutOption(UnityEngine.UI.Text field, int i, int count, RectTransform area)
    {
        Rect cell = NPCinteractor.Cell(i, count);
        var rect = field.rectTransform;
        rect.anchorMin = area.anchorMin +
            Vector2.Scale(area.anchorMax - area.anchorMin, new Vector2(cell.xMin, 1f - cell.yMax));
        rect.anchorMax = area.anchorMin +
            Vector2.Scale(area.anchorMax - area.anchorMin, new Vector2(cell.xMax, 1f - cell.yMin));
        rect.offsetMin = new Vector2(5, 2);
        rect.offsetMax = new Vector2(-5, -2);
        field.alignment = TextAnchor.MiddleCenter;
    }

    void RestorePanel()
    {
        if (panelGrowth != 0f && dialoguePanel)
            ((RectTransform)dialoguePanel.transform).offsetMax -= Vector2.up * panelGrowth;
        panelGrowth = 0f;
    }

    void HideOptions()
    {
        RestorePanel();
        if (optionTexts == null) return;
        foreach (var option in optionTexts)
            if (option != null) option.gameObject.SetActive(false);
    }

    void RefreshOptions()
    {
        for (int i = 0; i < optionCount; i++)
        {
            optionTexts[i].text = NPCinteractor.Label(active[index].options[i].label, i == selected);
            optionTexts[i].color = i == selected ? highlightColor : textColor;
        }
    }

    void UpdateChoice()
    {
        if (Pressed(Key2.Left)) Move(Vector2.left);
        else if (Pressed(Key2.Right)) Move(Vector2.right);
        else if (Pressed(Key2.Up)) Move(Vector2.up);
        else if (Pressed(Key2.Down)) Move(Vector2.down);
        else if (Pressed(Key2.Confirm)) Choose();
    }

    void Move(Vector2 direction)
    {
        int next = NPCinteractor.Move(selected, optionCount, (int)direction.x, -(int)direction.y);
        if (next == selected) return;
        selected = next;
        if (moveSound) voice.PlayOneShot(moveSound, choiceVolume);
        RefreshOptions();
    }

    void Choose()
    {
        if (confirmSound) voice.PlayOneShot(confirmSound, choiceVolume);
        Option option = active[index].options[selected];
        int next = Target(option.goTo);

        // Przy końcu dialogu najpierw zamykamy okno, potem uruchamiamy akcję
        if (next < 0 || next >= active.Length)
        {
            Close();
            option.onSelected?.Invoke();
        }
        else
        {
            ShowPart(next);
            option.onSelected?.Invoke();
        }
    }

    // completed = false, gdy dialog przerwano (nie liczy się jako użycie)
    void Close(bool completed = true)
    {
        if (completed)
        {
            Conversation c = conversations[conversation];
            c.used++;
            DialogueFlags.Set(c.flagOnEnd);
        }

        isOpen = false;
        choosing = false;
        current = null;
        LastClosedFrame = Time.frameCount;
        HideOptions();
        ShowName(true); // przywraca układ wspólnego okna
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (movement != null) movement.enabled = true;
    }

    void OnDisable()
    {
        all.Remove(this);
        if (isOpen) Close(false);
    }

    enum Key2 { Interact, Confirm, Left, Right, Up, Down }

    bool Pressed(Key2 key)
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return false;
        switch (key)
        {
            case Key2.Interact: return kb.eKey.wasPressedThisFrame;
            case Key2.Confirm: return kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
            case Key2.Left: return kb.leftArrowKey.wasPressedThisFrame;
            case Key2.Right: return kb.rightArrowKey.wasPressedThisFrame;
            case Key2.Up: return kb.upArrowKey.wasPressedThisFrame;
            default: return kb.downArrowKey.wasPressedThisFrame;
        }
#else
        switch (key)
        {
            case Key2.Interact: return Input.GetKeyDown(KeyCode.E);
            case Key2.Confirm: return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            case Key2.Left: return Input.GetKeyDown(KeyCode.LeftArrow);
            case Key2.Right: return Input.GetKeyDown(KeyCode.RightArrow);
            case Key2.Up: return Input.GetKeyDown(KeyCode.UpArrow);
            default: return Input.GetKeyDown(KeyCode.DownArrow);
        }
#endif
    }
}

/// <summary>Spełnione warunki dialogów (pamiętane do wyłączenia gry).</summary>
public static class DialogueFlags
{
    static readonly System.Collections.Generic.HashSet<string> flags =
        new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear()
    {
        flags.Clear();
    }

    // Kilka nazw można rozdzielić przecinkami
    static string[] Split(string names)
    {
        if (string.IsNullOrEmpty(names)) return new string[0];
        return Array.FindAll(Array.ConvertAll(names.Split(','), n => n.Trim()), n => n.Length > 0);
    }

    public static void Set(string names)
    {
        foreach (var name in Split(names)) flags.Add(name);
    }

    public static bool HasAll(string names)
    {
        return Array.TrueForAll(Split(names), flags.Contains);
    }

    public static bool HasAny(string names)
    {
        return Array.Exists(Split(names), flags.Contains);
    }
}
