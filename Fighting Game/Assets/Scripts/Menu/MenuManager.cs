using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
    [Header("メニュー")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private Button[] menuButtons;

    [Header("子メニュー")]
    [SerializeField] private GameObject[] childMenuPanels;

    [SerializeField] private GameObject attackCustomPanel;

    [Header("Input Actions")]
    [SerializeField] private InputActionReference menuAction;    //Menuボタン
    [SerializeField] private InputActionReference selectAction;
    [SerializeField] private InputActionReference decideAction;
    [SerializeField] private InputActionReference backAction;  // Bボタン

    [Header("選択色")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = Color.yellow;
    private float previousTimeScale = 1f;

    public bool openMenu;

    // 子メニューをMenuボタンから開いたか
    private bool openedFromMenuButton = false;

    private int selectedIndex = 0;
    private int lastY = 0;
    [SerializeField] private DummySettings dummySettings;   // Inspectorで登録

    private List<IChildMenu> childMenus = new List<IChildMenu>();


    void OnEnable()
    {
        Enable(menuAction);
        Enable(selectAction);
        Enable(decideAction);
        Enable(backAction);
    }

    void OnDisable()
    {
        Disable(menuAction);
        Disable(selectAction);
        Disable(decideAction);
        Disable(backAction);
    }

    static void Enable(InputActionReference r)
    {
        if (r != null) r.action.Enable();
    }

    static void Disable(InputActionReference r)
    {
        if (r != null) r.action.Disable();
    }

    void Start()
    {
        if (menuPanel != null)
            menuPanel.SetActive(false);

        if (dummySettings != null)
            childMenus.Add(dummySettings);


        RefreshSelection();
    }

    // メニューが開いていて、メニュー操作中か
    public bool IsMenuOpen
    {
        get
        {
            return menuPanel != null && menuPanel.activeSelf;
        }
    }

    void Update()
    {
        // Menuボタンでメニューを開閉
        if (Pressed(menuAction))
        {
            ToggleMenu();
        }

        // Menuが1つでも開いていればゲームを停止
        if (IsAnyMenuOpen())
        {
            if (Time.timeScale != 0f)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
        }
        else
        {
            if (Time.timeScale == 0f)
            {
                ResumeGameTime();
            }
        }

        // AttackCustom画面が開いている場合はMenuManagerの操作を行わない
        if (attackCustomPanel != null &&
            attackCustomPanel.activeInHierarchy)
        {
            return;
        }

        // Bボタンで親Menuに戻る
        if (Pressed(backAction))
        {
            if (menuPanel == null || !menuPanel.activeSelf)
                return;

            CloseActiveChildMenu();
            return;
        }

        if (IsChildMenuOpen()) return;

        // メニューが閉じている場合は操作しない
        if (menuPanel == null || !menuPanel.activeSelf) return;

        // ゲームパッドの十字キー入力
        Vector2 input = Vector2.zero;

        if (Gamepad.current != null)
        {
            input = Gamepad.current.dpad.ReadValue();
        }

        int y = input.y > 0.5f ? 1 :
                input.y < -0.5f ? -1 : 0;

        if (y != 0 && y != lastY)
        {
            MoveSelection(-y);
        }

        lastY = y;

        // Aボタンで決定
        if (Pressed(decideAction))
        {
            Decide();
        }
    }

    static bool Pressed(InputActionReference r)
    {
        return r != null &&
               r.action != null &&
               r.action.WasPressedThisFrame();
    }

    void ToggleMenu()
    {
        if (menuPanel == null) return;

        bool isOpening = !menuPanel.activeSelf;

        if (isOpening)
        {
            // Menuを開く前の時間倍率を保存
            previousTimeScale = Time.timeScale;

            // ゲームを停止
            Time.timeScale = 0f;

            // Menuボタンから開いた場合、子メニューをすべて閉じる
            CloseAllChildMenus();

            openedFromMenuButton = true;

            menuPanel.SetActive(true);
            openMenu = true;

            selectedIndex = 0;
            RefreshSelection();
        }
        else
        {
            menuPanel.SetActive(false);
            openMenu = false;

            ResumeGameTime();
        }
    }
    // セーブ完了後に親Menuを開く
    public void OpenMenuAfterSave()
    {
        if (menuPanel == null) return;

        // 子Menuをすべて閉じる
        CloseAllChildMenus();

        // 停止前の時間倍率を保存
        if (Time.timeScale != 0f)
            previousTimeScale = Time.timeScale;

        // ゲームを停止
        Time.timeScale = 0f;

        openedFromMenuButton = false;

        menuPanel.SetActive(true);
        openMenu = true;

        selectedIndex = 0;
        RefreshSelection();
    }
    void CloseAllChildMenus()
    {
        // 独自の閉じる処理を持つメニュー
        foreach (IChildMenu menu in childMenus)
        {
            if (menu != null && menu.IsOpen)
            {
                menu.CloseMenu();
            }
        }

        // 通常の子メニューパネル
        if (childMenuPanels != null)
        {
            foreach (GameObject panel in childMenuPanels)
            {
                if (panel != null)
                    panel.SetActive(false);
            }
        }
    }

    // 親Menu・子Menuのどれかが開いているか
    bool IsAnyMenuOpen()
    {
        if (menuPanel != null && menuPanel.activeInHierarchy)
            return true;

        if (IsChildMenuOpen())
            return true;

        foreach (IChildMenu menu in childMenus)
        {
            if (menu != null && menu.IsOpen)
                return true;
        }

        return false;
    }

    void MoveSelection(int direction)
    {
        if (menuButtons == null || menuButtons.Length == 0)
            return;

        selectedIndex =
            (selectedIndex + direction + menuButtons.Length)
            % menuButtons.Length;

        RefreshSelection();
    }

    void RefreshSelection()
    {
        if (menuButtons == null) return;

        for (int i = 0; i < menuButtons.Length; i++)
        {
            if (menuButtons[i] == null) continue;

            Image image = menuButtons[i].GetComponent<Image>();

            if (image != null)
            {
                image.color =
                    i == selectedIndex ? selectedColor : normalColor;
            }
        }
    }

    void Decide()
    {
        Debug.Log("Decide() が呼び出されました");

        if (menuButtons == null)
        {
            Debug.LogError("menuButtons が設定されていません");
            return;
        }

        if (selectedIndex < 0 || selectedIndex >= menuButtons.Length)
        {
            Debug.LogError("選択番号が範囲外です: " + selectedIndex);
            return;
        }

        Button button = menuButtons[selectedIndex];

        if (button == null)
        {
            Debug.LogError("選択中のボタンが未設定です");
            return;
        }

        if (!button.interactable)
        {
            Debug.LogWarning("選択中のボタンが操作できません");
            return;
        }

        Debug.Log("ボタン処理を実行します: " + button.name);
        button.onClick.Invoke();
        menuPanel.SetActive(false);
        openMenu = false;

        ResumeGameTime();
    }
    void ResumeGameTime()
    {
        Time.timeScale = previousTimeScale;
    }

    bool IsChildMenuOpen()
    {
        if (childMenuPanels == null)
            return false;

        foreach (GameObject panel in childMenuPanels)
        {
            if (panel != null && panel.activeInHierarchy)
                return true;
        }

        return false;
    }

    bool CloseActiveChildMenu()
    {
        bool closedAny = false;

        // Menuボタンから開いた場合
        if (openedFromMenuButton)
        {
            CloseAllChildMenus();

            openedFromMenuButton = false;

            // MenuPanelを開く
            if (menuPanel != null)
            {
                menuPanel.SetActive(true);
                openMenu = true;

                selectedIndex = 0;
                RefreshSelection();
            }

            Debug.Log("Menuボタン経由：すべての子メニューを閉じてMenuPanelに戻りました");

            return true;
        }

        // Menuボタン以外から開いた場合
        foreach (IChildMenu menu in childMenus)
        {
            if (menu != null && menu.IsOpen)
            {
                menu.CloseMenu();
                closedAny = true;
            }
        }

        if (childMenuPanels != null)
        {
            foreach (GameObject panel in childMenuPanels)
            {
                if (panel != null && panel.activeSelf)
                {
                    panel.SetActive(false);
                    closedAny = true;
                }
            }
        }

        if (closedAny)
        {
            if (menuPanel != null)
            {
                menuPanel.SetActive(true);
                openMenu = true;

                selectedIndex = 0;
                RefreshSelection();
            }

            Debug.Log("子メニューを閉じてMenuPanelに戻りました");
        }

        return closedAny;
    }
}
