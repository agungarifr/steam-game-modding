using LongYinPreferences;
using System;
using System.Globalization;
using Il2Cpp;
using Il2CppInterop.Runtime;
using MelonLoader;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[assembly: MelonInfo(typeof(LongYinStats.InGameEditor), "Long Yin Stat Editor", "1.2.0", "Stat Editor")]

namespace LongYinStats;

public sealed class InGameEditor : MelonMod
{
    private static MelonPreferences_Entry<bool> toggle;
    private static bool Enabled => toggle.Value;

    static readonly Color Panel = new(.075f,.10f,.12f,.99f), Tile = new(.15f,.20f,.22f,1),
        Accent = new(.12f,.34f,.32f,1), Ink = new(.94f,.95f,.92f,1);
    static readonly string[] Tabs = {"Tempur", "Pertahanan", "Vital", "Keterampilan", "Kuda"};
    readonly Text[] rows = new Text[10], values = new Text[10];
    readonly Button[] rowButtons = new Button[10], tabs = new Button[Tabs.Length];
    GameObject canvas, panel;
    RectTransform window, titleBar;
    Button pageButton;
    bool openedOnPage, dragging;
    Vector2 dragOffset;
    Font font;
    Text heading, selected, draft, feedback;
    string input = "";
    int group, index;
    IntPtr owner;
    float refreshAt;
    bool failed;

    private bool openRequested;
    public override void OnInitializeMelon()
    {
        toggle = Prefs.Switch("StatEditor");
        Prefs.EditorCommand.OnEntryValueChanged.Subscribe((_, open) => { if (open && Enabled) openRequested = true; });
    }

    static RectTransform Node(string name, Transform parent, float x, float y, float w, float h)
    {
        var obj = new GameObject(name, new[] {Il2CppType.Of<RectTransform>()});
        var rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = PanelMetrics.Layout(x,-y);
        rect.sizeDelta = PanelMetrics.Layout(w,h);
        return rect;
    }

    Text Label(Transform parent, string value, float x, float y, float w, float h)
    {
        var text = Node("Label",parent,x,y,w,h).gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = PanelMetrics.EditorTitle;
        text.color = Ink;
        text.alignment = TextAnchor.MiddleLeft;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    Button MakeButton(Transform parent, string value, float x, float y, float w, float h, Action action, out Text label)
    {
        var rect = Node(value,parent,x,y,w,h);
        var bg = rect.gameObject.AddComponent<Image>();
        bg.color = Tile;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener((UnityAction)action);
        label = Label(rect,value,10,0,w-20,h);
        label.alignment = TextAnchor.MiddleCenter;
        return button;
    }

    void Build()
    {
        font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        canvas = new GameObject("Long Yin Stat Editor", new[] {Il2CppType.Of<RectTransform>()});
        Object.DontDestroyOnLoad(canvas);
        var overlay = canvas.AddComponent<Canvas>();
        overlay.renderMode = RenderMode.ScreenSpaceOverlay;
        overlay.sortingOrder = 31000;
        var scaler = canvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280,720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        canvas.AddComponent<GraphicRaycaster>();
        var root = Node("Editor",canvas.transform,0,0,940,650);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f,.5f);
        root.anchoredPosition = Vector2.zero;
        window = root;
        panel = root.gameObject;
        panel.AddComponent<Image>().color = Panel;
        heading = Label(root,"Stat karakter",18,6,780,54);
        titleBar = heading.rectTransform;
        MakeButton(root,"Tutup",818,12,104,40,Toggle,out _);
        int tabStep = 910 / Tabs.Length;
        for (int i=0;i<Tabs.Length;i++) {
            int page = i;
            tabs[i] = MakeButton(root,Tabs[i],18+i*tabStep,66,tabStep-6,44,()=>Select(page,0),out _);
        }
        for (int i=0;i<rows.Length;i++) {
            int n=i;
            rowButtons[i]=MakeButton(root,"Stat "+i,18,124+i*44,520,40,()=>Select(group,n),out rows[i]);
            var row = rowButtons[i].transform;
            rows[i].rectTransform.sizeDelta = PanelMetrics.Layout(248,40);
            rows[i].alignment = TextAnchor.MiddleLeft;
            values[i] = Label(row,"",264,0,246,40);
            values[i].alignment = TextAnchor.MiddleRight;
        }
        selected = Label(root,"",558,124,364,80);
        draft = Label(root,"",558,208,364,44);
        string[] keys = {"7","8","9","4","5","6","1","2","3","+/-","0","."};
        for (int i=0;i<keys.Length;i++) {
            string key=keys[i];
            MakeButton(root,key,558+(i%3)*124,260+(i/3)*50,116,44,()=>Key(key),out _);
        }
        MakeButton(root,"Hapus digit",558,464,178,44,()=>Key("back"),out _);
        MakeButton(root,"Kosongkan",744,464,178,44,()=>Key("clear"),out _);
        MakeButton(root,"Terapkan",558,516,364,48,Apply,out _).targetGraphic.color=Accent;
        feedback=Label(root,"",18,572,904,68);
        panel.SetActive(false);
        LoggerInstance.Msg("Panel siap. Gunakan F8 atau tombol Stat Editor.");
    }

