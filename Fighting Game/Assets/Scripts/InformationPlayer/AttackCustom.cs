using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// ゲームパッドで「小/中/大」×「ダメージ/発生/硬直」を選び、
/// 各項目の選択肢ボタンから値を決める画面。
///   LB/RB   : 小・中・大の切り替え
///   D-pad↑↓ : 項目（ダメージ/発生/硬直）の切り替え
///   D-pad←→ : 選択肢の変更
///   A       : 決定（AttackPresetに反映して保存）
/// 注意: 対象ボタンの Navigation は None にしてください（UIの自動ナビゲーションと二重に動くため）。
/// </summary>
public class AttackCustom : MonoBehaviour
{
    [Serializable]
    public class ButtonRow
    {
        public Button[] buttons;     // 選択肢のボタン（左→右）
        public int[] optionValues;   // 各ボタンが表す実際の値（    ）
    }

    [Serializable]
    public class AttackBlock
    {
        public string label;

        public ButtonRow damage;
        public ButtonRow startup;
        public ButtonRow recovery;

        [Header("項目ラベル")]
        public RectTransform damageLabel;
        public RectTransform startupLabel;
        public RectTransform recoveryLabel;

        public ButtonRow GetRow(int i)
        {
            if (i == 0) return damage;
            if (i == 1) return startup;
            if (i == 2) return recovery;

            return null;
        }

        public RectTransform GetLabel(int i)
        {
            if (i == 0) return damageLabel;
            if (i == 1) return startupLabel;
            if (i == 2) return recoveryLabel;

            return null;
        }
    }

    [Header("選択矢印")]
    [SerializeField] RectTransform selectionArrow;
    [SerializeField] Vector2 arrowOffset = new Vector2(-50f, 0f);


    static readonly string[] RowNames = { "ダメージ", "発生", "硬直" };

    [Header("0=小 / 1=中 / 2=大")]
    [SerializeField] AttackBlock[] attacks = new AttackBlock[3];
    [Header("通常技の持続フレーム数")]
    [SerializeField] public int smallAttackDuration;
    [SerializeField] public int mediumAttackDuration;
    [SerializeField] public int largeAttackDuration;

    [Header("Input Actions")]
    [SerializeField] InputActionReference prevAttackAction; // LB (Button)
    [SerializeField] InputActionReference nextAttackAction; // RB (Button)
    [SerializeField] InputActionReference navigateAction;   // D-pad (Vector2)
    [SerializeField] InputActionReference decideAction;     // A  (Button)
    [SerializeField] InputActionReference cancelAction; // B（解除）

    [Header("キーボード")]
    [SerializeField] bool enableKeyboard = true;
    InputAction kbPrev, kbNext, kbNavigate, kbDecide;

    [Header("色")]
    [SerializeField] Color normalColor = Color.white;


    public int attackIndex = 0;  // 0=小 1=中 2=大
    public int rowIndex = 0;     // 0=ダメージ 1=発生 2=硬直

    // 各攻撃×各項目で選ばれているボタン番号
    readonly int[,] valueIndex = new int[3, 3]
    {
    { 1, 1, 1 }, // 小攻撃：ダメージ・発生・硬直
    { 1, 1, 1 }, // 中攻撃：ダメージ・発生・硬直
    { 1, 1, 1 }  // 大攻撃：ダメージ・発生・硬直
    };

    // 各攻撃・各項目の確定状態
    readonly bool[,] confirmed = new bool[3, 3];
    // 各攻撃の項目を確定した順番
    readonly int[,] confirmationOrder = new int[3, 3];
    // 攻撃ごとの確定回数
    readonly int[] confirmationCounters = new int[3];

    int lastX, lastY; // D-padのエッジ検出用

    [SerializeField] GameObject[] hideObjects;

    [Header("画面切り替え")]
    [SerializeField] private FightManager fightManager;
    [SerializeField] private GameObject presetSelectionPanel;


    [SerializeField] private Color selectedColor = Color.red;

    void Awake()
    {
        if (!enableKeyboard) return;

        kbPrev = new InputAction("KbPrevAttack", InputActionType.Button, "<Keyboard>/q");
        kbNext = new InputAction("KbNextAttack", InputActionType.Button, "<Keyboard>/e");
        kbDecide = new InputAction("KbDecide", InputActionType.Button, "<Keyboard>/space");
        kbNavigate = new InputAction("KbNavigate", InputActionType.Value);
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

        // 入力のエッジ検出を初期化
        lastX = 0;
        lastY = 0;

        // 選択状態と矢印を更新
        RefreshColors();
        SelectCurrentButton();

    }

