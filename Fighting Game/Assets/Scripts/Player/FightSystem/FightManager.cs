using System;
using UnityEngine;
using FightSim;
using UnityEngine.Serialization;

/// <summary>
/// 対戦の進行役。
///  ・Unity のフレームレートに関係なく、シミュレーションを 60Hz の固定ティックで進める
///  ・入力を集めて MatchSim.Tick に渡し、結果を FighterView に反映する
/// 将来オンライン対戦にする時は、このクラスの「入力を集めて Tick を呼ぶ」部分を
/// Photon Fusion の FixedUpdateNetwork に置き換える（MatchSim 自体は変更しない）。
/// </summary>
public class FightManager : MonoBehaviour
{
    [Header("キャラクター")]
    [SerializeField] private FighterView view1;
    [SerializeField] private FighterView view2;
    [Header("攻撃データ Resources/Player内部のcsv")]
    [FormerlySerializedAs("csvResourceName")]
    [SerializeField] private string csvResourceName1P = "test";
    [Tooltip("空だったら1Pと同じcsv")]
    [SerializeField] private string csvResourceName2P = "test2";

    [Header("シミュレーション設定（位置の単位: 1000 = 1ワールド単位）")]
    [SerializeField] private FighterParams fighterParams = new FighterParams();

    [Header("ラウンド設定")]
    [SerializeField] private RoundParams roundParams = new RoundParams();

    [Header("デバッグ")]
    [SerializeField] private bool showBoxes = true;
    [SerializeField] private bool enableResetKey = true; // R キーで試合をやり直す

    private const float TickDelta = 1f / SimConst.fps;
    private const int MaxTicksPerFrame = 4; // 処理落ち時に溜まった分を一気に消化しすぎない

    private MatchSim sim;
    private RoundSim round;
    private LocalInputSource input1;
    private LocalInputSource input2;
    private float accumulator;

    [Header("FightLog")]
    [SerializeField] private AttackCustom attackCustom;
    [SerializeField] private SpecialCustom specialCustom;

    private FightLog.CustomData fightCustomData;

    private FightLog.PlayerFightStats player1Stats;
    private FightLog.PlayerFightStats player2Stats;

    private bool fightLogSaved = false;
    private bool isFirstRoundStart = true;

    // シーンをまたいで使用するCSV名
    private static string selectedCsvResourceName;

    public FrameRecorder FrameRecorder { get; private set; } = new FrameRecorder();

    public MatchSim Sim { get { return sim; } }
    public RoundSim Round { get { return round; } }
    public int MaxHealth { get { return fighterParams.maxHealth; } }

    // ネットワーク関係
    // trueの場合はローカルのTickを進めない
    public bool NetworkDriven { get; private set; }
    public void SetNetworkDriven(bool value) { NetworkDriven = value; }

    private void Awake()
    {
        ValidateSpecialBindings();

        // 選択済みCSVがあればそちらを使用
        if (!string.IsNullOrEmpty(selectedCsvResourceName))
        {
            csvResourceName1P = selectedCsvResourceName;
        }

        AttackFrameData[] attacks1P = LoadAttackTable(csvResourceName1P);

        bool sameCsv = string.IsNullOrEmpty(csvResourceName2P) ||
                       csvResourceName2P == csvResourceName1P;

        AttackFrameData[] attacks2P =
            sameCsv ? attacks1P : LoadAttackTable(csvResourceName2P);

        sim = new MatchSim(fighterParams, attacks1P, attacks2P);
        sim.debugLog = msg => Debug.Log(msg);

        round = new RoundSim(sim, roundParams, fighterParams);

        input1 = new LocalInputSource(0);
        input2 = new LocalInputSource(1);
    }

    public void InitializeWithCsv(string csvName)
    {
        if (string.IsNullOrEmpty(csvName))
        {
            Debug.LogError("CSV名が指定されていません");
            return;
        }

        csvResourceName1P = csvName;
        selectedCsvResourceName = csvName;

        ValidateSpecialBindings();

        AttackFrameData[] attacks1P = LoadAttackTable(csvResourceName1P);

        bool sameCsv =
            string.IsNullOrEmpty(csvResourceName2P) ||
            csvResourceName2P == csvResourceName1P;

        AttackFrameData[] attacks2P =
            sameCsv ? attacks1P : LoadAttackTable(csvResourceName2P);

        sim = new MatchSim(fighterParams, attacks1P, attacks2P);
        round = new RoundSim(sim, roundParams, fighterParams);

        input1 = new LocalInputSource(0);
        input2 = new LocalInputSource(1);

        accumulator = 0f;

        SnapViews();

        Debug.Log("対戦データを初期化しました。CSV：" + csvName);
        CaptureFightCustomData();
        player1Stats = new FightLog.PlayerFightStats();
        player2Stats = new FightLog.PlayerFightStats();

        fightLogSaved = false;
    }


    private void Start()
    {
        if (sim != null)
            SnapViews();
    }

    // Special Bindings が、必殺技の「弱版（〜_L）」を指しているか確認する。
    // Inspector は enum を番号で保存するので、AttackType の並びを変えると、別の技を指してしまうことがある
    private void ValidateSpecialBindings()
    {
        if (fighterParams.specialBindings == null) return;

        for (int i = 0; i < fighterParams.specialBindings.Length; i++)
        {
            AttackType first = fighterParams.specialBindings[i].firstAttack;
            bool isSpecial = (int)first >= (int)AttackType.Special1_L;
            bool isLightVersion = first.ToString().EndsWith("_L");
            if (!isSpecial || !isLightVersion)
            {
                Debug.LogError($"Special Bindings の {i} 番目が {first} になっています。" +
                               "必殺技の弱版（Special1_L など）を Inspector で選び直してください。");
            }
        }
    }

