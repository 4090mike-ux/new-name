using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class StarHillDemoGame : MonoBehaviour
{
    private enum Chapter
    {
        Prologue,
        Stationery,
        Convenience,
        Memorial,
        Witness,
        DemoEnd
    }

    private sealed class ChoiceSpec
    {
        public readonly string Label;
        public readonly StoryStance? Stance;
        public readonly Action OnSelected;

        public ChoiceSpec(string label, StoryStance? stance, Action onSelected)
        {
            Label = label;
            Stance = stance;
            OnSelected = onSelected;
        }
    }

    private static readonly Color32 AppBackground = new Color32(20, 23, 30, 255);
    private static readonly Color32 TopBarColor = new Color32(34, 40, 50, 255);
    private static readonly Color32 PanelColor = new Color32(242, 239, 229, 255);
    private static readonly Color32 PanelAltColor = new Color32(232, 236, 230, 255);
    private static readonly Color32 InkColor = new Color32(31, 35, 40, 255);
    private static readonly Color32 MutedInkColor = new Color32(91, 96, 103, 255);
    private static readonly Color32 AccentColor = new Color32(218, 174, 67, 255);
    private static readonly Color32 ActionColor = new Color32(58, 94, 120, 255);
    private static readonly Color32 HotspotColor = new Color32(227, 181, 72, 205);
    private static readonly Color32 ChoiceColor = new Color32(53, 73, 85, 255);

    private Font uiFont;
    private Canvas canvas;
    private RectTransform root;
    private RectTransform sceneRoot;
    private RectTransform sideRoot;
    private RectTransform dialogueRoot;
    private RectTransform choiceRoot;

    private Text locationText;
    private Text questText;
    private Text progressText;
    private Text memoryText;
    private Text routeText;
    private Text factText;
    private Text speakerText;
    private Text bodyText;

    private Chapter chapter;
    private int progress;
    private int foldStep;
    private bool foldedWrong;
    private int interrogationStep;
    private int witnessQuestionCount;
    private bool drinkSelected;

    private readonly HashSet<string> localFlags = new HashSet<string>();
    private readonly HashSet<string> shownChapterChoices = new HashSet<string>();
    private readonly HashSet<int> askedWitnessQuestions = new HashSet<int>();
    private readonly List<string> memories = new List<string>();
    private readonly List<string> facts = new List<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindObjectOfType<StarHillDemoGame>() != null)
        {
            return;
        }

        GameObject host = new GameObject("StarHill Demo Runtime");
        DontDestroyOnLoad(host);
        host.AddComponent<StarHillDemoGame>();
    }

    private void Start()
    {
        NativeRouteTracker.Reset();
        BuildInterface();
        SetChapter(Chapter.Prologue);
    }

    private void BuildInterface()
    {
        uiFont = Font.CreateDynamicFontFromOSFont(
            new[] { "Malgun Gothic", "맑은 고딕", "Arial" },
            20);

        if (uiFont == null)
        {
            uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        EnsureEventSystem();

        GameObject canvasObject = new GameObject(
            "StarHill Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(Image));

        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        root = canvasObject.GetComponent<RectTransform>();
        Stretch(root);
        canvasObject.GetComponent<Image>().color = AppBackground;

        RectTransform topRoot = CreatePanel(
            "Top Bar",
            root,
            TopBarColor,
            new Vector2(0f, 0.9f),
            new Vector2(1f, 1f));

        locationText = CreateText(
            "Location",
            topRoot,
            "",
            30,
            FontStyle.Bold,
            Color.white,
            TextAnchor.MiddleLeft);
        SetRect(locationText.rectTransform, new Vector2(0.03f, 0.15f), new Vector2(0.27f, 0.92f));

        questText = CreateText(
            "Quest",
            topRoot,
            "",
            23,
            FontStyle.Normal,
            new Color32(230, 233, 238, 255),
            TextAnchor.MiddleLeft);
        SetRect(questText.rectTransform, new Vector2(0.29f, 0.14f), new Vector2(0.76f, 0.9f));

        progressText = CreateText(
            "Progress",
            topRoot,
            "",
            22,
            FontStyle.Bold,
            new Color32(247, 215, 124, 255),
            TextAnchor.MiddleRight);
        SetRect(progressText.rectTransform, new Vector2(0.78f, 0.14f), new Vector2(0.97f, 0.9f));

        sceneRoot = CreatePanel(
            "Scene",
            root,
            new Color32(45, 49, 58, 255),
            new Vector2(0.02f, 0.25f),
            new Vector2(0.71f, 0.88f));

        sideRoot = CreatePanel(
            "Side Records",
            root,
            PanelAltColor,
            new Vector2(0.73f, 0.25f),
            new Vector2(0.98f, 0.88f));

        BuildSidePanel();

        dialogueRoot = CreatePanel(
            "Dialogue",
            root,
            PanelColor,
            new Vector2(0.02f, 0.03f),
            new Vector2(0.98f, 0.22f));

        speakerText = CreateText(
            "Speaker",
            dialogueRoot,
            "",
            27,
            FontStyle.Bold,
            InkColor,
            TextAnchor.UpperLeft);
        SetRect(speakerText.rectTransform, new Vector2(0.03f, 0.68f), new Vector2(0.62f, 0.93f));

        bodyText = CreateText(
            "Body",
            dialogueRoot,
            "",
            23,
            FontStyle.Normal,
            InkColor,
            TextAnchor.UpperLeft);
        bodyText.lineSpacing = 1.12f;
        SetRect(bodyText.rectTransform, new Vector2(0.03f, 0.08f), new Vector2(0.64f, 0.68f));

        choiceRoot = CreateRect(
            "Choices",
            dialogueRoot,
            new Vector2(0.67f, 0.08f),
            new Vector2(0.98f, 0.92f));

        VerticalLayoutGroup choiceLayout = choiceRoot.gameObject.AddComponent<VerticalLayoutGroup>();
        choiceLayout.spacing = 9f;
        choiceLayout.childControlWidth = true;
        choiceLayout.childControlHeight = true;
        choiceLayout.childForceExpandWidth = true;
        choiceLayout.childForceExpandHeight = false;
    }

    private void BuildSidePanel()
    {
        Text memoryTitle = CreateText(
            "Memory Title",
            sideRoot,
            "기억 기록",
            24,
            FontStyle.Bold,
            InkColor,
            TextAnchor.UpperLeft);
        SetRect(memoryTitle.rectTransform, new Vector2(0.08f, 0.88f), new Vector2(0.92f, 0.97f));

        memoryText = CreateText(
            "Memory List",
            sideRoot,
            "",
            20,
            FontStyle.Normal,
            InkColor,
            TextAnchor.UpperLeft);
        memoryText.lineSpacing = 1.08f;
        SetRect(memoryText.rectTransform, new Vector2(0.08f, 0.58f), new Vector2(0.92f, 0.87f));

        Text routeTitle = CreateText(
            "Route Title",
            sideRoot,
            "선택 성향",
            24,
            FontStyle.Bold,
            InkColor,
            TextAnchor.UpperLeft);
        SetRect(routeTitle.rectTransform, new Vector2(0.08f, 0.48f), new Vector2(0.92f, 0.57f));

        routeText = CreateText(
            "Route Scores",
            sideRoot,
            "",
            19,
            FontStyle.Normal,
            InkColor,
            TextAnchor.UpperLeft);
        routeText.lineSpacing = 1.08f;
        SetRect(routeText.rectTransform, new Vector2(0.08f, 0.31f), new Vector2(0.92f, 0.48f));

        Text factTitle = CreateText(
            "Fact Title",
            sideRoot,
            "심문 기록",
            24,
            FontStyle.Bold,
            InkColor,
            TextAnchor.UpperLeft);
        SetRect(factTitle.rectTransform, new Vector2(0.08f, 0.21f), new Vector2(0.92f, 0.3f));

        factText = CreateText(
            "Fact List",
            sideRoot,
            "",
            18,
            FontStyle.Normal,
            InkColor,
            TextAnchor.UpperLeft);
        factText.lineSpacing = 1.05f;
        SetRect(factText.rectTransform, new Vector2(0.08f, 0.05f), new Vector2(0.92f, 0.21f));

        RefreshRecords();
    }

    private void SetChapter(Chapter next)
    {
        chapter = next;
        localFlags.Clear();
        ClearChoices();
        ClearScene();

        switch (chapter)
        {
            case Chapter.Prologue:
                SetHud("가온의 방", "방 안의 이상한 점을 확인하라.");
                DrawRoom();
                ShowDialogue("한별이 돌아온 날", "한별이 죽은 지 49일째 밤.\n가온은 죽은 한별이 방 안에 서 있다는 사실보다, 자신이 놀라지 않는다는 사실을 먼저 알아차린다.");
                break;
            case Chapter.Stationery:
                SetHud("폐업한 문구점", "문구점 앞에서 종이별의 단서를 찾아라.");
                DrawStationery();
                ShowDialogue("한별", "여기부터 보자.\n네가 잊은 데가 아니라, 네가 버린 데.");
                break;
            case Chapter.Convenience:
                drinkSelected = false;
                SetHud("편의점 앞 의자", "한별이 좋아하던 음료를 골라라.");
                DrawConvenience();
                ShowDialogue("한별", "냉장고 쪽.\n내가 자주 고르던 거, 아직 기억나?");
                break;
            case Chapter.Memorial:
                interrogationStep = 0;
                SetHud("학교 복도", "사라진 추모 공간의 흔적을 조사하라.");
                DrawMemorial();
                ShowDialogue("가온", "여기였어.\n한별이 사진이 붙어 있던 자리.");
                break;
            case Chapter.Witness:
                witnessQuestionCount = 0;
                askedWitnessQuestions.Clear();
                SetHud("학교 뒤편 계단", "한별의 마지막 며칠을 재구성하라.");
                DrawWitness();
                ShowDialogue("증인 친구", "이제 와서 뭘 알고 싶은데?");
                PresentWitnessQuestions();
                break;
            case Chapter.DemoEnd:
                SetHud("DEMO END", "한별의 마지막 연락을 확인하라.");
                DrawEnding();
                ShowDialogue("기억 기록", "가온은 한별의 죽음을 잊은 것이 아니었다.\n기억들이 하나의 결론에 도달하지 못하도록 잘라놓았을 뿐이었다.");
                AddAction("처음부터 다시", delegate { RestartDemo(); });
                break;
        }

        RefreshRecords();
    }

    private void RestartDemo()
    {
        progress = 0;
        foldStep = 0;
        foldedWrong = false;
        interrogationStep = 0;
        witnessQuestionCount = 0;
        drinkSelected = false;
        memories.Clear();
        facts.Clear();
        shownChapterChoices.Clear();
        askedWitnessQuestions.Clear();
        NativeRouteTracker.Reset();
        SetChapter(Chapter.Prologue);
    }

    private void SetHud(string location, string quest)
    {
        locationText.text = location;
        questText.text = quest;
        progressText.text = "진행도 " + progress + "/4";
    }

    private void RefreshRecords()
    {
        progressText.text = "진행도 " + progress + "/4";

        if (memories.Count == 0)
        {
            memoryText.text = "아직 연결된 기억 없음";
        }
        else
        {
            memoryText.text = "· " + string.Join("\n· ", memories.ToArray());
        }

        int judgment = NativeRouteTracker.GetScore(StoryStance.Judgment);
        int recovery = NativeRouteTracker.GetScore(StoryStance.Recovery);
        int avoidance = NativeRouteTracker.GetScore(StoryStance.Avoidance);
        int facing = NativeRouteTracker.GetScore(StoryStance.Facing);
        int total = judgment + recovery + avoidance + facing;

        string dominant = total == 0 ? "아직 없음" : StanceName(NativeRouteTracker.GetDominant());
        routeText.text =
            "심판 수용 " + judgment + "\n" +
            "회복 수용 " + recovery + "\n" +
            "회피 " + avoidance + "\n" +
            "직면 " + facing + "\n" +
            "현재 결: " + dominant;

        if (facts.Count == 0)
        {
            factText.text = "아직 없음";
        }
        else
        {
            factText.text = "· " + string.Join("\n· ", facts.ToArray());
        }
    }

    private string StanceName(StoryStance stance)
    {
        switch (stance)
        {
            case StoryStance.Judgment:
                return "심판 수용";
            case StoryStance.Recovery:
                return "회복 수용";
            case StoryStance.Avoidance:
                return "회피";
            case StoryStance.Facing:
                return "직면";
            default:
                return "미정";
        }
    }

    private void ShowDialogue(string speaker, string body)
    {
        speakerText.text = speaker;
        bodyText.text = body;
    }

    private void ShowSystem(string body)
    {
        ShowDialogue("기억 기록", body);
    }

    private void AddMemory(string memory)
    {
        if (!memories.Contains(memory))
        {
            memories.Add(memory);
            RefreshRecords();
        }
    }

    private void AddFact(string fact)
    {
        if (!facts.Contains(fact))
        {
            facts.Add(fact);
            RefreshRecords();
        }
    }

    private void Mark(string flag)
    {
        localFlags.Add(flag);

        switch (chapter)
        {
            case Chapter.Prologue:
                CheckPrologueReady();
                break;
            case Chapter.Stationery:
                CheckStationeryReady();
                break;
            case Chapter.Convenience:
                CheckConvenienceReady();
                break;
            case Chapter.Memorial:
                CheckMemorialReady();
                break;
        }
    }

    private bool HasAll(params string[] flags)
    {
        for (int i = 0; i < flags.Length; i++)
        {
            if (!localFlags.Contains(flags[i]))
            {
                return false;
            }
        }

        return true;
    }

    private void CheckPrologueReady()
    {
        if (!HasAll("jar", "phone", "calendar", "window") || shownChapterChoices.Contains("prologue"))
        {
            return;
        }

        shownChapterChoices.Add("prologue");
        ClearChoices();
        ShowDialogue("한별", "같이 좀 돌아다니자.\n\n가온: 어디를?\n\n한별: 네가 버린 데들.\n\n가온: 잊은 데들이 아니라?\n\n한별: 응. 버린 데들.");
        AddAction("한별을 따라 집 밖으로 나간다", delegate
        {
            ShowSystem("메인 퀘스트가 등록되었습니다.\n한별이 데려가는 장소를 조사하라.\n진행도: 0/4");
            SetChapter(Chapter.Stationery);
        });
    }

    private void CheckStationeryReady()
    {
        if (!HasAll("notice", "wrapper", "postcard", "paper") || shownChapterChoices.Contains("stationery"))
        {
            return;
        }

        shownChapterChoices.Add("stationery");
        PresentStationeryChoice();
    }

    private void CheckConvenienceReady()
    {
        if (!HasAll("drink", "receipt") || shownChapterChoices.Contains("convenience"))
        {
            return;
        }

        shownChapterChoices.Add("convenience");
        PresentConvenienceChoice();
    }

    private void CheckMemorialReady()
    {
        if (!HasAll("tape", "flower", "postit", "exam") || shownChapterChoices.Contains("memorial"))
        {
            return;
        }

        shownChapterChoices.Add("memorial");
        StartInterrogation();
    }

    private void DrawRoom()
    {
        SetSceneColor(new Color32(35, 39, 52, 255));
        AddArtRect("Floor", new Color32(72, 67, 60, 255), 0f, 0f, 1f, 0.2f);
        AddArtRect("Wall", new Color32(46, 51, 65, 255), 0f, 0.2f, 1f, 0.8f);
        AddArtRect("Desk", new Color32(122, 92, 63, 255), 0.08f, 0.1f, 0.34f, 0.18f);
        AddArtRect("Calendar", new Color32(225, 222, 209, 255), 0.12f, 0.55f, 0.16f, 0.2f);
        AddArtText("49", 38, Color.white, 0.13f, 0.59f, 0.14f, 0.1f, TextAnchor.MiddleCenter);
        AddArtRect("Window", new Color32(16, 27, 45, 255), 0.68f, 0.42f, 0.21f, 0.32f);
        AddArtText("별빛 없는 창", 22, new Color32(170, 195, 210, 255), 0.69f, 0.55f, 0.19f, 0.08f, TextAnchor.MiddleCenter);
        AddArtRect("Phone", new Color32(25, 27, 32, 255), 0.26f, 0.2f, 0.09f, 0.06f);
        AddArtRect("Jar", new Color32(179, 210, 217, 160), 0.13f, 0.22f, 0.08f, 0.12f);
        AddArtText("★ ★", 24, new Color32(247, 211, 96, 255), 0.125f, 0.24f, 0.09f, 0.07f, TextAnchor.MiddleCenter);
        AddArtText("한별", 34, new Color32(230, 232, 238, 180), 0.5f, 0.39f, 0.12f, 0.14f, TextAnchor.MiddleCenter);

        AddHotspot("작은 유리병", 0.11f, 0.32f, 0.14f, 0.08f, delegate
        {
            ShowDialogue("작은 유리병", "가온: 왜 아직도 이게 여기 있지.\n\n한별: 네가 안 버렸으니까.\n\n가온: 버릴 이유도 없었어.\n\n한별: 가지고 있을 이유는 기억나?");
            Mark("jar");
        });

        AddHotspot("뒤집힌 휴대전화", 0.24f, 0.29f, 0.17f, 0.08f, delegate
        {
            ShowDialogue("뒤집힌 휴대전화", "가온은 화면을 켜지 않는다.\n\n가온: 볼 건 없어.\n\n한별: 아직은 그렇겠지.");
            Mark("phone");
        });

        AddHotspot("달력", 0.12f, 0.76f, 0.16f, 0.08f, delegate
        {
            ShowDialogue("달력", "동그라미 친 날짜에서 49일이 지났다.\n한별이 죽은 날은 기억난다. 그 뒤의 날들도 기억난다.\n그 밤만 끊겨 있다.");
            Mark("calendar");
        });

        AddHotspot("창문", 0.67f, 0.76f, 0.22f, 0.08f, delegate
        {
            ShowDialogue("창문", "창문에는 가온의 얼굴만 비친다.\n한별의 모습은 없다.\n가온은 놀라지 않는다. 한별이 죽었다는 사실은 이미 알고 있기 때문이다.");
            Mark("window");
        });
    }

    private void DrawStationery()
    {
        SetSceneColor(new Color32(52, 54, 54, 255));
        AddArtRect("Street", new Color32(66, 70, 67, 255), 0f, 0f, 1f, 0.24f);
        AddArtRect("Storefront", new Color32(126, 131, 130, 255), 0.14f, 0.22f, 0.72f, 0.58f);
        AddArtRect("Shutter", new Color32(86, 94, 98, 255), 0.18f, 0.28f, 0.64f, 0.38f);
        for (int i = 0; i < 7; i++)
        {
            AddArtRect("Shutter Line " + i, new Color32(63, 70, 73, 255), 0.18f, 0.3f + i * 0.05f, 0.64f, 0.01f);
        }
        AddArtRect("Lease Paper", new Color32(236, 235, 225, 255), 0.56f, 0.49f, 0.16f, 0.12f);
        AddArtText("임대 문의", 22, InkColor, 0.56f, 0.51f, 0.16f, 0.07f, TextAnchor.MiddleCenter);
        AddArtRect("Postcard", new Color32(79, 137, 156, 255), 0.28f, 0.5f, 0.13f, 0.08f);
        AddArtText("바다", 22, Color.white, 0.28f, 0.51f, 0.13f, 0.05f, TextAnchor.MiddleCenter);
        AddArtRect("Wrapper", new Color32(37, 48, 83, 255), 0.36f, 0.16f, 0.1f, 0.07f);
        AddArtText("★", 25, new Color32(248, 212, 97, 255), 0.38f, 0.16f, 0.06f, 0.06f, TextAnchor.MiddleCenter);
        AddArtText("문구점", 32, new Color32(241, 225, 158, 255), 0.39f, 0.68f, 0.21f, 0.08f, TextAnchor.MiddleCenter);

        AddHotspot("폐업 안내문", 0.55f, 0.62f, 0.18f, 0.08f, delegate
        {
            ShowDialogue("폐업 안내문", "가온: 언제 문을 닫았지.\n\n한별: 우리가 마지막으로 왔을 때는 열려 있었어.");
            Mark("notice");
        });

        AddHotspot("별무늬 포장지", 0.31f, 0.24f, 0.18f, 0.08f, delegate
        {
            ShowDialogue("별무늬 포장지", "가온은 무의식적으로 포장지를 집어 든다.\n\n한별: 너는 항상 별무늬 있는 걸 골랐어.\n\n가온: 네 이름 때문에?\n\n한별: 이제야 하나 기억했네.");
            Mark("wrapper");
        });

        AddHotspot("빛바랜 바다 엽서", 0.25f, 0.6f, 0.21f, 0.08f, delegate
        {
            ShowDialogue("바다 엽서", "접힌 종이 안쪽에서 어릴 때의 글씨가 겹쳐 보인다.\n\n한별이랑 여름방학 때 바다 가게 해주세요.");
            Mark("postcard");
        });

        AddHotspot("종이별 펼치기", 0.44f, 0.24f, 0.18f, 0.08f, delegate { BeginPaperFold(); });
    }

    private void BeginPaperFold()
    {
        if (localFlags.Contains("paper"))
        {
            ShowDialogue("종이별", "이미 펼친 종이별이다.\n접힌 자국은 다시 원래대로 돌아가지 않는다.");
            return;
        }

        foldStep = 0;
        foldedWrong = false;
        ShowDialogue("종이별", "작은 종이별이 손끝에서 버틴다.\n접힌 부분을 하나씩 눌러 펼친다.");
        PresentFoldChoices();
    }

    private void PresentFoldChoices()
    {
        ClearChoices();
        AddAction("왼쪽 접힌 부분", delegate { HandleFold("left"); });
        AddAction("오른쪽 접힌 부분", delegate { HandleFold("right"); });
        AddAction("아래 접힌 부분", delegate { HandleFold("bottom"); });
    }

    private void HandleFold(string fold)
    {
        string[] expected = { "left", "right", "bottom" };
        if (foldStep < expected.Length && fold != expected[foldStep])
        {
            foldedWrong = true;
        }

        foldStep++;
        if (foldStep >= expected.Length)
        {
            ClearChoices();
            string reaction = foldedWrong
                ? "한별: 여전히 펼치는 건 못하네.\n\n가온: 내가 접은 거라며.\n\n한별: 접는 건 잘했어. 펼치는 걸 못했지."
                : "한별: 오늘은 덜 구겼네.\n\n가온: 원래도 이렇게 했어?\n\n한별: 접는 건 네가 더 잘했어.";

            ShowDialogue("종이별", reaction);
            Mark("paper");
            return;
        }

        ShowDialogue("종이별", "종이별의 접힌 면 하나가 풀렸다.\n종이는 작고, 손끝은 지나치게 조심스럽다.");
        PresentFoldChoices();
    }

    private void PresentStationeryChoice()
    {
        ShowDialogue("한별", "나랑 바다에 가고 싶었나 봐.");
        ClearChoices();
        AddChoice(new ChoiceSpec("어렸으니까.", StoryStance.Avoidance, delegate
        {
            ShowDialogue("가온", "어렸으니까.\n그땐 그런 말을 쉽게 했어.");
            CompleteStationery();
        }));
        AddChoice(new ChoiceSpec("기억은 안 나.", StoryStance.Avoidance, delegate
        {
            ShowDialogue("가온", "기억은 안 나.\n문장은 남아 있는데, 그때의 마음은 잘려 나간 것 같다.");
            CompleteStationery();
        }));
        AddChoice(new ChoiceSpec("갔으면 좋았겠네.", StoryStance.Facing, delegate
        {
            ShowDialogue("가온", "갔으면 좋았겠네.\n갈 수 있었던 시간이 있었다는 게, 지금은 더 선명하다.");
            CompleteStationery();
        }));
    }

    private void CompleteStationery()
    {
        AddMemory("별무늬 색종이");
        progress = Math.Max(progress, 1);
        RefreshRecords();
        ClearChoices();
        ShowSystem("기억 조각을 확인했습니다.\n별무늬 색종이\n\n장소 조사 진행도: 1/4\n다음 퀘스트: 한별이 좋아하던 음료를 찾아라.");
        AddAction("편의점으로 이동", delegate { SetChapter(Chapter.Convenience); });
    }

    private void DrawConvenience()
    {
        SetSceneColor(new Color32(38, 48, 55, 255));
        AddArtRect("Night Road", new Color32(35, 38, 42, 255), 0f, 0f, 1f, 0.24f);
        AddArtRect("Convenience Wall", new Color32(232, 235, 228, 255), 0.09f, 0.24f, 0.82f, 0.58f);
        AddArtRect("Store Sign", new Color32(42, 118, 127, 255), 0.09f, 0.74f, 0.82f, 0.08f);
        AddArtText("24 편의점", 30, Color.white, 0.34f, 0.745f, 0.28f, 0.07f, TextAnchor.MiddleCenter);
        AddArtRect("Fridge", new Color32(177, 205, 212, 255), 0.18f, 0.33f, 0.38f, 0.34f);
        AddArtRect("Chair", new Color32(92, 105, 91, 255), 0.66f, 0.24f, 0.17f, 0.09f);
        AddArtRect("Table", new Color32(114, 93, 70, 255), 0.65f, 0.36f, 0.14f, 0.05f);
        AddArtText("1+1", 24, new Color32(206, 67, 67, 255), 0.42f, 0.61f, 0.1f, 0.06f, TextAnchor.MiddleCenter);

        AddHotspot("딸기우유", 0.2f, 0.56f, 0.14f, 0.08f, delegate { PickDrink("딸기우유", false); });
        AddHotspot("캔커피", 0.36f, 0.56f, 0.14f, 0.08f, delegate { PickDrink("캔커피", false); });
        AddHotspot("초코우유", 0.2f, 0.43f, 0.14f, 0.08f, delegate { PickDrink("초코우유", true); });
        AddHotspot("이온음료", 0.36f, 0.43f, 0.14f, 0.08f, delegate { PickDrink("이온음료", false); });
        AddHotspot("결제 기록", 0.65f, 0.46f, 0.16f, 0.08f, delegate { InspectReceipt(); });
    }

    private void PickDrink(string drinkName, bool isHanbyeolDrink)
    {
        drinkSelected = true;
        Mark("drink");

        if (isHanbyeolDrink)
        {
            ShowDialogue("초코우유", "한별: 기억하네.\n\n가온: 행사 중이었어.\n\n한별: 행사하는 건 그것만이 아닌데.");
        }
        else
        {
            ShowDialogue(drinkName, "한별: 그것도 네가 좋아하던 거야.\n\n가온은 손에 든 음료를 내려놓지 못한다.");
        }
    }

    private void InspectReceipt()
    {
        if (!drinkSelected)
        {
            ShowDialogue("결제 기록", "냉장고 문에 비친 한별이 특정 음료 앞에서 멈춰 있다.\n먼저 음료를 골라야 할 것 같다.");
            return;
        }

        ShowDialogue("휴대전화 결제 기록", "한별의 장례식 사흘 뒤.\n\n컵라면 2개\n음료 2개\n\n차린: 그날 네가 웃었어. 내가 국물을 옷에 쏟았을 때.");
        Mark("receipt");
    }

    private void PresentConvenienceChoice()
    {
        ClearChoices();
        ShowDialogue("차린", "웃을 수도 있지.\n살아 있잖아.");
        AddChoice(new ChoiceSpec("그게 그렇게 간단해?", StoryStance.Facing, delegate
        {
            ShowDialogue("가온", "그게 그렇게 간단해?\n\n한별: 웃었구나.\n\n가온: 웃으면 안 됐어?\n\n한별: 아직은 모르겠어.");
            CompleteConvenience();
        }));
        AddChoice(new ChoiceSpec("맞아. 웃을 수도 있지.", StoryStance.Recovery, delegate
        {
            ShowDialogue("가온", "맞아. 웃을 수도 있지.\n그 말이 편해서인지, 맞아서인지 구분되지 않는다.");
            CompleteConvenience();
        }));
        AddChoice(new ChoiceSpec("기억 안 나.", StoryStance.Avoidance, delegate
        {
            ShowDialogue("가온", "기억 안 나.\n\n차린은 더 묻지 않는다. 그 다정함이 오히려 오래 남는다.");
            CompleteConvenience();
        }));
    }

    private void CompleteConvenience()
    {
        AddMemory("장례식 사흘 뒤의 결제 기록");
        progress = Math.Max(progress, 2);
        RefreshRecords();
        ClearChoices();
        ShowSystem("기억 조각을 확인했습니다.\n장례식 사흘 뒤의 결제 기록\n\n장소 조사 진행도: 2/4\n다음 퀘스트: 학교 복도에 남아 있는 흔적을 찾아라.");
        AddAction("학교 복도로 이동", delegate { SetChapter(Chapter.Memorial); });
    }

    private void DrawMemorial()
    {
        SetSceneColor(new Color32(57, 61, 65, 255));
        AddArtRect("Corridor Floor", new Color32(93, 91, 86, 255), 0f, 0f, 1f, 0.22f);
        AddArtRect("Wall", new Color32(205, 207, 202, 255), 0f, 0.22f, 1f, 0.68f);
        AddArtRect("Board", new Color32(88, 111, 101, 255), 0.18f, 0.46f, 0.42f, 0.25f);
        AddArtRect("Exam Schedule", new Color32(248, 245, 229, 255), 0.65f, 0.48f, 0.16f, 0.2f);
        AddArtText("중간고사", 22, InkColor, 0.655f, 0.6f, 0.15f, 0.06f, TextAnchor.MiddleCenter);
        AddArtRect("Tape Mark 1", new Color32(190, 184, 165, 255), 0.27f, 0.65f, 0.05f, 0.015f);
        AddArtRect("Tape Mark 2", new Color32(190, 184, 165, 255), 0.46f, 0.65f, 0.05f, 0.015f);
        AddArtRect("Trash", new Color32(78, 83, 84, 255), 0.72f, 0.18f, 0.08f, 0.15f);
        AddArtRect("Flower", new Color32(219, 216, 194, 255), 0.21f, 0.2f, 0.08f, 0.04f);
        AddArtText("추모 공간의 잔상", 34, new Color32(85, 91, 101, 170), 0.28f, 0.34f, 0.36f, 0.08f, TextAnchor.MiddleCenter);

        AddHotspot("테이프 자국", 0.24f, 0.68f, 0.18f, 0.08f, delegate
        {
            ShowDialogue("테이프 자국", "49일 전에는 한별의 사진이 붙어 있었다.\n사진의 모서리만큼 벽지가 덜 바랬다.");
            Mark("tape");
        });

        AddHotspot("마른 꽃잎", 0.17f, 0.27f, 0.16f, 0.08f, delegate
        {
            ShowDialogue("마른 꽃잎", "화분 아래에 하얀 국화 잎이 말라붙어 있다.\n그때의 꽃은 사라졌고, 냄새만 기억의 가장자리에서 남아 있다.");
            Mark("flower");
        });

        AddHotspot("접힌 포스트잇", 0.69f, 0.33f, 0.17f, 0.08f, delegate
        {
            ShowDialogue("접힌 포스트잇", "쓰레기통 안쪽에 구겨진 포스트잇이 있다.\n내용은 비어 있거나, 잉크가 번져 읽을 수 없다.\n가온은 그날 아무것도 쓰지 않았다.");
            Mark("postit");
        });

        AddHotspot("시험 일정표", 0.64f, 0.69f, 0.18f, 0.08f, delegate
        {
            ShowDialogue("시험 일정표", "추모 공간 바로 옆에 중간고사 일정이 붙어 있었다.\n한별의 죽음과 시험 일정이 같은 벽에 있었다.");
            Mark("exam");
        });
    }

    private void StartInterrogation()
    {
        ClearChoices();
        ShowDialogue("도윤", "몇 가지만 물어봐도 돼?\n\n가온: 안 된다고 하면 안 물어볼 거야?\n\n도윤: 대답하기 싫다는 뜻으로 받아들이면 되나?");
        AddAction("도윤의 질문에 답한다", delegate { PresentInterrogationQuestion(); });
    }

    private void PresentInterrogationQuestion()
    {
        ClearChoices();

        if (interrogationStep == 0)
        {
            ShowDialogue("도윤", "장례식에서 울지 않은 건 맞지?");
            AddChoice(new ChoiceSpec("맞아.", StoryStance.Judgment, delegate
            {
                AddFact("장례식에서 울지 않음");
                ShowDialogue("도윤", "인정하는군.");
                NextInterrogation();
            }));
            AddChoice(new ChoiceSpec("그게 왜 중요해?", StoryStance.Facing, delegate
            {
                AddFact("장례식에서 울지 않음");
                ShowDialogue("도윤", "중요하지 않다면 대답하기 어려울 이유도 없겠지.");
                NextInterrogation();
            }));
            AddChoice(new ChoiceSpec("침묵한다.", StoryStance.Avoidance, delegate
            {
                AddFact("장례식에서 울지 않음");
                ShowDialogue("도윤", "대답하지 않는 것도 대답이야.");
                NextInterrogation();
            }));
            return;
        }

        if (interrogationStep == 1)
        {
            ShowDialogue("도윤", "다음 날 학교에 나왔고, 급식도 먹었지.\n그날 네 자리는 비어 있지 않았어.");
            AddChoice(new ChoiceSpec("학교에 오면 안 됐어?", StoryStance.Facing, delegate
            {
                AddFact("다음 날 등교");
                AddFact("급식 섭취");
                ShowDialogue("도윤", "나는 오면 안 된다고 말하지 않았어. 네가 아무렇지 않았다는 방향을 보고 있을 뿐이야.");
                NextInterrogation();
            }));
            AddChoice(new ChoiceSpec("내가 잘못한 게 맞아.", StoryStance.Judgment, delegate
            {
                AddFact("다음 날 등교");
                AddFact("급식 섭취");
                ShowDialogue("도윤", "그럼 무엇을 잘못했는지도 말할 수 있겠네.");
                NextInterrogation();
            }));
            AddChoice(new ChoiceSpec("기억 안 나.", StoryStance.Avoidance, delegate
            {
                AddFact("다음 날 등교");
                AddFact("급식 섭취");
                ShowDialogue("도윤", "기억나지 않는다는 말은 편리하지.");
                NextInterrogation();
            }));
            return;
        }

        if (interrogationStep == 2)
        {
            ShowDialogue("도윤", "시험도 봤고, 차린이랑 웃었어.\n아직 죄라고 말하지 않았어. 사실을 확인하고 있을 뿐이야.");
            AddChoice(new ChoiceSpec("내가 울었으면 만족했어?", StoryStance.Facing, delegate
            {
                AddFact("시험 응시");
                AddFact("차린과 웃음");
                ShowDialogue("도윤", "적어도 네가 아무렇지도 않았다는 증거 하나는 사라졌겠지.");
                NextInterrogation();
            }));
            AddChoice(new ChoiceSpec("맞아. 내가 이상했어.", StoryStance.Judgment, delegate
            {
                AddFact("시험 응시");
                AddFact("차린과 웃음");
                ShowDialogue("도윤", "이상했다는 말로 끝낼 일이 아니야.");
                NextInterrogation();
            }));
            AddChoice(new ChoiceSpec("더 대답하지 않는다.", StoryStance.Avoidance, delegate
            {
                AddFact("시험 응시");
                AddFact("차린과 웃음");
                ShowDialogue("도윤", "침묵까지 포함해서, 네 행동들은 같은 방향을 가리키고 있어.");
                NextInterrogation();
            }));
        }
    }

    private void NextInterrogation()
    {
        interrogationStep++;
        ClearChoices();

        if (interrogationStep < 3)
        {
            AddAction("다음 질문", delegate { PresentInterrogationQuestion(); });
            return;
        }

        ShowDialogue("도윤", "죽고 나서도 슬프지 않았다면,\n살아 있을 때는 얼마나 귀찮았을까.\n\n차린: 웃었다고 해서 한별이를 잊은 건 아니잖아.\n\n도윤: 나는 잊었다고 말하지 않았어. 한별이를 어떻게 생각했는지 묻고 있는 거야.");
        AddFact("도윤의 추론: 현재의 태도로 과거의 동기를 판단함");
        AddAction("심문을 끝낸다", delegate { CompleteMemorial(); });
    }

    private void CompleteMemorial()
    {
        AddMemory("비어 있는 포스트잇");
        progress = Math.Max(progress, 3);
        RefreshRecords();
        ClearChoices();
        ShowSystem("기억 조각을 확인했습니다.\n비어 있는 포스트잇\n\n장소 조사 진행도: 3/4\n다음 퀘스트: 한별의 마지막 며칠을 알고 있는 친구를 찾아라.");
        AddAction("학교 뒤편 계단으로 이동", delegate { SetChapter(Chapter.Witness); });
    }

    private void DrawWitness()
    {
        SetSceneColor(new Color32(44, 51, 53, 255));
        AddArtRect("Back Wall", new Color32(75, 83, 84, 255), 0f, 0.24f, 1f, 0.66f);
        AddArtRect("Steps 1", new Color32(102, 104, 97, 255), 0.08f, 0.14f, 0.84f, 0.08f);
        AddArtRect("Steps 2", new Color32(118, 119, 110, 255), 0.12f, 0.24f, 0.78f, 0.08f);
        AddArtRect("Steps 3", new Color32(134, 134, 124, 255), 0.16f, 0.34f, 0.7f, 0.08f);
        AddArtRect("Rail", new Color32(44, 46, 48, 255), 0.18f, 0.48f, 0.63f, 0.025f);
        AddArtText("증인", 32, new Color32(230, 232, 229, 230), 0.45f, 0.48f, 0.14f, 0.1f, TextAnchor.MiddleCenter);
        AddArtText("한별의 마지막 며칠", 32, new Color32(218, 174, 67, 220), 0.27f, 0.73f, 0.44f, 0.08f, TextAnchor.MiddleCenter);
    }

    private void PresentWitnessQuestions()
    {
        ClearChoices();

        AddWitnessQuestion(0, "한별이는 죽기 전에 어떻게 지냈어?");
        AddWitnessQuestion(1, "도윤도 한별이 상태를 알고 있었어?");
        AddWitnessQuestion(2, "왜 나한테 아무 말도 하지 않았어?");
        AddWitnessQuestion(3, "한별이는 마지막으로 누구를 만나려고 했어?");
        AddWitnessQuestion(4, "나도 다른 애들과 똑같았어?");
    }

    private void AddWitnessQuestion(int index, string label)
    {
        if (askedWitnessQuestions.Contains(index))
        {
            return;
        }

        AddAction(label, delegate { AskWitnessQuestion(index); });
    }

    private void AskWitnessQuestion(int index)
    {
        askedWitnessQuestions.Add(index);
        witnessQuestionCount++;

        string response;
        switch (index)
        {
            case 0:
                response = "증인 친구: 나도 봤어. 한별이가 괜찮지 않은 거.\n수업 끝나고도 복도에 오래 앉아 있었고, 대답이 늦어졌어.";
                break;
            case 1:
                response = "증인 친구: 도윤이도 알고 있었어.\n한별이가 수업 빠지고 복도에 앉아 있던 날, 상담실 가라고 했어.\n그런데 정말 갔는지는 확인하지 않았지.";
                AddFact("도윤도 이상 징후를 봄");
                break;
            case 2:
                response = "증인 친구: 말하면 네가 감당해야 할 것 같았어.\n그리고 나도 같이 끌려 들어갈 것 같았어. 그래서 모른 척했어.";
                break;
            case 3:
                response = "증인 친구: 마지막으로 기다린 건 너였어.\n그 말은 내가 대신 만들어낸 게 아니야.";
                break;
            default:
                response = "가온: 그럼 나만 그런 건 아니네.\n\n증인 친구: 그 말로 도망치지 마.";
                NativeRouteTracker.Record(StoryStance.Avoidance);
                RefreshRecords();
                break;
        }

        if (witnessQuestionCount >= 3)
        {
            response += "\n\n증인 친구: 모두 조금씩 모른 척했어.\n그런데 마지막으로 한별이가 기다린 건 너였잖아.\n\n가온: 무슨 말이야?\n\n증인 친구: 정말 기억 안 나?";
            ShowDialogue("증인 친구", response);
            ClearChoices();
            AddAction("휴대전화의 오래된 통화 기록을 확인한다", delegate { OpenCallLog(); });
            return;
        }

        ShowDialogue("증인 친구", response);
        PresentWitnessQuestions();
    }

    private void OpenCallLog()
    {
        ClearChoices();
        ClearScene();
        SetSceneColor(new Color32(25, 29, 35, 255));
        AddArtRect("Phone Body", new Color32(17, 19, 23, 255), 0.3f, 0.09f, 0.4f, 0.78f);
        AddArtRect("Phone Screen", new Color32(238, 241, 235, 255), 0.33f, 0.16f, 0.34f, 0.64f);
        AddArtText("통화 기록", 30, InkColor, 0.37f, 0.7f, 0.26f, 0.08f, TextAnchor.MiddleCenter);
        AddArtRect("Call Row", new Color32(222, 224, 219, 255), 0.36f, 0.47f, 0.28f, 0.13f);
        AddArtText("한별\n49일 전 오후 10시 43분\n부재중 전화", 22, InkColor, 0.37f, 0.475f, 0.26f, 0.115f, TextAnchor.MiddleCenter);

        ShowDialogue("휴대전화", "오래된 통화 기록이 열렸다.\n한 항목만 화면 한가운데에서 떨어지지 않는다.");
        AddHotspot("한별\n오후 10시 43분", 0.36f, 0.61f, 0.28f, 0.09f, delegate { InspectMissedCall(); });
    }

    private void InspectMissedCall()
    {
        AddMemory("오후 10시 43분");
        progress = Math.Max(progress, 4);
        RefreshRecords();
        ClearChoices();
        ShowDialogue("한별", "이제 하나는 기억났네.\n\n가온: 내가 이걸 봤어?\n\n한별은 대답하지 않는다.\n자동차 소리와 휴대전화 진동음이 아주 짧게 겹친다.");
        AddAction("새로운 메인 퀘스트 확인", delegate { PresentLockedQuest(); });
    }

    private void PresentLockedQuest()
    {
        ClearChoices();
        ShowSystem("새로운 메인 퀘스트가 등록되었습니다.\n한별의 마지막 연락을 확인하라.\n\n잠금 상태: 본편에서 계속");
        AddAction("DEMO END", delegate { SetChapter(Chapter.DemoEnd); });
    }

    private void DrawEnding()
    {
        SetSceneColor(new Color32(21, 25, 31, 255));
        AddArtText("『별이 보이는 언덕』", 52, new Color32(245, 230, 176, 255), 0.22f, 0.55f, 0.56f, 0.12f, TextAnchor.MiddleCenter);
        AddArtText("DEMO END", 34, Color.white, 0.38f, 0.42f, 0.24f, 0.08f, TextAnchor.MiddleCenter);
        AddArtText("괜찮지 않게 해주세요", 28, new Color32(210, 218, 220, 255), 0.3f, 0.3f, 0.4f, 0.08f, TextAnchor.MiddleCenter);
    }

    private void AddChoice(ChoiceSpec choice)
    {
        Button button = CreateChoiceButton(choice.Label, ChoiceColor);
        button.onClick.AddListener(delegate
        {
            if (choice.Stance.HasValue)
            {
                NativeRouteTracker.Record(choice.Stance.Value);
                RefreshRecords();
            }

            choice.OnSelected();
        });
    }

    private void AddAction(string label, Action action)
    {
        Button button = CreateChoiceButton(label, ActionColor);
        button.onClick.AddListener(delegate { action(); });
    }

    private Button CreateChoiceButton(string label, Color color)
    {
        GameObject buttonObject = new GameObject("Choice - " + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        buttonObject.transform.SetParent(choiceRoot, false);

        Image image = buttonObject.GetComponent<Image>();
        image.color = color;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Lighten(color, 0.13f);
        colors.pressedColor = Darken(color, 0.12f);
        colors.selectedColor = Lighten(color, 0.08f);
        colors.colorMultiplier = 1f;
        button.colors = colors;

        LayoutElement layoutElement = buttonObject.GetComponent<LayoutElement>();
        layoutElement.preferredHeight = 48f;
        layoutElement.minHeight = 44f;

        Text labelText = CreateText("Label", buttonObject.transform, label, 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        labelText.resizeTextForBestFit = true;
        labelText.resizeTextMinSize = 14;
        labelText.resizeTextMaxSize = 20;
        labelText.raycastTarget = false;
        Stretch(labelText.rectTransform, 16f, 4f, 16f, 4f);

        return button;
    }

    private void AddHotspot(string label, float x, float y, float width, float height, Action action)
    {
        RectTransform rect = CreateRect("Hotspot - " + label, sceneRoot, new Vector2(x, y), new Vector2(x + width, y + height));
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = HotspotColor;

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = HotspotColor;
        colors.highlightedColor = new Color32(246, 207, 100, 235);
        colors.pressedColor = new Color32(183, 139, 48, 235);
        colors.selectedColor = colors.highlightedColor;
        colors.colorMultiplier = 1f;
        button.colors = colors;
        button.onClick.AddListener(delegate { action(); });

        Text labelText = CreateText("Hotspot Label", rect, label, 19, FontStyle.Bold, InkColor, TextAnchor.MiddleCenter);
        labelText.resizeTextForBestFit = true;
        labelText.resizeTextMinSize = 12;
        labelText.resizeTextMaxSize = 19;
        labelText.raycastTarget = false;
        Stretch(labelText.rectTransform, 5f, 2f, 5f, 2f);
    }

    private void SetSceneColor(Color color)
    {
        Image image = sceneRoot.GetComponent<Image>();
        if (image != null)
        {
            image.color = color;
        }
    }

    private void AddArtRect(string name, Color color, float x, float y, float width, float height)
    {
        RectTransform rect = CreateRect(name, sceneRoot, new Vector2(x, y), new Vector2(x + width, y + height));
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
    }

    private void AddArtText(string value, int size, Color color, float x, float y, float width, float height, TextAnchor anchor)
    {
        Text text = CreateText("Art Text", sceneRoot, value, size, FontStyle.Bold, color, anchor);
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 12;
        text.resizeTextMaxSize = size;
        SetRect(text.rectTransform, new Vector2(x, y), new Vector2(x + width, y + height));
    }

    private RectTransform CreatePanel(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax)
    {
        RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return rect;
    }

    private RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);

        RectTransform rect = gameObject.GetComponent<RectTransform>();
        SetRect(rect, anchorMin, anchorMax);
        return rect;
    }

    private Text CreateText(string name, Transform parent, string value, int size, FontStyle style, Color color, TextAnchor anchor)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);

        Text text = textObject.GetComponent<Text>();
        text.font = uiFont;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = anchor;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.supportRichText = false;
        text.raycastTarget = false;
        return text;
    }

    private void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.localScale = Vector3.one;
    }

    private void Stretch(RectTransform rect)
    {
        Stretch(rect, 0f, 0f, 0f, 0f);
    }

    private void Stretch(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
        rect.localScale = Vector3.one;
    }

    private void ClearChoices()
    {
        ClearChildren(choiceRoot);
    }

    private void ClearScene()
    {
        ClearChildren(sceneRoot);
    }

    private void ClearChildren(RectTransform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            GameObject child = parent.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }

    private void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(eventSystem);
    }

    private Color Lighten(Color color, float amount)
    {
        return new Color(
            Mathf.Clamp01(color.r + amount),
            Mathf.Clamp01(color.g + amount),
            Mathf.Clamp01(color.b + amount),
            color.a);
    }

    private Color Darken(Color color, float amount)
    {
        return new Color(
            Mathf.Clamp01(color.r - amount),
            Mathf.Clamp01(color.g - amount),
            Mathf.Clamp01(color.b - amount),
            color.a);
    }
}
