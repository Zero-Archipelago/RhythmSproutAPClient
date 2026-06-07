using System;
using System.Collections;
using System.IO;
using System.Linq;
using HarmonyLib;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.PlayerLoop;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace RhythmSproutAPClient;

[HarmonyPatch(typeof(TitleScreenUI))]
public class TitleScreenUIPatches
{
    [HarmonyPatch(nameof(TitleScreenUI.Start))]
    [HarmonyPostfix]
    public static void Start(TitleScreenUI __instance)
    {
        Time.timeScale = 1f;
        APConsole.Instance.Log("Welcome to Rhythm Sprout Archipelago!");
        VersionRoutine();
        ChangeAYSMenu(__instance);
    }
    
    [HarmonyPatch(nameof(TitleScreenUI.ToggleContinueButton))]
    [HarmonyPrefix]
    public static bool ToggleContinueButton(TitleScreenUI __instance) => false;

    [HarmonyPatch(nameof(TitleScreenUI.NewGame))]
    [HarmonyPrefix]
    public static bool NewGame(TitleScreenUI __instance, bool showAreYouSurePrompt)
    {
        __instance.mainButtonMenu.ActivateCanvas(false);
        __instance.areYouSureButtonMenu.ActivateCanvas(true);
        return false;
    }

    private static void VersionRoutine()
    {
        var demoVObj = Resources.FindObjectsOfTypeAll<GameObject>()
            .FirstOrDefault(go => go.name == "DemoV");
        if (!demoVObj) return;
        demoVObj.SetActive(true);
        demoVObj.GetComponentInChildren<TextMeshProUGUI>().text = $"APClient V{PluginMain.Version}";
    }

    private static void ChangeAYSMenu(TitleScreenUI __instance)
    {
        var menu = __instance.areYouSureButtonMenu;
        var root = menu.gameObject;
        
        menu.hasEntered = false;

        // ---------- UI ROOT ----------
        var bg = Utilities.FindNestedChild(root.transform, "ButtonImage [Color]");
        var title = bg.transform.parent.GetComponentInChildren<TextMeshProUGUI>();
        var noBtn = Utilities.FindNestedChild(root.transform, "BUTTON - NO");
        var yesBtn = Utilities.FindNestedChild(root.transform, "BUTTON - YES");

        SetupBackground(bg);

        // ---------- DECOR ----------
        CreateBg(bg, bg.transform.parent, "ServerBG", new Vector2(100f, 240f));
        CreateBg(bg, bg.transform.parent, "SlotBG", new Vector2(100f, 0f));
        CreateBg(bg, bg.transform.parent, "PasswordBG", new Vector2(100f, -240f));

        // ---------- TITLE ----------
        title.text = "Archipelago Login";
        title.GetComponent<Localize>().enabled = false;
        title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 380f);
        title.transform.localScale = Vector3.one * 1.5f;

        // ---------- BUTTON POSITION ----------
        SetupButton(noBtn, "Back", -300f);
        SetupButton(yesBtn, "Connect", -300f);

        // ---------- CUSTOM BUTTONS ----------
        var server = CreateButton(noBtn, root.transform, "BUTTON - SERVER", "Server",
            new Vector2(-200f, 180f));
        var slot = CreateButton(noBtn, root.transform, "BUTTON - SLOT", "Slot",
            new Vector2(-200f, 0f));
        var password = CreateButton(noBtn, root.transform, "BUTTON - PASSWORD", "Password",
            new Vector2(-200f, -180f));

        menu.buttons = menu.buttons.Concat([server, slot, password]).ToArray();
        menu.firstSelectedIndex = 0;
        
        // ---------- CLICK EVENTS ----------
        WireEvents(server, slot, password, yesBtn);
        
