using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Il2CppSystem;
using TheOtherRoles.MetaContext;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheOtherRoles.Modules
{
    public class PlayManager : MonoBehaviour
    {
        static PlayManager() => ClassInjector.RegisterTypeInIl2Cpp<PlayManager>();
        public static MainMenuManager MainMenu;
        private MetaScreen myScreen = null;

        public static void Open(MainMenuManager mainMenu)
        {
            MainMenu = mainMenu;

            var obj = Helpers.CreateObject<PlayManager>("HowToPlay", Camera.main.transform, new Vector3(0, 0, -30f));
            TransitionFade.Instance.DoTransitionFade(null!, obj.gameObject, () => { mainMenu.mainMenuUI.SetActive(false); }, () => { obj.OnShown(); });
        }

        static private List<(string translationKey, string displayKey, Color32 color)> Teams = new()
        {
            ("lobbyInfoImpostor", "Impostor", Palette.ImpostorRed),
            ("lobbyInfoCrewmate", "Crewmate", Palette.CrewmateBlue),
            ("roleIntroNeutral", "Neutral", new Color32(76, 84, 78, 255)),
            ("madmate", "Madmate", Palette.ImpostorRed)
        };

        static public GUIContext GenerateContext()
        {
            var gui = TORGUIContextEngine.API;
            List<GUIContext> inner = new();
            var holder = new VerticalContextsHolder(GUIAlignment.Left, inner) { FixedWidth = 4.5f };

            var attr = new TextAttributes(gui.GetAttribute(AttributeParams.StandardBoldLeft)) { FontSize = new(1.1f) };
            var headerAttr = new TextAttributes(gui.GetAttribute(AttributeParams.StandardLeft)) { FontSize = new(1.4f) };
            var detailTitleAttr = new TextAttributes(gui.GetAttribute(AttributeParams.StandardBaredBoldLeft)) { FontSize = new(1.8f) };
            var detailDetailAttr = new TextAttributes(gui.GetAttribute(AttributeParams.StandardBaredLeft)) { FontSize = new(1.5f), Size = new(5f, 6f) };
            var groupAttr = new TextAttributes(gui.GetAttribute(AttributeParams.StandardBoldLeft)) { FontSize = new(2.2f) };
            var vMargin = gui.HorizontalMargin(0.12f);
            var tabMargin = gui.HorizontalMargin(0.25f);

            foreach (var team in Teams)
            {
                inner.Add(gui.Text(GUIAlignment.Left, groupAttr, gui.ColorTextComponent(team.color, gui.LocalizedTextComponent(team.translationKey))));
                inner.Add(gui.RawText(GUIAlignment.Left, headerAttr, ModTranslation.getString("howToPlay" + team.displayKey)));
                inner.Add(gui.VerticalMargin(0.2f));
            }

            return new GUIScrollView(GUIAlignment.Center, new(7f, 4.2f), holder) { ScrollerTag = "howToPlayViewer", WithMask = true };
        }

        public void OnShown()
        {
            var gui = TORGUIContextEngine.API;
            gameObject.SetActive(true);
            myScreen.SetContext(new VerticalContextsHolder(GUIAlignment.Left, new TORGUIText(GUIAlignment.Left, gui.GetAttribute(AttributeAsset.OblongHeader), new TranslateTextComponent("modHowToPlay")), GenerateContext(), gui.VerticalMargin(0.15f)) { FixedWidth = 9f }, out _);
        }

        protected void Close()
        {
            TransitionFade.Instance.DoTransitionFade(gameObject, null!, () => MainMenu?.mainMenuUI.SetActive(true), () => GameObject.Destroy(gameObject));
        }

        public void Awake()
        {
            if (MainMenu != null)
            {
                var backBlackPrefab = MainMenu.playerCustomizationPrefab.transform.GetChild(1);
                GameObject.Instantiate(backBlackPrefab.gameObject, transform);
                var backGroundPrefab = MainMenu.playerCustomizationPrefab.transform.GetChild(2);
                var backGround = GameObject.Instantiate(backGroundPrefab.gameObject, transform);
                GameObject.Destroy(backGround.transform.GetChild(2).gameObject);

                var closeButtonPrefab = MainMenu.playerCustomizationPrefab.transform.GetChild(0).GetChild(0);
                var closeButton = GameObject.Instantiate(closeButtonPrefab.gameObject, transform);
                GameObject.Destroy(closeButton.GetComponent<AspectPosition>());
                var button = closeButton.GetComponent<PassiveButton>();
                button.gameObject.SetActive(true);
                button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                button.OnClick.AddListener((System.Action)(() => Close()));
                button.gameObject.SetAsUIAspectContent(AspectPosition.EdgeAlignments.LeftTop, new(0.4f, 0.4f, -50f));
            }
            myScreen = Helpers.CreateObject<MetaScreen>("Screen", transform, new Vector3(0, -0.1f, -10f));
            myScreen.SetBorder(new(9f, 5.5f));
        }
    }
}
