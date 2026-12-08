using System;
using System.IO;
using System.Text;
using UnityEngine;

public static class FightLog
{
    // 1Pのカスタムデータ
    public struct CustomData
    {
        public int smallDamage;
        public int smallStartup;
        public int smallRecovery;

        public int mediumDamage;
        public int mediumStartup;
        public int mediumRecovery;

        public int largeDamage;
        public int largeStartup;
        public int largeRecovery;

        public int specialDamage;
        public int specialStartup;
        public int specialRecovery;
    }

    // プレイヤーごとの対戦集計データ
    public struct PlayerFightStats
    {
        public int counterCount;
        public int punishCounterCount;
        public int comboCount;
        public int maxComboHits;
    }

    // TXTファイルを保存
    public static void Save(
        CustomData custom,
        PlayerFightStats player1,
        PlayerFightStats player2)
    {
        string folderPath = Path.Combine(
            Application.persistentDataPath,
            "Player",
            "FightLogs"
        );

        // 保存先フォルダがなければ作成
        Directory.CreateDirectory(folderPath);

        // ファイル名を作成
        string date = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string filePath = Path.Combine(
            folderPath,
            "FightLog_" + date + ".txt"
        );

        // 同じ名前のファイルがある場合は連番を付ける
        int number = 1;

        while (File.Exists(filePath))
        {
            filePath = Path.Combine(
                folderPath,
                "FightLog_" + date + "_" +
                number.ToString("D3") + ".txt"
            );

            number++;
        }

        StringBuilder log = new StringBuilder();

        log.AppendLine("================================");
        log.AppendLine("          FIGHT LOG");
        log.AppendLine("================================");

        log.AppendLine();
        log.AppendLine("【1P カスタムデータ】");

        log.AppendLine("小攻撃");
        log.AppendLine("ダメージ：" + custom.smallDamage);
        log.AppendLine("発生：" + custom.smallStartup);
        log.AppendLine("硬直：" + custom.smallRecovery);

        log.AppendLine();
        log.AppendLine("中攻撃");
        log.AppendLine("ダメージ：" + custom.mediumDamage);
        log.AppendLine("発生：" + custom.mediumStartup);
        log.AppendLine("硬直：" + custom.mediumRecovery);

        log.AppendLine();
        log.AppendLine("大攻撃");
        log.AppendLine("ダメージ：" + custom.largeDamage);
        log.AppendLine("発生：" + custom.largeStartup);
        log.AppendLine("硬直：" + custom.largeRecovery);

        log.AppendLine();
        log.AppendLine("必殺技");
        log.AppendLine("ダメージ：" + custom.specialDamage);
        log.AppendLine("発生：" + custom.specialStartup);
        log.AppendLine("硬直：" + custom.specialRecovery);

        log.AppendLine();
        log.AppendLine("================================");
        log.AppendLine("【対戦データ】");

        log.AppendLine();
        log.AppendLine("1P");
        log.AppendLine("カウンター回数：" + player1.counterCount);
        log.AppendLine("パニッシュカウンター回数：" + player1.punishCounterCount);
        log.AppendLine("コンボ回数：" + player1.comboCount);
        log.AppendLine("最大コンボヒット数：" + player1.maxComboHits);

        log.AppendLine();
        log.AppendLine("2P");
        log.AppendLine("カウンター回数：" + player2.counterCount);
        log.AppendLine("パニッシュカウンター回数：" + player2.punishCounterCount);
        log.AppendLine("コンボ回数：" + player2.comboCount);
        log.AppendLine("最大コンボヒット数：" + player2.maxComboHits);

        log.AppendLine();
        log.AppendLine("================================");

        // UTF-8で保存
        File.WriteAllText(
            filePath,
            log.ToString(),
            new UTF8Encoding(true)
        );

        Debug.Log("FightLogを保存しました：" + filePath);
    }
    public static CustomData GetCustomData(AttackCustom attackCustom,SpecialCustom specialCustom)
    {
        CustomData data = new CustomData();

        if (attackCustom == null || specialCustom == null)
        {
            Debug.LogError("AttackCustomまたはSpecialCustomが設定されていません");
            return data;
        }

        // 通常技：小攻撃
        data.smallDamage = attackCustom.GetValue(0, 0);
        data.smallStartup = attackCustom.GetValue(0, 1);
        data.smallRecovery = attackCustom.GetValue(0, 2);

        // 通常技：中攻撃
        data.mediumDamage = attackCustom.GetValue(1, 0);
        data.mediumStartup = attackCustom.GetValue(1, 1);
        data.mediumRecovery = attackCustom.GetValue(1, 2);

        // 通常技：大攻撃
        data.largeDamage = attackCustom.GetValue(2, 0);
        data.largeStartup = attackCustom.GetValue(2, 1);
        data.largeRecovery = attackCustom.GetValue(2, 2);

        // 必殺技
        data.specialDamage = specialCustom.GetValue(0, 0);
        data.specialStartup = specialCustom.GetValue(0, 1);
        data.specialRecovery = specialCustom.GetValue(0, 2);

        return data;
    }
}
