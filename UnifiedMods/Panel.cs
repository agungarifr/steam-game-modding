using System;
using System.Collections.Generic;
using System.Globalization;
using Il2CppInterop.Runtime;
using LongYinPreferences;
using MelonLoader;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[assembly: MelonInfo(typeof(LongYinControls.ModPanel), "Long Yin Mod Settings", "1.0.0", "Long Yin Mods")]

namespace LongYinControls;

public sealed partial class ModPanel : MelonMod
{
    static readonly Color Surface = new(.08f,.11f,.14f,.99f), Tile = new(.18f,.24f,.28f,1),
        Active = new(.10f,.37f,.31f,1);
    readonly List<Action> refresh = new();
    volatile bool repaint;
    readonly List<Action> paintSwitches = new();
    Font font;
    GameObject canvas;
    Text message;
    RectTransform content;
    float offset;
    RectTransform root, canvasRect, dragBar;
    MelonPreferences_Entry<float> savedX, savedY;
    Vector2 relativePosition, grabOffset;
    bool dragging;

    public override void OnInitializeMelon()
    {
        EventCalendar.Install(HarmonyInstance);
        AutoBattle.Install(HarmonyInstance);
        EmeiBonus.Install(HarmonyInstance);
        BreakthroughChoices.Install(HarmonyInstance);
        AuctionRestock.Install(HarmonyInstance);
        NpcUnlimited.Install(HarmonyInstance);
    }

    static float Relative(float value) => float.IsFinite(value) ? Mathf.Clamp(value,-1f,1f) : 0f;

    void FinishDrag()
    {
        dragging = false;
        if (savedX.Value == relativePosition.x && savedY.Value == relativePosition.y) return;
        savedX.Value = relativePosition.x;
        savedY.Value = relativePosition.y;
        Prefs.Category.SaveToFile(false);
    }

    void HidePanel()
    {
        if (dragging) FinishDrag();
        canvas.SetActive(false);
    }

    void CenterPanel()
    {
        relativePosition = Vector2.zero;
        root.anchoredPosition = Vector2.zero;
        FinishDrag();
    }

