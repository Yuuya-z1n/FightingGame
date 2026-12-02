using System.Collections.Generic;
using FightSim;

/// <summary>
/// 対戦シミュレーションの各フレームの状態を記録するクラス
/// </summary>
public class FrameRecorder
{
    public struct FrameRecord
    {
        public int frame;
        public FighterSimState player1;
        public FighterSimState player2;
    }

    private class AttackEvent
    {
        public int startFrame;
        public FightSim.AttackFrameData attack;
        public int player;
    }

    private class BlockEvent
    {
        public int startFrame;
        public int duration;
        public int player;
    }
    private class HitStunEvent
    {
        public int startFrame;
        public int duration;
        public int player;
    }

    private readonly List<FrameRecord> records = new List<FrameRecord>();

    public IReadOnlyList<FrameRecord> Records
    {
        get { return records; }
    }

    /// <summary>
    /// 1フレーム分の対戦状態を記録する
    /// </summary>
    public void Record(int frame, FighterSimState player1, FighterSimState player2)
    {
        records.Add(new FrameRecord
        {
            frame = frame,
            player1 = player1,
            player2 = player2
        });
    }

    /// <summary>
    /// 記録をすべて消去する
    /// </summary>
    public void Clear()
    {
        records.Clear();
    }
}
