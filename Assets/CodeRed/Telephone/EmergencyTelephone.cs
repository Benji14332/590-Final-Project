using UnityEngine;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[DisallowMultipleComponent]
public sealed class EmergencyTelephone : MonoBehaviour
{
    [SerializeField] AudioClip responder;
    const string Keys = "123456789*0#";
    Transform receiver, cradle, cord, panel, speaker;
    Vector3 dockPosition;
    Quaternion dockRotation;
    XRGrabInteractable grab;
    AudioSource voice, tones;
    AudioClip[] keyTones = new AudioClip[12];
    XRPokeInteractor[] hands;
    int[] lastKeys;
    int lastDigit = -1;
    string dialedNumber = "";
    [SerializeField, Min(0)] int wrongNumberPenalty = 50;
    [SerializeField, Min(0)] int wrongAddressPenalty = 50;
    float lastPress, refreshHands;
    [SerializeField] string buildingAddress = "125 Oak Street";
    [SerializeField] string otherAddress = "152 Oak Street";
    GameManager game;
    TextMeshPro display;
    bool returnToDock, paused;
    int correctKey, wrongAddressKey;
    enum Stage { Dialing, WaitingForEar, Listening, Reporting, Complete }
    Stage stage;

    Transform Part(string partName)
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
            if (child.name == partName) return child;
        return null;
    }

    void Start()
    {
        game = FindAnyObjectByType<GameManager>();
        receiver = Part("Receiver");
        Transform keypad = Part("Key Pad");
        if (!receiver || !keypad || !keypad.TryGetComponent<MeshFilter>(out var mesh))
        {
            Debug.LogError("Emergency Telephone needs the phone prefab with Receiver and Key Pad children.", this);
            enabled = false;
            return;
        }
        cord = Part("Cord");
        cradle = receiver.parent;
        dockPosition = receiver.localPosition;
        dockRotation = receiver.localRotation;
        var collider = receiver.GetComponent<MeshCollider>();
        collider.convex = true;
        collider.enabled = true;
        var body = receiver.gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        grab = receiver.gameObject.AddComponent<XRGrabInteractable>();
        grab.useDynamicAttach = true;
        grab.throwOnDetach = false;
        grab.retainTransformParent = true;
        grab.movementType = XRBaseInteractable.MovementType.Kinematic;
        grab.selectEntered.AddListener(_ => { returnToDock = false; if (cord) cord.gameObject.SetActive(false); });
        grab.selectExited.AddListener(_ => { returnToDock = true; EndCall(); });

        var bounds = receiver.GetComponent<MeshFilter>().sharedMesh.bounds;
        speaker = new GameObject("Earpiece").transform;
        speaker.SetParent(receiver, false);
        speaker.localPosition = bounds.center + Vector3.forward * bounds.extents.z * .8f;
        voice = MakeAudio(speaker);
        voice.clip = responder ? responder : Resources.Load<AudioClip>("Booth911/Dispatcher");
        tones = MakeAudio(keypad);
        for (int i = 0; i < Keys.Length; i++) keyTones[i] = MakeTone(i);
        BuildPanel(keypad, mesh.sharedMesh.bounds);
        BuildDisplay(keypad);
        FindHands();
    }

    void BuildDisplay(Transform keypad)
    {
        var sign = new GameObject("Emergency report").transform;
        sign.SetParent(keypad, false);
        sign.SetPositionAndRotation(panel.position + panel.up * .232f - panel.forward * .076f, panel.rotation);
        sign.localScale = Vector3.one * (.004f / Mathf.Abs(keypad.lossyScale.x));
        var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
        back.name = "Display backing";
        back.GetComponent<Collider>().enabled = false;
        back.transform.SetParent(sign, false);
        back.transform.localScale = new Vector3(94, 49, 1);
        back.transform.localPosition = Vector3.forward;
        var surface = back.GetComponent<Renderer>();
        surface.sharedMaterial = panel.GetComponent<Renderer>().sharedMaterial;
        var properties = new MaterialPropertyBlock();
        properties.SetTexture("_BaseMap", Texture2D.whiteTexture);
        properties.SetColor("_BaseColor", new Color(.025f, .045f, .06f));
        surface.SetPropertyBlock(properties);
        display = new GameObject("Report options").AddComponent<TextMeshPro>();
        display.transform.SetParent(sign, false);
        display.rectTransform.sizeDelta = new Vector2(88, 45);
        display.alignment = TextAlignmentOptions.Center;
        display.enableAutoSizing = true;
        display.fontSizeMin = 10;
        display.fontSizeMax = 40;
        ShowAddress();
    }

    void ShowAddress()
    {
        display.text = "<color=#9CD9FF>BUILDING ADDRESS</color>\n<b>" + buildingAddress + "</b>";
    }

    void ShowChoices(string prompt)
    {
        string message = "<color=#9CD9FF>" + prompt + "</color>\nPress 1, 2 or 3 on the phone.\n";
        for (int digit = 1; digit <= 3; digit++)
        {
            string report = digit == correctKey ? "Fire at " + buildingAddress :
                digit == wrongAddressKey ? "Fire at " + otherAddress : "Power outage at " + buildingAddress;
            message += "\n<b>" + digit + "</b>   " + report;
        }
        display.text = message;
    }

    void Report(char digit)
    {
        int choice = digit - '0';
        if (choice != correctKey)
        {
            if (choice < 1 || choice > 3) ShowChoices("Choose one of the three reports.");
            else if (choice == wrongAddressKey)
            {
                string deduction = ApplyPenalty(wrongAddressPenalty);
                ShowChoices($"Check the address: {buildingAddress}{deduction}");
            }
            else ShowChoices("Report what happened in the building.");
            return;
        }
        if (game && !game.CompleteFireReport()) return;
        stage = Stage.Complete;
        display.text = "<color=#99F0B7><b>YOU WIN!</b></color>\n\nFire reported at " + buildingAddress +
            ".\nYou escaped and completed the call.";
    }

    static AudioSource MakeAudio(Transform parent)
    {
        var source = parent.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1;
        source.minDistance = .16f;
        source.maxDistance = 3;
        source.dopplerLevel = 0;
        return source;
    }

    void BuildPanel(Transform keypad, Bounds bounds)
    {
        var plate = GameObject.CreatePrimitive(PrimitiveType.Quad);
        plate.name = "Dial pad";
        var plateCollider = plate.GetComponent<Collider>();
        plateCollider.enabled = false;
        Destroy(plateCollider);
        panel = plate.transform;
        panel.SetParent(keypad, false);
        panel.localPosition = new Vector3(bounds.center.x, bounds.max.y + bounds.size.x * .012f, bounds.center.z);
        panel.localRotation = Quaternion.Euler(90, 0, 0);
        panel.localScale = new Vector3(bounds.size.x, bounds.size.z, bounds.size.x);
        plate.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>("Booth911/Keypad");
        for (int i = 0; i < Keys.Length; i++)
        {
            int key = i;
            var button = new GameObject("Key " + Keys[i]);
            button.transform.SetParent(panel, false);
            button.transform.localPosition = new Vector3((i % 3 - 1) / 3f, (1.5f - i / 3) / 4f, -.012f);
            button.AddComponent<BoxCollider>().size = new Vector3(.30f, .22f, .025f);
            var interactable = button.AddComponent<XRSimpleInteractable>();
            interactable.selectEntered.AddListener(args => {
                if (!(args.interactorObject is XRPokeInteractor)) Press(key);
            });
        }
    }

    static AudioClip MakeTone(int key)
    {
        int[] low = {697, 770, 852, 941};
        int[] high = {1209, 1336, 1477};
        var samples = new float[2205];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i * (2 * Mathf.PI / 22050);
            float envelope = Mathf.Clamp01(Mathf.Min(i, samples.Length - 1 - i) / 90f);
            samples[i] = .17f * envelope * (Mathf.Sin(t * low[key / 3]) + Mathf.Sin(t * high[key % 3]));
        }
        var clip = AudioClip.Create("Dial " + Keys[key], samples.Length, 1, 22050, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void FindHands()
    {
        var found = FindObjectsByType<XRPokeInteractor>(FindObjectsInactive.Include);
        if (hands == null || hands.Length != found.Length || !System.Linq.Enumerable.SequenceEqual(hands, found))
        {
            hands = found;
            lastKeys = new int[hands.Length];
            System.Array.Fill(lastKeys, -1);
        }
        refreshHands = Time.unscaledTime + 2;
    }

    void Update()
    {
        if (Time.unscaledTime >= refreshHands) FindHands();
        for (int i = 0; i < hands.Length; i++)
        {
            int key = -1;
            if (hands[i] && hands[i].isActiveAndEnabled)
            {
                var p = panel.InverseTransformPoint(hands[i].GetAttachTransform(null).position);
                if (p.z >= -.04f && p.z <= .11f && Mathf.Abs(p.x) < .5f && Mathf.Abs(p.y) < .5f)
                {
                    float x = (p.x + .5f) * 3, y = (.5f - p.y) * 4;
                    if (Mathf.Abs(x % 1 - .5f) < .45f && Mathf.Abs(y % 1 - .5f) < .44f)
                        key = (int)y * 3 + (int)x;
                }
            }
            if (key >= 0 && key != lastKeys[i]) Press(key);
            lastKeys[i] = key;
        }

        if ((stage != Stage.WaitingForEar && stage != Stage.Listening) || !grab.isSelected || !Camera.main) return;
        Transform head = Camera.main.transform;
        Vector3 offset = head.right * .09f;
        Vector3 middle = head.position - head.forward * .055f;
        float distance = Mathf.Min(Vector3.Distance(speaker.position, middle - offset),
                                   Vector3.Distance(speaker.position, middle + offset));
        voice.volume = 1 - Mathf.InverseLerp(.15f, .32f, distance);
        if (stage == Stage.WaitingForEar)
        {
            if (distance > .20f) return;
            stage = Stage.Listening;
            voice.Play();
            return;
        }
        if (!paused && distance > .30f && voice.isPlaying)
        {
            voice.Pause();
            paused = true;
        }
        if (paused && distance <= .20f)
        {
            voice.UnPause();
            paused = false;
        }
        if (paused || voice.isPlaying) return;
        stage = Stage.Reporting;
        correctKey = Random.Range(1, 4);
        wrongAddressKey = correctKey % 3 + 1;
        ShowChoices("What do you tell the dispatcher?");
    }

    void Press(int key)
    {
        if (stage != Stage.Dialing && stage != Stage.Reporting) return;
        if (game && !game.CanReportFire) return;
        if (key == lastDigit && Time.unscaledTime - lastPress < .09f) return;
        // A distant XR ray must not let the player finish from inside the building.
        if (!Camera.main || Vector3.Distance(Camera.main.transform.position, panel.position) > 1.35f) return;
        lastDigit = key;
        lastPress = Time.unscaledTime;
        tones.PlayOneShot(keyTones[key]);
        char digit = Keys[key];
        if (stage == Stage.Reporting)
        {
            Report(digit);
            return;
        }
        Dial(digit);
    }

    string ApplyPenalty(int points)
    {
        if (points <= 0 || !game || !game.CanReportFire || !game.TryAddScore(-points))
            return "";
        return $" (-{points} points)";
    }

    void Dial(char digit)
    {
        if (digit == '*' || digit == '#')
        {
            dialedNumber = "";
            ShowAddress();
            return;
        }

        dialedNumber += digit;
        if (dialedNumber.Length < 3)
        {
            display.text = $"<b>{dialedNumber}</b>\n{buildingAddress}";
            return;
        }

        string number = dialedNumber;
        dialedNumber = "";
        if (number != "911")
        {
            string deduction = ApplyPenalty(wrongNumberPenalty);
            display.text = $"Wrong number: {number}{deduction}\nTry again.\n{buildingAddress}";
            return;
        }

        stage = Stage.WaitingForEar;
        display.text = "<b>911</b>\nHold the receiver to your ear.\n" + buildingAddress;
    }

    void LateUpdate()
    {
        if (!returnToDock || grab.isSelected) return;
        returnToDock = false;
        receiver.SetParent(cradle, true);
        receiver.SetLocalPositionAndRotation(dockPosition, dockRotation);
        if (cord) cord.gameObject.SetActive(true);
    }

    void EndCall()
    {
        if (!voice || stage == Stage.Complete) return;
        voice.Stop();
        paused = false;
        stage = Stage.Dialing;
        if (display) ShowAddress();
        dialedNumber = "";
        lastDigit = -1;
    }

    void OnDestroy()
    {
        foreach (var tone in keyTones) if (tone) Destroy(tone);
    }
}