    bool HorseTab => group == LiveStats.Groups.Length;
    Stat[] CurrentGroup => HorseTab ? HorseStats.Fields : LiveStats.Groups[group];
    Stat Current => CurrentGroup[index];
    static string Format(float value) => value.ToString("0.###",CultureInfo.InvariantCulture);

    void Select(int page,int item)
    {
        group=page; index=item; input=""; feedback.text="";
        Refresh();
    }

    static HeroDetailController VisiblePage()
    {
        var page = HeroDetailController._instance;
        return page && page.heroDetailPanel && page.heroDetailPanel.activeInHierarchy ? page : null;
    }

    static HeroData CurrentHero()
    {
        var page = VisiblePage();
        return page ? LiveStats.Ready(page.nowShowHero) : LiveStats.Player();
    }

    void UpdatePageButton(HeroDetailController page)
    {
        if (page && (!pageButton || !pageButton.transform.IsChildOf(page.heroDetailPanel.transform))) {
            if (pageButton) Object.Destroy(pageButton.gameObject);
            var name = page.heroDetailPanel.transform.Find("Name");
            if (name) {
                pageButton = MakeButton(name,"Stat Editor",0,0,144,42,Toggle,out _);
                var rect = pageButton.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(.5f,1);
                rect.pivot = new Vector2(.5f,0);
                rect.anchoredPosition = PanelMetrics.Layout(0,6);
            }
        }
    }