    void OnDisable()
    {
        kbPrev?.Disable();
        kbNext?.Disable();
        kbNavigate?.Disable();
        kbDecide?.Disable();
    }

    void OnDestory()
    {
        kbPrev?.Dispose();
        kbNext?.Dispose();
        kbNavigate?.Dispose();
        kbDecide?.Dispose();
    }

    static void Enable(InputActionReference r) { if (r != null) r.action.Enable(); }

    void Start()
    {
        //AttackCustomPanel.SetActive(false);

        // 最初は小攻撃を選択
        attackIndex = 0;

        // 最初はダメージ項目を選択
        rowIndex = 0;

        RefreshColors();
        SelectCurrentButton();

    }

    public int GetAttackCount()
    {
        return attacks == null ? 0 : attacks.Length;
    }

    public bool IsAllConfirmed()
    {
        for (int a = 0; a < 3; a++)
        {
            for (int r = 0; r < 3; r++)
            {
                if (!confirmed[a, r])
                    return false;
            }
        }

        return true;
    }

    void Update()
    {
        //if (Gamepad.current != null) return;   
        if (Pressed(prevAttackAction, kbPrev)) ChangeAttack(-1);
        if (Pressed(nextAttackAction, kbNext)) ChangeAttack(1);

        // D-pad（Vector2）を「押した瞬間」だけ処理する
        Vector2 v = Vector2.zero;
        if (navigateAction != null) v += navigateAction.action.ReadValue<Vector2>();
        if (kbNavigate != null) v += kbNavigate.ReadValue<Vector2>();
        v = Vector2.ClampMagnitude(v, 1f); // 斜めの入力を正規化

        int x = Step(v.x);
        int y = Step(v.y);
        if (y != 0 && y != lastY) MoveRow(-y); // 上でrowIndexが減る
        if (x != 0 && x != lastX) ChangeValue(x);
        lastX = x;
        lastY = y;

        if (Pressed(decideAction, kbDecide)) Decide();
        if (Pressed(cancelAction, null))
            CancelLastConfirmed();
    }

    static bool Pressed(InputActionReference r, InputAction kb)
    {
        return (r != null && r.action.WasPressedThisFrame()) || (kb != null && kb.WasPressedThisFrame());
    }

    static bool IsTypeing()
    {
        var es = EventSystem.current;

        if (es == null || es.currentSelectedGameObject == null)
            return false;

        var input = es.currentSelectedGameObject.GetComponent<TMP_InputField>();

        return input != null && input.isFocused;
    }
    static int Step(float f) => f > 0.5f ? 1 : f < -0.5f ? -1 : 0;

    // ---------- 選択の移動 ----------

    // 選択している攻撃(小/中/大)の切り替え
    void ChangeAttack(int dir)
    {
        attackIndex = (attackIndex + dir + 3) % 3;

        rowIndex = 0; // 攻撃を切り替えたら項目はダメージに戻す
        SelectCurrentButton();
    }

    // 選択している項目(ダメージ/発生/硬直)の切り替え
    void MoveRow(int dir)
    {
        rowIndex = (rowIndex + dir + 3) % 3;
        SelectCurrentButton();
    }

