using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class FrameManager : MonoBehaviour
{
    [Header("対戦シミュレーション")]
    [SerializeField] private FightManager fightManager;

    [Header("フレームバー")]
    [SerializeField] private Transform player1Bar;
    [SerializeField] private Transform player2Bar;
    [SerializeField] private GameObject frameCellPrefab;

    [Header("表示フレーム数")]
    [SerializeField] private int maxFrames = 60;

    [Header("フレームカラー")]
    [SerializeField] private Color idleColor = Color.gray;
    [SerializeField] private Color startupColor = Color.cyan;
    [SerializeField] private Color activeColor = Color.red;
    [SerializeField] private Color recoveryColor = Color.blue;
    [SerializeField] private Color hitStunColor = Color.yellow;
    [SerializeField] private Color hitColor = Color.magenta;


    [SerializeField] private Color forwardStepColor = Color.green;
    [SerializeField] private Color backStepColor = new Color(0.6f, 0.2f, 0.8f);
    [SerializeField] private Color jumpColor = new Color(1f, 0.5f, 0f);

    private readonly List<Image> player1Cells = new List<Image>();
    private readonly List<Image> player2Cells = new List<Image>();
    private FrameRecorder recorder;

    // 攻撃履歴
    private class AttackEvent
    {
        public int startFrame;
        public FightSim.AttackFrameData attack;
        public int player;
        public int attackIndex;
    }
    // ガード履歴
    private class BlockEvent
    {
        public int startFrame;
        public int duration;
        public int player;
    }
    // ヒット硬直履歴
    private class HitStunEvent
    {
        public int startFrame;
        public int duration;
        public int player;
    }
    // 移動行動の履歴
    private class MovementEvent
    {
        public int startFrame;
        public int duration;
        public FightSim.FighterStateId stateId;
        public int player;
    }
    private class ActionRange
    {
        public int startFrame;
        public int endFrame;
    }

    private readonly List<AttackEvent> attackEvents =
        new List<AttackEvent>();

    private readonly List<BlockEvent> blockEvents =
        new List<BlockEvent>();

    private readonly List<HitStunEvent> hitStunEvents =
    new List<HitStunEvent>();

    private readonly List<MovementEvent> movementEvents =
    new List<MovementEvent>();

    private int lastReadRecordIndex = 0;



    private void ReadRecordedFrames()
    {
        if (recorder == null) return;

        for (int i = lastReadRecordIndex; i < recorder.Records.Count; i++)
        {
            FrameRecorder.FrameRecord record = recorder.Records[i];

            // 1Pの記録
            RecordAttack(record.player1, record.frame, 0);
            RecordBlock(record.player1, 0);
            RecordHitStun(record.player1, record.frame, 0);
            RecordMovement(record.player1, record.frame, 0);

            // 2Pの記録
            RecordAttack(record.player2, record.frame, 1);
            RecordBlock(record.player2, 1);
            RecordHitStun(record.player2, record.frame, 1);
            RecordMovement(record.player2, record.frame, 1);
        }

        lastReadRecordIndex = recorder.Records.Count;
    }

    private void RecordAttack(
        FightSim.FighterSimState state, int frame, int player)
    {
        if (state.attackIndex < 0) return;

        int startFrame = frame - state.stateFrame;

        if (attackEvents.Exists(e =>
            e.player == player &&
            e.attackIndex == state.attackIndex &&
            frame < e.startFrame + e.attack.TotalFrames))
            return;

        FightSim.AttackFrameData attack =
            fightManager.Sim.GetAttackData(state.attackIndex);

        attackEvents.Add(new AttackEvent
        {
            startFrame = startFrame,
            attack = attack,
            attackIndex = state.attackIndex,
            player = player
            
        });
    }

    private void RecordBlock(
        FightSim.FighterSimState state, int player)
    {
        if (state.stateId != FightSim.FighterStateId.BlockStun)
            return;

        int startFrame = state.blockStartFrame;

        if (blockEvents.Exists(e =>
            e.startFrame == startFrame && e.player == player))
            return;

        blockEvents.Add(new BlockEvent
        {
            startFrame = startFrame,
            duration = state.hitStunFrames,
            player = player
        });
    }

    private void RecordHitStun(
        FightSim.FighterSimState state, int frame, int player)
    {
        if (state.stateId != FightSim.FighterStateId.Stand_HitStun_High &&
            state.stateId != FightSim.FighterStateId.Stand_HitStun_Low   &&
            state.stateId != FightSim.FighterStateId.Crouch_HitStun_High &&
            state.stateId != FightSim.FighterStateId.Crouch_HitStun_Low   &&
            state.stateId != FightSim.FighterStateId.AirHit)
            return;

        int startFrame = frame - state.stateFrame;

        if (hitStunEvents.Exists(e =>
            e.startFrame == startFrame && e.player == player))
            return;

        hitStunEvents.Add(new HitStunEvent
        {
            startFrame = startFrame,
            duration = state.hitStunFrames,
            player = player
        });
    }
    private void RecordMovement(FightSim.FighterSimState state,int frame,int player)
    {
        if (state.stateId != FightSim.FighterStateId.ForwardStep &&
            state.stateId != FightSim.FighterStateId.BackStep &&
            state.stateId != FightSim.FighterStateId.Jump &&
            state.stateId != FightSim.FighterStateId.ForwardJump &&
            state.stateId != FightSim.FighterStateId.BackJump)
            return;

        int startFrame = frame - state.stateFrame;

        MovementEvent existingEvent = movementEvents.Find(e =>
            e.startFrame == startFrame &&
            e.stateId == state.stateId &&
            e.player == player);

        if (existingEvent == null)
        {
            movementEvents.Add(new MovementEvent
            {
                startFrame = startFrame,
                duration = state.stateFrame + 1,
                stateId = state.stateId,
                player = player
            });
        }
        else
        {
            existingEvent.duration = state.stateFrame + 1;
        }
    }
    private void AddActionRange(List<ActionRange> ranges, int startFrame, int duration)
    {
        if (duration <= 0)
            return;

        ranges.Add(new ActionRange
        {
            startFrame = startFrame,
            endFrame = startFrame + duration - 1
        });
    }
    private int GetCurrentChainStart(int currentFrame)
    {
        List<ActionRange> ranges = new List<ActionRange>();

        foreach (AttackEvent e in attackEvents)
        {
            if (e.player == 0)
                AddActionRange(ranges, e.startFrame, e.attack.TotalFrames);
        }

        foreach (MovementEvent e in movementEvents)
        {
            if (e.player == 0)
                AddActionRange(ranges, e.startFrame, e.duration);
        }

        foreach (BlockEvent e in blockEvents)
        {
            if (e.player == 1)
                AddActionRange(ranges, e.startFrame, e.duration);
        }

        ranges.Sort((a, b) =>
            a.startFrame.CompareTo(b.startFrame));

        int chainStart = -1;
        int chainEnd = -1;

        foreach (ActionRange range in ranges)
        {
            if (range.startFrame > currentFrame)
                break;

            if (chainStart == -1 ||
                range.startFrame > chainEnd + 1)
            {
                chainStart = range.startFrame;
                chainEnd = range.endFrame;
            }
            else
            {
                chainEnd = Mathf.Max(chainEnd, range.endFrame);
            }
        }

        return chainStart;
    }

    private void Start()
    {
        recorder = fightManager.FrameRecorder;

        CreateCells(player1Bar, player1Cells);
        CreateCells(player2Bar, player2Cells);
    }

    private void Update()
    {
        if (fightManager == null || fightManager.Sim == null)
            return;

        ReadRecordedFrames();

        UpdatePlayer1();
        UpdatePlayer2();
    }

    private void CreateCells(Transform bar, List<Image> cells)
    {
        if (bar == null || frameCellPrefab == null) return;

        for (int i = 0; i < maxFrames; i++)
        {
            GameObject cell = Instantiate(frameCellPrefab, bar);
            Image image = cell.GetComponent<Image>();

            if (image != null)
                cells.Add(image);
        }
    }

    // 1P攻撃表示
    private void UpdatePlayer1()
    {
        int currentFrame = fightManager.Sim.Frame;
        int chainStart = GetCurrentChainStart(currentFrame);

        SetCellsColor(player1Cells, idleColor);
        SetCellsColor(player2Cells, idleColor);

        if (chainStart < 0)
            return;

        SetCellsColor(player1Cells, idleColor);
        SetCellsColor(player2Cells, idleColor);
        attackEvents.RemoveAll(e =>
            e.startFrame < currentFrame - maxFrames);

        foreach (AttackEvent e in attackEvents)
        {
            List<Image> targetCells =
                e.player == 0 ? player1Cells : player2Cells;

            for (int f = 0; f < e.attack.TotalFrames; f++)
            {
                int absoluteFrame = e.startFrame + f;


                int cellIndex = absoluteFrame - chainStart;
                Color color;

                if (f < e.attack.startup)
                    color = startupColor;
                else if (f < e.attack.startup + e.attack.active)
                    color = activeColor;
                else
                    color = recoveryColor;

                if (cellIndex >= 0 && cellIndex < targetCells.Count)
                    targetCells[cellIndex].color = color;
            }
        }
    }
    // 2Pガード表示
    private void UpdatePlayer2()
    {
        int currentFrame = fightManager.Sim.Frame;
        int chainStart = GetCurrentChainStart(currentFrame);

        if (chainStart < 0)
            return;

        // 古い履歴を削除
        blockEvents.RemoveAll(e =>
            e.startFrame < currentFrame - maxFrames);

        foreach (BlockEvent e in blockEvents)
        {
            for (int f = 0; f < e.duration; f++)
            {
                int absoluteFrame = e.startFrame + f;


                int cellIndex = absoluteFrame - chainStart;

                List<Image> targetCells =
                    e.player == 0 ? player1Cells : player2Cells;

                if (cellIndex >= 0 && cellIndex < targetCells.Count)
                    targetCells[cellIndex].color = hitStunColor;
            }
        }
        // ヒット硬直を表示
        hitStunEvents.RemoveAll(e =>
            e.startFrame < currentFrame - maxFrames);

        foreach (HitStunEvent e in hitStunEvents)
        {
            for (int f = 0; f < e.duration; f++)
            {
                int absoluteFrame = e.startFrame + f;


                int cellIndex = absoluteFrame - chainStart;
                List<Image> targetCells =
                    e.player == 0 ? player1Cells : player2Cells;

                if (cellIndex >= 0 && cellIndex < targetCells.Count)
                    targetCells[cellIndex].color = hitColor;
            }
        }

        // 移動行動を表示
        movementEvents.RemoveAll(e =>
            e.startFrame < currentFrame - maxFrames);

        foreach (MovementEvent e in movementEvents)
        {
            Color color;

            if (e.stateId == FightSim.FighterStateId.ForwardStep)
                color = forwardStepColor;
            else if (e.stateId == FightSim.FighterStateId.BackStep)
                color = backStepColor;
            else
                color = jumpColor;

            List<Image> targetCells =
                e.player == 0 ? player1Cells : player2Cells;

            for (int f = 0; f < e.duration; f++)
            {
                int absoluteFrame = e.startFrame + f;

                int cellIndex = absoluteFrame - chainStart;

                if (cellIndex >= 0 && cellIndex < targetCells.Count)
                    targetCells[cellIndex].color = color;
            }
        }
    }

    private void SetCellsColor(List<Image> cells, Color color)
    {
        foreach (Image cell in cells)
        {
            cell.color = color;
        }
    }
}