    void UpdatePosition()
    {
        // The panel pivots and anchors at the canvas centre. +/-1 puts its edge
        // against the corresponding screen edge, including after a resize.
        var size = canvasRect.rect.size;
        if (size.x <= 0 || size.y <= 0) return;
        var travel = Vector2.Max(Vector2.zero,(size - root.rect.size) * .5f);
        var position = Vector2.Scale(relativePosition,travel);
        root.anchoredPosition = position;

        var mouse = (Vector2)Input.mousePosition;
        if (Input.GetMouseButtonDown(0) && RectTransformUtility.RectangleContainsScreenPoint(dragBar,mouse,null)
            && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,mouse,null,out var press)) {
            grabOffset = position - press;
            dragging = true;
        }
        if (!dragging) return;
        if (!Application.isFocused || (!Input.GetMouseButton(0) && !Input.GetMouseButtonUp(0))) {
            FinishDrag();
            return;
        }
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,mouse,null,out var pointer)) {
            var target = pointer + grabOffset;
            relativePosition = new Vector2(travel.x > 0 ? Relative(target.x / travel.x) : 0f,
                travel.y > 0 ? Relative(target.y / travel.y) : 0f);
            root.anchoredPosition = Vector2.Scale(relativePosition,travel);
        }
        if (Input.GetMouseButtonUp(0)) FinishDrag();
    }

    static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name,new[] { Il2CppType.Of<RectTransform>() }).GetComponent<RectTransform>();
        rect.SetParent(parent,false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0,1);
        rect.anchoredPosition = PanelMetrics.Layout(x,-y);
        rect.sizeDelta = PanelMetrics.Layout(w,h);
        return rect;
    }

    Text Label(Transform parent,string value,float x,float y,float w,float h,int? size=null)
    {
        var label = Box(parent,"Label",x,y,w,h).gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = size ?? PanelMetrics.Control;
        label.alignment = TextAnchor.MiddleLeft;
        label.raycastTarget = false;
        label.text = value;
        return label;
    }

    Button ActionButton(Transform parent,string value,float x,float y,float w,float h,Action action,out Text label)
    {
        var box = Box(parent,value,x,y,w,h);
        var bg = box.gameObject.AddComponent<Image>();
        bg.color = Tile;
        var button = box.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener((UnityAction)action);
        label = Label(box,value,0,0,w,h);
        label.alignment = TextAnchor.MiddleCenter;
        return button;
    }

    static string Show(float number) => number.ToString("G",CultureInfo.InvariantCulture);

    void AddNumber(RectTransform row, Prefs.Number setting,float y)
    {
        Label(row,setting.Label,16,y,220,32);
        var box = Box(row,setting.Key,246,y,130,32);
        var bg = box.gameObject.AddComponent<Image>();
        bg.color = Surface;
        var field = box.gameObject.AddComponent<InputField>();
        field.targetGraphic = bg;
        field.textComponent = Label(box,"",8,0,114,32);
        field.contentType = setting.Integral ? InputField.ContentType.IntegerNumber : InputField.ContentType.DecimalNumber;
        field.characterLimit = 12;
        field.text = Show(setting.Value);
        string bounds = Show(setting.Min)+"–"+Show(setting.Max);
        Label(row,bounds+"   ·   Default "+Show(setting.Default),390,y,265,32,PanelMetrics.Detail);
        ActionButton(row,"Reset",655,y,80,32,() => {
            setting.Value = setting.Default;
            field.text = Show(setting.Value);
            Prefs.Category.SaveToFile(false);
            message.text = "";
        },out _);
        field.onEndEdit.AddListener((UnityAction<string>)(input => {
            bool valid = float.TryParse(input.Replace(',','.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,out float value) && float.IsFinite(value) &&
                value >= setting.Min && value <= setting.Max && (!setting.Integral || value == MathF.Truncate(value));
            if (valid) {
                setting.Value = value;
                Prefs.Category.SaveToFile(false);
            }
            message.text = valid ? "" : "Masukkan "+setting.Label+" dalam rentang "+bounds+".";
            field.text = Show(setting.Value);
        }));
        refresh.Add(() => {
            if (!field.isFocused && field.text != Show(setting.Value)) field.text = Show(setting.Value);
        });
    }

    void Row(string key,string title,params Prefs.Number[] values)
    {
        bool weather = key == "MapWeatherVisuals";
        float height = 52 + 42 * values.Length + (weather ? 26 : 0);
        var row = Box(content,title,0,offset,752,height);
        row.gameObject.AddComponent<Image>().color = new Color(.13f,.18f,.21f,1);
        Label(row,title,16,6,420,36,PanelMetrics.Section);
        if (weather) Label(row,"Partikel yang dimatikan di aset level3 tetap tersembunyi.",16,42,700,26,PanelMetrics.Detail);
        var enabled = Prefs.Switch(key);
        var button = ActionButton(row,"Aktif",625,8,110,34,() => {
            enabled.Value = !enabled.Value;
            Prefs.Category.SaveToFile(false);
        },out var status);
        Button open = null;
        if (key == "StatEditor")
            open = ActionButton(row,"Buka editor",456,8,150,34,() => {
                if (!enabled.Value) return;
                HidePanel();
                var command = Prefs.EditorCommand;
                command.Value = true;
                command.Value = false;
            },out _);
        void Paint() {
            status.text = enabled.Value ? "Aktif" : "Mati";
            button.targetGraphic.color = enabled.Value ? Active : Tile;
            if (open) open.interactable = enabled.Value;
        }
        Paint();
        paintSwitches.Add(Paint);
        enabled.OnEntryValueChanged.Subscribe((_,__) => repaint = true);
        for (int i=0;i<values.Length;i++) AddNumber(row,values[i],48+i*42);
        offset += height+6;
    }

    void Build()
    {
        font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        canvas = new GameObject("Long Yin Mod Settings",new[] { Il2CppType.Of<RectTransform>() });
        Object.DontDestroyOnLoad(canvas);
        var overlay = canvas.AddComponent<Canvas>();
        overlay.renderMode = RenderMode.ScreenSpaceOverlay;
        overlay.sortingOrder = 31100;
        var scaler = canvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280,720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        canvas.AddComponent<GraphicRaycaster>();
        canvasRect = canvas.GetComponent<RectTransform>();
        root = Box(canvasRect,"Pengaturan",0,0,800,580);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f,.5f);
        root.gameObject.AddComponent<Image>().color = Surface;
        savedX = Prefs.Entry("PanelPositionX",0f);
        savedY = Prefs.Entry("PanelPositionY",0f);
        relativePosition = new Vector2(Relative(savedX.Value),Relative(savedY.Value));
        dragBar = Box(root,"Area geser",0,0,490,60);
        Label(dragBar,"Pengaturan mod",24,8,460,46,PanelMetrics.Title);
        ActionButton(root,"Ke tengah",500,14,128,34,CenterPanel,out _);
        ActionButton(root,$"Tutup  [{PanelShortcut.Label}]",640,14,136,34,HidePanel,out _);
        var view = Box(root,"Daftar mod",24,64,752,466);
        view.gameObject.AddComponent<Image>().color = Surface;
        view.gameObject.AddComponent<RectMask2D>();
        content = Box(view,"Isi",0,0,752,0);
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = view;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 32;
        message = Label(root,"",24,536,752,32,PanelMetrics.Detail);
        Row("AutoBattle","Auto Battle");
        Row("EasyAffinity","Easy Affinity",Prefs.Favor);
        Row("BreakthroughChoices","Pilihan breakthrough",Prefs.ChoiceCards);
        Row("EmeiBonus","Emei Bonus for All");
        Row("ExploreMapReveal","Explore Map Reveal");
        Row("StatEditor","Stat Editor");
        Row("ManualPatience","Manual Patience",Prefs.Reading,Prefs.ReadDays);
        Row("MapWeatherVisuals","Map Weather Visuals Off");
        Row("NpcMartialLessons","NPC Martial Lessons",Prefs.Lessons);
        Row("NpcUnlimited","Unlimited Guidance/Teaching",Prefs.NpcUses);
        Row("PlayerAcupointGuard","Player Acupoint Guard",Prefs.Interval);
        Row("PracticeExcellent","Practice Excellent",Prefs.Hits,Prefs.PracticeScore,Prefs.PracticeDays);
        Row("SectManualExp","Sect Manual EXP");
        Row("UnremittingBreakthrough","Unremitting Breakthrough",Prefs.Mode,Prefs.Score,Prefs.BreakDays);
        Row("AuctionRestock","Auction Restock",Prefs.AuctionRestock);
        AddEventSection();
        content.sizeDelta = PanelMetrics.Layout(752,offset-6);

        Prefs.Category.SaveToFile(false);
    }

    public override void OnUpdate()
    {
        BreakthroughChoices.OnScreenResize();
        if (PanelShortcut.Pressed()) {
            if (!canvas) Build();
            else if (canvas.activeSelf) HidePanel();
            else { canvas.SetActive(true); nextEventRefresh = 0; }
        }
        if (!canvas || !canvas.activeSelf) return;
        if (Input.GetKeyDown(KeyCode.F8) && Prefs.Switch("StatEditor").Value) {
            HidePanel();
            return;
        }
        UpdatePosition();
        if (repaint) {
            repaint = false;
            foreach (var paint in paintSwitches) paint();
        }
        foreach (var sync in refresh) sync();
    }
}