    // 選択している項目の切り替え
    void ChangeValue(int dir)
    {
        if (confirmed[attackIndex, rowIndex])
            return;

        var row = CurrentRow;

        if (row == null || row.buttons == null || row.buttons.Length == 0)
            return;

        int n = row.buttons.Length;
        int startIndex = valueIndex[attackIndex, rowIndex];

        for (int step = 1; step <= n; step++)
        {
            int nextIndex = (startIndex + dir * step + n * 2) % n;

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
        // 今回選択する項目の点数
        int total = candidateIndex + 1;

        // ほかの2項目を計算
        for (int r = 0; r < 3; r++)
        {
            if (r == row) continue;

            if (confirmed[attack, r])
            {
                // 確定済みなら確定した点数を加算
                total += valueIndex[attack, r] + 1;
            }
            else
            {
                // 未確定なら最低1点を確保
                total += 1;
            }
        }

        return total <= 6;
    }

    ButtonRow CurrentRow => attacks[attackIndex]?.GetRow(rowIndex);

    void SelectCurrentButton()
    {
        var row = CurrentRow;

        if (row == null ||
            row.buttons == null ||
            row.buttons.Length == 0)
            return;

        int index = Mathf.Clamp(
            valueIndex[attackIndex, rowIndex],
            0,
            row.buttons.Length - 1
        );

        // 現在の選択位置を維持
        valueIndex[attackIndex, rowIndex] = index;

        if (row.buttons[index] != null)
            row.buttons[index].Select();

        RefreshColors();
        UpdateSelectionArrow();
    }
    /// <summary>選ばれている値のボタンだけ赤、他は通常色にする</summary>
    // 選択状態の見た目を更新する

    void RefreshColors()
    {
        if (attacks == null) return;

        for (int a = 0; a < attacks.Length; a++)
        {
            if (attacks[a] == null) continue;

            for (int r = 0; r < 3; r++)
            {
                ButtonRow row = attacks[a].GetRow(r);

                if (row == null || row.buttons == null) continue;

                for (int i = 0; i < row.buttons.Length; i++)
                {
                    Button button = row.buttons[i];

                    if (button == null || button.image == null)
                        continue;

                    bool isSelected = i == valueIndex[a, r];

                    button.image.color =
                        isSelected ? selectedColor : normalColor;
                }
            }
        }
    }
    // ---------- 値の取得・反映 ----------


    public int GetValue(int a, int r)
    {
        // 攻撃番号の範囲チェック
        if (a < 0 || a >= 3)
            return 0;

        // 持続フレーム数を返す
        if (r == 3)
        {
            switch (a)
            {
                case 0:
                    return smallAttackDuration;

                case 1:
                    return mediumAttackDuration;

                case 2:
                    return largeAttackDuration;
            }
        }

        // 既存のダメージ・発生・硬直
        if (attacks == null || a >= attacks.Length ||
            attacks[a] == null || r < 0 || r > 2)
        {
            return 0;
        }

        var row = attacks[a].GetRow(r);

        if (row != null &&
            row.optionValues != null &&
            valueIndex[a, r] >= 0 &&
            valueIndex[a, r] < row.optionValues.Length)
        {
            return row.optionValues[valueIndex[a, r]];
        }

        return valueIndex[a, r];
    }

    void Decide()
    {
        if (confirmed[attackIndex, rowIndex])
            return;

        // 合計点数が6点を超える場合は決定させない
        if (!CanSelectValue(attackIndex,rowIndex,valueIndex[attackIndex, rowIndex]))
            return;

        confirmed[attackIndex, rowIndex] = true;

        confirmationCounters[attackIndex]++;
        confirmationOrder[attackIndex, rowIndex] =
            confirmationCounters[attackIndex];

        //Debug.Log(
        //    $"確定：{attacks[attackIndex].label} / " +
        //    $"項目：{RowNames[rowIndex]} / " +
        //    $"値：{GetValue(attackIndex, rowIndex)}"
        //);

        RefreshColors();
        SelectCurrentButton();

        // 全9項目が確定したら攻撃カスタムを確定
        if (IsAllConfirmed())
        {
            if (fightManager == null)
            {
                Debug.LogError("FightManagerが設定されていません");
                return;
            }

            // 攻撃カスタム用CSVを使用
            fightManager.InitializeWithCsv("test");

            // プリセット選択UIを閉じる
            if (presetSelectionPanel != null)
                presetSelectionPanel.SetActive(false);

            Debug.Log("攻撃カスタムを確定しました");
        }
    }

    void CancelLastConfirmed()
    {
        int lastRow = -1;
        int lastOrder = 0;

        // 最後に確定した項目を探す
        for (int r = 0; r < 3; r++)
        {
            if (confirmed[attackIndex, r] &&
                confirmationOrder[attackIndex, r] > lastOrder)
            {
                lastOrder = confirmationOrder[attackIndex, r];
                lastRow = r;
            }
        }

        if (lastRow < 0)
            return;

        // 確定を解除
        confirmed[attackIndex, lastRow] = false;
        confirmationOrder[attackIndex, lastRow] = 0;

        //Debug.Log($"確定解除：{RowNames[lastRow]}");

        RefreshColors();
        SelectCurrentButton();
    }
    void HideUI()
    {
        foreach (GameObject obj in hideObjects)
        {
            if (obj != null)
                obj.SetActive(false);
        }
    }

    void UpdateSelectionArrow()
    {
        if (selectionArrow == null ||
            attacks == null ||
            attackIndex < 0 ||
            attackIndex >= attacks.Length ||
            attacks[attackIndex] == null)
            return;

        RectTransform target = attacks[attackIndex].GetLabel(rowIndex);

        if (target == null)
            return;

        selectionArrow.position =
            target.position + (Vector3)arrowOffset;
    }
}