        // ---------- NAVIGATION----------
        SetupNavigation(server, slot, password, noBtn, yesBtn);
    }

    private static void SetupBackground(GameObject bg)
    {
        var rt = bg.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(1100f, 800f);
        bg.GetComponent<Image>().color = new Color32(0, 0, 0, 230);
    }
    
    private static void CreateBg(GameObject src, Transform parent, string name, Vector2 pos)
    {
        var obj = Object.Instantiate(src, parent);
        obj.name = name;

        var rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(800f, 60f);
        
        obj.GetComponent<Image>().color = new Color32(75, 75, 75, 230);
    }

    private static void SetupButton(GameObject btn, string text, float yOffset)
    {
        var rt = btn.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, yOffset);
        
        var tmp =  btn.GetComponentInChildren<TextMeshProUGUI>();
        tmp.text = text;
        tmp.GetComponent<Localize>().enabled = false;
    }
    
    private static MainUIButton CreateButton(GameObject src, Transform parent, string name, string label, Vector2 pos)
    {
        var obj = Object.Instantiate(src, parent);
        obj.name = name;

        var rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;

        var tmp = obj.GetComponentInChildren<TextMeshProUGUI>(true);
        tmp.text = label;
        tmp.GetComponent<Localize>().enabled = false;
        
        // RESET UNITY BUTTON
        var unityBtn = obj.GetComponentInChildren<Button>(true);
        unityBtn.onClick = new Button.ButtonClickedEvent();
        
        return obj.GetComponentInChildren<MainUIButton>(true);
    }

    private static void SetupNavigation(
        MainUIButton server,
        MainUIButton slot,
        MainUIButton password,
        GameObject noBtn,
        GameObject yesBtn)
    {
        var s = server.GetComponentInChildren<Button>();
        var sl = slot.GetComponentInChildren<Button>();
        var p = password.GetComponentInChildren<Button>();
        var n = noBtn.GetComponentInChildren<Button>();
        var y = yesBtn.GetComponentInChildren<Button>();

        ApplyNav(s, n, sl, n, y);
        ApplyNav(sl, s, p, n, y);
        ApplyNav(p, sl, n, n, y);
        
        ApplyNav(n, p, s, y, y);
        ApplyNav(y, p, s, n, n);
    }

    private static void ApplyNav(Button btn, Button up, Button down, Button left, Button right)
    {
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.Explicit;
        nav.selectOnUp = up;
        nav.selectOnDown = down;
        nav.selectOnLeft = left;
        nav.selectOnRight = right;
        btn.navigation = nav;
    }

    private static void WireEvents(MainUIButton server, MainUIButton slot, MainUIButton password, GameObject yesBtn)
    {
        var yes = yesBtn.GetComponentInChildren<Button>(true);
        yes.onClick = new Button.ButtonClickedEvent();
        yes.onClick.AddListener(() =>
        {
            // connect
        });
        
        server.GetComponentInChildren<Button>().onClick.AddListener(() =>
        {
            // url
        });
        
        slot.GetComponentInChildren<Button>().onClick.AddListener(() =>
        {
            // slot
        });
        
        password.GetComponentInChildren<Button>().onClick.AddListener(() =>
        {
            // password
        });
    }

    
    
    public class TinyLoginHandler : MonoBehaviour
{
    public bool isInputMode;
    public bool enteredInputMode;
    public bool hasKeyboard;
    public TextMeshProUGUI? SelectedField;

    public void InputModeInit(TextMeshProUGUI selectedField)
    {
        if (isInputMode)
            return;
        SelectedField = selectedField;
        if (SelectedField.text is "Slot" or "Password")
            SelectedField.text = "";
        isInputMode = true;
        enteredInputMode = true;
        EventSystem.current.sendNavigationEvents = false;
        PluginMain.logger?.LogInfo($"init, Input Mode: {isInputMode}");
    }

    private void CompleteInput()
    {
        if (!isInputMode)
            return;
        SelectedField = null;
        isInputMode = false;
        EventSystem.current.sendNavigationEvents = true;
        PluginMain.logger?.LogInfo($"complete, Input Mode: {isInputMode}");
    }

    private void ProcessInput(char c)
    {
        if (!isInputMode || SelectedField == null)
            return;
        if (c == '\b' && SelectedField.text.Length > 0)
            SelectedField.text = SelectedField.text[..^1];
        if (char.IsControl(c))
            return;
        SelectedField.text += c;
    }

    private void Update()
    {
        if (!hasKeyboard && Keyboard.current != null)
        {
            hasKeyboard = true;
            Keyboard.current.onTextInput += ProcessInput;
        }

        if (enteredInputMode)
        {
            enteredInputMode = false;
            return;
        }
        
        var keyboard = Keyboard.current;
        var pad = Gamepad.current;

        var submit =
            (keyboard?.enterKey.wasPressedThisFrame == true) ||
            (pad?.buttonSouth.wasPressedThisFrame == true);

        var cancel =
            (keyboard?.escapeKey.wasPressedThisFrame == true) ||
            (pad?.buttonEast.wasPressedThisFrame == true);

        if (!isInputMode || (!submit && !cancel))
            return;

        PluginMain.logger?.LogInfo("complete call");
        CompleteInput();
    }
}
}