    // CSV から、AttackType の値をインデックスにした技データの配列を作る
    private AttackFrameData[] LoadAttackTable(string csvName)
    {
        var table = new AttackFrameData[Enum.GetValues(typeof(AttackType)).Length];
        var db = AttackDataLoader.LoadAttackDataFromCSV(csvName);

        foreach (AttackType type in Enum.GetValues(typeof(AttackType)))
        {
            AttackData data;
            if (db.TryGetValue(type.ToString(), out data))
            {
                table[(int)type] = AttackFrameData.FromCsv(data);
            }
            else
            {
                Debug.LogWarning($"CSV {csvName} に {type} のデータがありません。この技は出ません。");
            }
        }
        return table;
    }

    private void Update()
    {
        if (sim == null || NetworkDriven) return;

        if (enableResetKey && Input.GetKeyDown(KeyCode.R)) ResetMatch();

        input1.Poll();
        input2.Poll();

        // 経過時間を溜めて、60Hz で何回ティックを進めるかを決める
        accumulator += Time.deltaTime;
        int ticks = 0;
        while (accumulator >= TickDelta && ticks < MaxTicksPerFrame)
        {
            StepOneTick();
            accumulator -= TickDelta;
            ticks++;
        }
        if (accumulator > TickDelta) accumulator = 0f; // 大幅な遅れは捨てる

        // ティックの間を補間して表示する
        float alpha = Mathf.Clamp01(accumulator / TickDelta);
        if (view1 != null) view1.Render(alpha);
        if (view2 != null) view2.Render(alpha);
    }

    private void StepOneTick()
    {
        round.Tick(input1.Consume(), input2.Consume());

        // 試合終了時にFightLogを一度だけ保存
        if (round.Phase == RoundPhase.MatchEnd && !fightLogSaved)
        {
            FightLog.PlayerFightStats stats1 =
                ConvertFightStats(sim.GetPlayerFightStats(0));

            FightLog.PlayerFightStats stats2 =
                ConvertFightStats(sim.GetPlayerFightStats(1));

            FightLog.Save(fightCustomData, stats1, stats2);

            fightLogSaved = true;

            Debug.Log("FightLogを保存しました");
        }

        if (round.SimWasReset)
        {
            SnapViews();
            return;
        }

        FrameRecorder.Record(sim.Frame, sim.Get(0), sim.Get(1));

        if (view1 != null) view1.PushState(sim.Get(0));
        if (view2 != null) view2.PushState(sim.Get(1));
    }

    public void ResetMatch()
    {
        round.ResetMatch();
        sim.ResetFightStats();
        accumulator = 0f;
        fightLogSaved = false;
        SnapViews();
    }

    public void SnapViews()
    {
        if (view1 != null) view1.Snap(sim.Get(0));
        if (view2 != null) view2.Snap(sim.Get(1));
    }

    // ネットでのsim状態を反映する
    public void PushViews()
    {
        if (view1 != null) view1.PushState(sim.Get(0));
        if (view2 != null) view2.PushState(sim.Get(1));
    }

    public void RenderViews(float alpha)
    {
        if (view1 != null) view1.Render(alpha);
        if (view2 != null) view2.Render(alpha);
    }

    // ---- 判定ボックスの可視化 ----
    private void OnDrawGizmos()
    {
        if (!showBoxes || sim == null || view1 == null || view2 == null) return;

        for (int i = 0; i < 2; i++)
        {
            FighterView view = (i == 0) ? view1 : view2;

            DrawRect(view, sim.GetPushRect(i), new Color(0.2f, 0.4f, 1f, 0.9f));   // 押し合い: 青
            DrawRect(view, sim.GetHurtRect(i), new Color(0f, 1f, 0f, 0.9f));       // 食らい: 緑

            if (sim.Get(i).stateId == FighterStateId.BlockStun)
            {
                // ガード中: 食らい判定の少し外側に水色の枠
                SimRect g = sim.GetHurtRect(i);
                g.minX -= 80; g.maxX += 80; g.minY -= 0; g.maxY += 80;
                DrawRect(view, g, new Color(0.2f, 1f, 1f, 1f));
            }

            SimRect hit;
            if (sim.TryGetHitRect(i, out hit))
            {
                DrawRect(view, hit, new Color(1f, 0f, 0f, 1f));                    // 攻撃: 赤
            }
        }
    }

    private static void DrawRect(FighterView view, SimRect r, Color color)
    {
        Vector3 min = view.ToWorld(r.minX, r.minY);
        Vector3 max = view.ToWorld(r.maxX, r.maxY);
        Gizmos.color = color;
        Gizmos.DrawWireCube((min + max) * 0.5f, new Vector3(max.x - min.x, max.y - min.y, 0.05f));
    }
    private void CaptureFightCustomData()
    {
        fightCustomData = FightLog.GetCustomData(
            attackCustom,
            specialCustom
        );

        Debug.Log("FightLog用のカスタムデータを取得しました");
    }
    private FightLog.PlayerFightStats ConvertFightStats(MatchSim.PlayerFightStats source)
    {
        FightLog.PlayerFightStats stats =
            new FightLog.PlayerFightStats();

        stats.counterCount = source.counterCount;
        stats.punishCounterCount = source.punishCounterCount;
        stats.comboCount = source.comboCount;
        stats.maxComboHits = source.maxComboHits;

        return stats;
    }
}