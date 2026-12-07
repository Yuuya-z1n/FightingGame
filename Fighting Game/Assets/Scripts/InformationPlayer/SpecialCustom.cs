using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SpecialCustom : MonoBehaviour
{
    [Serializable]
    public class ButtonRow
    {
        public Button[] buttons;
        public int[] optionValues;
    }

    [Serializable]
    public class SpecialAttackBlock
    {
        public string label;

        public ButtonRow damage;
        public ButtonRow startup;
        public ButtonRow recovery;

        [Header("持続フレーム数")]
        public int specialAttacsDuration = 8;

        public ButtonRow GetRow(int index)
        {
            if (index == 0) return damage;
            if (index == 1) return startup;
            if (index == 2) return recovery;

            return null;
        }

        [Header("項目ラベル")]
        public RectTransform damageLabel;
        public RectTransform startupLabel;
        public RectTransform recoveryLabel;

        public RectTransform GetLabel(int index)
        {
            if (index == 0) return damageLabel;
            if (index == 1) return startupLabel;
            if (index == 2) return recoveryLabel;

            return null;
        }
    }
    [Header("選択矢印")]
    [SerializeField] RectTransform selectionArrow;
    [SerializeField] Vector2 arrowOffset = new Vector2(-150f, 0f);

    [Header("最終確認")]
    [SerializeField] RectTransform closeButton;
    bool finalConfirmationMode = false;

    [Header("必殺技の設定")]
    [SerializeField]
    SpecialAttackBlock[] specialAttacks =
        new SpecialAttackBlock[3];

    [Header("Input Actions")]
    [SerializeField] InputActionReference prevAttackAction;
    [SerializeField] InputActionReference nextAttackAction;
    [SerializeField] InputActionReference navigateAction;
    [SerializeField] InputActionReference decideAction;
    [SerializeField] InputActionReference cancelAction; // B（解除）

    [Header("キーボード")]
    [SerializeField] bool enableKeyboard = true;

    InputAction kbPrev;
    InputAction kbNext;
    InputAction kbNavigate;
    InputAction kbDecide;

    [Header("色")]
    [SerializeField] Color selectedColor = Color.red;
    [SerializeField] Color normalColor = Color.white;

    public int attackIndex = 0;
    public int rowIndex = 0;

    // 各必殺技の各項目の初期選択位置
    readonly int[,] valueIndex = new int[3, 3]
    {
        { 1, 1, 1 },
        { 1, 1, 1 },
        { 1, 1, 1 }
    };
    // 各必殺技・各項目の確定状態
    readonly bool[,] confirmed = new bool[3, 3];
    readonly int[,] confirmationOrder = new int[3, 3];
    readonly int[] confirmationCounters = new int[3];

    int lastX;
    int lastY;

    void Awake()
    {
        if (!enableKeyboard) return;

        kbPrev = new InputAction(
            "KbPrevAttack",
            InputActionType.Button,
            "<Keyboard>/q");

        kbNext = new InputAction(
            "KbNextAttack",
            InputActionType.Button,
            "<Keyboard>/e");

        kbDecide = new InputAction(
            "KbDecide",
            InputActionType.Button,
            "<Keyboard>/space");

        kbNavigate = new InputAction(
            "KbNavigate",
            InputActionType.Value);

        kbNavigate.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
    }

    void OnEnable()
    {
        Enable(prevAttackAction);
        Enable(nextAttackAction);
        Enable(navigateAction);
        Enable(decideAction);
        Enable(cancelAction);

        kbPrev?.Enable();
        kbNext?.Enable();
        kbNavigate?.Enable();
        kbDecide?.Enable();
    }

    void OnDisable()
    {
        //Disable(prevAttackAction);
        //Disable(nextAttackAction);
        //Disable(navigateAction);
        //Disable(decideAction);

        kbPrev?.Disable();
        kbNext?.Disable();
        kbNavigate?.Disable();
        kbDecide?.Disable();
    }

    void OnDestroy()
    {
        kbPrev?.Dispose();
        kbNext?.Dispose();
        kbNavigate?.Dispose();
        kbDecide?.Dispose();
    }

    static void Enable(InputActionReference action)
    {
        if (action != null)
            action.action.Enable();
    }

    static void Disable(InputActionReference action)
    {
        if (action != null)
            action.action.Disable();
    }

    void Start()
    {
        attackIndex = 0;
        rowIndex = 0;

        RefreshColors();
        SelectCurrentButton();
    }

    void Update()
    {

        if (finalConfirmationMode)
            return;
        if (Pressed(prevAttackAction, kbPrev))
            ChangeAttack(-1);
        else if (Pressed(nextAttackAction, kbNext))
            ChangeAttack(1);

        Vector2 input = Vector2.zero;

        if (navigateAction != null)
            input += navigateAction.action.ReadValue<Vector2>();

        if (kbNavigate != null)
            input += kbNavigate.ReadValue<Vector2>();

        input = Vector2.ClampMagnitude(input, 1f);

        int x = Step(input.x);
        int y = Step(input.y);

        if (y != 0 && y != lastY)
            MoveRow(-y);

        if (x != 0 && x != lastX)
            ChangeValue(x);

        lastX = x;
        lastY = y;

        if (Pressed(decideAction, kbDecide))
            Decide();
        if (Pressed(cancelAction, null))
            CancelLastConfirmed();
    }

    static bool Pressed(
        InputActionReference action,
        InputAction keyboardAction)
    {
        return
            (action != null &&
             action.action.WasPressedThisFrame()) ||
            (keyboardAction != null &&
             keyboardAction.WasPressedThisFrame());
    }

    static int Step(float value)
    {
        return value > 0.5f ? 1 :
               value < -0.5f ? -1 : 0;
    }

    void ChangeAttack(int direction)
    {
        if (specialAttacks == null ||
            specialAttacks.Length == 0)
            return;

        attackIndex =
            (attackIndex + direction + specialAttacks.Length)
            % specialAttacks.Length;

        RefreshColors();
        SelectCurrentButton();
    }

    void MoveRow(int direction)
    {
        rowIndex = (rowIndex + direction + 3) % 3;

        RefreshColors();
        SelectCurrentButton();
    }

    void ChangeValue(int direction)
{
    if (confirmed[attackIndex, rowIndex])
        return;

    ButtonRow row = CurrentRow;

    if (row == null ||
        row.buttons == null ||
        row.buttons.Length == 0)
        return;

    int count = row.buttons.Length;
    int startIndex = valueIndex[attackIndex, rowIndex];

    for (int step = 1; step <= count; step++)
    {
        int nextIndex =
            (startIndex + direction * step + count * 2) % count;

        if (!CanSelectValue(attackIndex, rowIndex, nextIndex))
            continue;

        valueIndex[attackIndex, rowIndex] = nextIndex;

        RefreshColors();
        SelectCurrentButton();
        return;
    }
}
    bool CanSelectValue(int attack, int row, int candidateIndex)
    {
        int total = candidateIndex + 1;

        for (int r = 0; r < 3; r++)
        {
            if (r == row) continue;

            if (confirmed[attack, r])
            {
                total += valueIndex[attack, r] + 1;
            }
            else
            {
                total += 1;
            }
        }

        return total <= 6;
    }
    ButtonRow CurrentRow
    {
        get
        {
            if (specialAttacks == null ||
                attackIndex < 0 ||
                attackIndex >= specialAttacks.Length ||
                specialAttacks[attackIndex] == null)
                return null;

            return specialAttacks[attackIndex].GetRow(rowIndex);
        }
    }

    void SelectCurrentButton()
    {
        ButtonRow row = CurrentRow;

        if (row == null ||
            row.buttons == null ||
            row.buttons.Length == 0)
            return;

        int index = Mathf.Clamp(
            valueIndex[attackIndex, rowIndex],
            0,
            row.buttons.Length - 1);

        if (row.buttons[index] != null)
            row.buttons[index].Select();


        // 矢印を現在の項目に移動
        UpdateSelectionArrow();
    }

    void RefreshColors()
    {
        if (specialAttacks == null)
            return;

        for (int a = 0; a < specialAttacks.Length; a++)
        {
            if (specialAttacks[a] == null)
                continue;

            for (int r = 0; r < 3; r++)
            {
                ButtonRow row = specialAttacks[a].GetRow(r);

                if (row == null || row.buttons == null)
                    continue;

                for (int i = 0; i < row.buttons.Length; i++)
                {
                    Button button = row.buttons[i];

                    if (button == null || button.image == null)
                        continue;

                    button.image.color =
                        i == valueIndex[a, r]
                        ? selectedColor
                        : normalColor;
                }
            }
        }
    }

    /// <summary>
    /// row:
    /// 0 = ダメージ
    /// 1 = 発生
    /// 2 = 硬直
    /// 3 = 持続
    /// </summary>
    public int GetValue(int attack, int row)
    {
        if (specialAttacks == null ||
            attack < 0 ||
            attack >= specialAttacks.Length ||
            specialAttacks[attack] == null)
        {
            return 0;
        }

        // 持続フレーム数
        if (row == 3)
        {
            return specialAttacks[attack].specialAttacsDuration;
        }

        // ダメージ・発生・硬直
        if (row < 0 || row > 2)
            return 0;

        ButtonRow setting =
            specialAttacks[attack].GetRow(row);

        int index = valueIndex[attack, row];

        if (setting != null &&
            setting.optionValues != null &&
            index >= 0 &&
            index < setting.optionValues.Length)
        {
            return setting.optionValues[index];
        }

        return index;
    }

    public bool IsAllConfirmed()
    {
        for (int r = 0; r < 3; r++)
        {
            if (!confirmed[0, r])
                return false;
        }

        return true;
    }

    void Decide()
    {
        if (confirmed[attackIndex, rowIndex])
            return;

        if (!CanSelectValue(
            attackIndex,
            rowIndex,
            valueIndex[attackIndex, rowIndex]))
            return;

        confirmed[attackIndex, rowIndex] = true;
        confirmationCounters[attackIndex]++;

        confirmationOrder[attackIndex, rowIndex] =
            confirmationCounters[attackIndex];

        string[] rowNames =
        {
        "ダメージ",
        "発生",
        "硬直"
    };

        Debug.Log(
            $"必殺技：{specialAttacks[attackIndex].label} / " +
            $"項目：{rowNames[rowIndex]} / " +
            $"値：{GetValue(attackIndex, rowIndex)}"
        );

        RefreshColors();
        SelectCurrentButton();
    }

    void CancelLastConfirmed()
    {
        int lastRow = -1;
        int lastOrder = 0;

        for (int r = 0; r < 3; r++)
        {
            if (!confirmed[attackIndex, r])
                continue;

            if (confirmationOrder[attackIndex, r] > lastOrder)
            {
                lastOrder = confirmationOrder[attackIndex, r];
                lastRow = r;
            }
        }

        if (lastRow == -1)
            return;

        confirmed[attackIndex, lastRow] = false;
        confirmationOrder[attackIndex, lastRow] = 0;

        RefreshColors();
        SelectCurrentButton();

        Debug.Log("最後に決定した項目を解除しました");
    }

    void UpdateSelectionArrow()
    {
        if (selectionArrow == null ||
            specialAttacks == null ||
            attackIndex < 0 ||
            attackIndex >= specialAttacks.Length ||
            specialAttacks[attackIndex] == null)
            return;

        RectTransform target =
            specialAttacks[attackIndex].GetLabel(rowIndex);

        if (target == null)
            return;

        selectionArrow.position =
            target.position + (Vector3)arrowOffset;
    }
    public void EnterFinalConfirmationMode()
    {
        if (closeButton == null || selectionArrow == null)
        {
            Debug.LogError("×ボタンまたは選択矢印が設定されていません");
            return;
        }

        finalConfirmationMode = true;

        selectionArrow.position =
            closeButton.position + new Vector3(-50f, 0f, 0f);
    }

    public void ExitFinalConfirmationMode()
    {
        finalConfirmationMode = false;

        RefreshColors();
        SelectCurrentButton();
    }
}