    void MoveWindow()
    {
        var parent = canvas.GetComponent<RectTransform>();
        var mouse = (Vector2)Input.mousePosition;
        if (!Input.GetMouseButton(0)) dragging = false;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,mouse,null,out var pointer)) return;
        if (Input.GetMouseButtonDown(0) && RectTransformUtility.RectangleContainsScreenPoint(titleBar,mouse,null)) {
            dragOffset = window.anchoredPosition - pointer;
            dragging = true;
        }
        var position = dragging ? pointer + dragOffset : window.anchoredPosition;
        float limitX = Mathf.Max(0,(parent.rect.width-window.rect.width)/2);
        float limitY = Mathf.Max(0,(parent.rect.height-window.rect.height)/2);
        window.anchoredPosition = new Vector2(Mathf.Clamp(position.x,-limitX,limitX),Mathf.Clamp(position.y,-limitY,limitY));
    }

    void Toggle()
    {
        if (!Enabled) return;
        panel.SetActive(!panel.activeSelf);
        dragging=false;
        if (panel.activeSelf) { openedOnPage=VisiblePage(); owner=IntPtr.Zero; Select(group,index); }
    }

    void Refresh()
    {
        var hero = CurrentHero();
        var mount = HorseTab ? hero?.horse : null;
        var horse = mount?.horseData;
        IntPtr id = (HorseTab ? horse?.Pointer : hero?.Pointer) ?? IntPtr.Zero;
        if (id != owner) { owner=id; input=""; feedback.text=""; }
        if (HorseTab) heading.text = horse == null ? "Stat kuda" : "Stat kuda   /   "+mount.Name(false);
        else heading.text = hero == null ? "Stat karakter" : "Stat karakter   /   "+hero.heroName;
        for (int i=0;i<tabs.Length;i++) tabs[i].targetGraphic.color = i==group ? Accent : Tile;
        var stats = CurrentGroup;
        for (int i=0;i<rows.Length;i++) {
            bool visible=i<stats.Length;
            rowButtons[i].gameObject.SetActive(visible);
            if (!visible) continue;
            var stat = stats[i];
            rows[i].text = stat.Name;
            string displayValue = "";
            if (id != IntPtr.Zero) {
                float value = HorseTab ? HorseStats.Read(horse, stat) : LiveStats.Read(hero, stat);
                displayValue = Format(value) + stat.Unit;
                if (HorseTab && stat.Id == HorseStats.CurrentStamina)
                    displayValue += " / " + Format(horse.MaxPower());
            }
            values[i].text = displayValue;
            rowButtons[i].targetGraphic.color = i==index ? Accent : Tile;
        }
        selected.text=Current.Name+"\nTarget baru"+(Current.IsPercent ? " (%)" : "");
        draft.text=input.Length==0 ? "—" : input;
        if (hero==null) feedback.text="Muat slot dari menu game untuk membaca karakter.";
        else if (HorseTab && horse==null) feedback.text="Pasang tunggangan untuk mengedit stat kuda.";
        else if (feedback.text=="") feedback.text="Pilih stat dan isi target. Simpan lewat menu game setelah selesai.";
    }

    void Key(string key)
    {
        if (owner==IntPtr.Zero) return;
        if (key=="clear") input="";
        else if (key=="back") input=input.Length>0 ? input[..^1] : "";
        else if (key=="+/-") input=input.StartsWith("-") ? input[1..] : "-"+input;
        else if (key=="." && !input.Contains('.')) input = input=="" || input=="-" ? input+"0." : input+".";
        else if (key.Length==1 && char.IsDigit(key[0]) && input.Length<16) input+=key;
        draft.text=input.Length==0 ? "—" : input;
    }

    void Apply()
    {
        if (!Enabled) return;
        try {
            if (openedOnPage && !VisiblePage()) { panel.SetActive(false); return; }
            var hero=CurrentHero();
            var horse = HorseTab ? hero?.horse?.horseData : null;
            IntPtr id = (HorseTab ? horse?.Pointer : hero?.Pointer) ?? IntPtr.Zero;
            if (id==IntPtr.Zero || owner!=id) { Refresh(); return; }
            if (!float.TryParse(input,NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out float target)) {
                feedback.text="Isi target baru dulu."; return;
            }
            float actual=HorseTab ? HorseStats.Apply(horse,Current,target) : LiveStats.Apply(hero,Current,target);
            if (HorseTab) hero.heroDetailDirty = true;
            var page = VisiblePage();
            if (page && page.nowShowHero?.Pointer == hero.Pointer) page.FreshHeroDetail(false);
            feedback.text=$"{Current.Name} sekarang {Format(actual)}{Current.Unit}. Simpan lewat menu game.";
            input="";
            Refresh();
        } catch(Exception e) { feedback.text=e.Message; LoggerInstance.Warning(e.Message); }
    }

    public override void OnUpdate()
    {
        if (failed) return;
        if (!Enabled) {
            if (panel && panel.activeSelf) panel.SetActive(false);
            if (pageButton && pageButton.gameObject.activeSelf) pageButton.gameObject.SetActive(false);
            openRequested = false;
            return;
        }
        try {
            if (canvas==null) Build();
            var page = VisiblePage();
            UpdatePageButton(page);
            if (pageButton && !pageButton.gameObject.activeSelf) pageButton.gameObject.SetActive(true);
            if (openRequested) {
                openRequested = false;
                if (!panel.activeSelf) Toggle();
            }
            if (panel.activeSelf && openedOnPage && !page) panel.SetActive(false);
            if (panel.activeSelf && page) openedOnPage=true;
            if (panel.activeSelf && PanelShortcut.Pressed()) panel.SetActive(false);
            if (Input.GetKeyDown(KeyCode.F8)) Toggle();
            if (!panel.activeSelf) return;
            MoveWindow();
            foreach (char c in Input.inputString) {
                if (c=='\b') Key("back");
                else if (c=='\r' || c=='\n') Apply();
                else if (c=='-') Key("+/-");
                else if (c==',') Key(".");
                else if (c=='.' || char.IsDigit(c)) Key(c.ToString());
            }
            if (Time.unscaledTime>=refreshAt) {
                refreshAt=Time.unscaledTime+.35f;
                Refresh();
            }
        } catch(Exception e) {
            failed=true;
            if (canvas!=null) canvas.SetActive(false);
            LoggerInstance.Error(e);
        }
    }
}
