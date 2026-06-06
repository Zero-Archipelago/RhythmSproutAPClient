using System;
using System.Collections;
using System.IO;
using System.Linq;
using HarmonyLib;
using I2.Loc;
using TMPro;
using UnityEngine;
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
    public static bool ToggleContinueButton(TitleScreenUI __instance)
    {
        return false;
    }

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
        if (demoVObj == null)
            return;
        demoVObj.SetActive(true);
        demoVObj.GetComponentInChildren<TextMeshProUGUI>().text = $"APClient V{PluginMain.Version}";
    }

    private static void ChangeAYSMenu(TitleScreenUI __instance)
    {
        var menu = __instance.areYouSureButtonMenu;
        var AYSRoot = menu.gameObject;
        
        menu.hasEntered = false;
        
        var BackgroundImage = Utilities.FindNestedChild(AYSRoot.transform, "ButtonImage [Color]")
            .GetComponent<RectTransform>();
        var BackgroudText = BackgroundImage.parent.GetComponentInChildren<TextMeshProUGUI>();
        var BackButton = Utilities.FindNestedChild(AYSRoot.transform, "BUTTON - NO");
        var ConfirmButton = Utilities.FindNestedChild(AYSRoot.transform, "BUTTON - YES");


        BackgroundImage.sizeDelta = new Vector2(1100f, 800f);

        BackgroudText.text = "Archipelago Login";
        BackgroudText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 380f);
        BackgroudText.transform.localScale = Vector3.one * 1.5f;

        BackButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(
            BackButton.GetComponent<RectTransform>().anchoredPosition.x, -300f);
        ConfirmButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(
            ConfirmButton.GetComponent<RectTransform>().anchoredPosition.x, -300f);

        var server = CloneButton(BackButton, AYSRoot.transform, "BUTTON - SERVER", "Server",
            new Vector2(-200f, 180f));
        var slot = CloneButton(BackButton, AYSRoot.transform, "BUTTON - SLOT", "Slot",
            new Vector2(-200f, 0f));
        var password = CloneButton(BackButton, AYSRoot.transform, "BUTTON - PASSWORD", "Password",
            new Vector2(-200f, -180f));

        var list = menu.buttons.ToList();
        list.Add(server);
        list.Add(slot);
        list.Add(password);
        menu.buttons = list.ToArray();
        
        server.onClickAfterAnimation?.RemoveAllListeners();
        slot.onClickAfterAnimation?.RemoveAllListeners();
        password.onClickAfterAnimation?.RemoveAllListeners();
        
        menu.firstSelectedIndex = 0;
        
        var serverBtn = server.GetComponentInChildren<Button>(true);
        var slotBtn = slot.GetComponentInChildren<Button>(true);
        var passwordBtn = password.GetComponentInChildren<Button>(true);

        var yesBtn = ConfirmButton.GetComponentInChildren<Button>(true);
        var noBtn = BackButton.GetComponentInChildren<Button>(true);
        
        var nav = serverBtn.navigation;
        nav.mode = Navigation.Mode.Explicit;
        nav.selectOnUp = noBtn;
        nav.selectOnDown = slotBtn;
        nav.selectOnLeft = noBtn;
        nav.selectOnRight = yesBtn;
        serverBtn.navigation = nav;

        nav = slotBtn.navigation;
        nav.mode = Navigation.Mode.Explicit;
        nav.selectOnUp = serverBtn;
        nav.selectOnDown = passwordBtn;
        nav.selectOnLeft = noBtn;
        nav.selectOnRight = yesBtn;
        slotBtn.navigation = nav;

        nav = passwordBtn.navigation;
        nav.mode = Navigation.Mode.Explicit;
        nav.selectOnUp = slotBtn;
        nav.selectOnDown = noBtn;
        nav.selectOnLeft = noBtn;
        nav.selectOnRight = yesBtn;
        passwordBtn.navigation = nav;
        
        nav = noBtn.navigation;
        nav.selectOnUp = passwordBtn;
        nav.selectOnDown = serverBtn;
        nav.selectOnLeft = yesBtn;
        nav.selectOnRight = yesBtn;
        noBtn.navigation = nav;
        
        nav = yesBtn.navigation;
        nav.selectOnUp = passwordBtn;
        nav.selectOnDown = serverBtn;
        nav.selectOnLeft = noBtn;
        nav.selectOnRight = noBtn;
        yesBtn.navigation = nav;
    }

    private static MainUIButton CloneButton(GameObject source, Transform parent, string name, string label, Vector2 pos)
    {
        var obj = Object.Instantiate(source, parent);
        obj.name = name;

        var rect = obj.GetComponent<RectTransform>();
        rect.anchoredPosition = pos;

        var tmp = obj.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
            tmp.text = label;
        
        return obj.GetComponentInChildren<MainUIButton>(true);
    }
}