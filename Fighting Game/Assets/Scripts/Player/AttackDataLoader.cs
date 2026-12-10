
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using System.IO;

public static class AttackDataLoader
{
    private const int RequiredColumns = 6;

    public static Dictionary<string, AttackData> LoadAttackDataFromCSV(string resourcePath)
    {
        // 外部保存されたCSVを優先
        string externalPath = Path.Combine(
            Application.persistentDataPath,
            "Player",
            resourcePath + ".csv"
        );

        if (File.Exists(externalPath))
        {
            string externalCsv = File.ReadAllText(externalPath);
            Debug.Log("外部CSVを読み込みました: " + externalPath);
            return ParseCsv(externalCsv);
        }

        // 外部CSVがなければResourcesから読み込む
        TextAsset csvFile = Resources.Load<TextAsset>("Player/" + resourcePath);

        if (csvFile == null)
        {
            Debug.LogError($"CSVファイルが見つかりません: Resources/Player/{resourcePath}");
            return new Dictionary<string, AttackData>();
        }

        Debug.Log("ResourcesのCSVを読み込みました: " + resourcePath);
        return ParseCsv(csvFile.text);
    }

    private static Dictionary<string, AttackData> ParseCsv(string csvText)
    {
        var dictionary = new Dictionary<string, AttackData>();

        string[] lines = csvText.Split(
            new[] { '\r', '\n' },
            System.StringSplitOptions.RemoveEmptyEntries
        );

        // 1行目はヘッダー
        for (int i = 1; i < lines.Length; i++)
        {
            string[] v = lines[i].Split(',');

            if (v.Length < RequiredColumns)
                continue;

            int row = i + 1;

            AttackData data = new AttackData
            {
                attackID = v[0].Trim(),
                startup = ParseInt(v, 1, row),
                active = ParseInt(v, 2, row),
                recovery = ParseInt(v, 3, row),
                damage = ParseInt(v, 4, row),
                hitBoxName = v[5].Trim(),

                hitboxOffsetX = ParseFloat(v, 6, row),
                hitboxOffsetY = ParseFloat(v, 7, row),
                hitboxSizeX = ParseFloat(v, 8, row),
                hitboxSizeY = ParseFloat(v, 9, row),

                knockbackX = ParseFloat(v, 10, row),
                knockbackY = ParseFloat(v, 11, row),
                hitStop = ParseInt(v, 12, row),
                hitStun = ParseInt(v, 13, row),

                guardType = v.Length > 14 ? v[14].Trim() : "",
                blockStun = ParseInt(v, 15, row),
                blockKnockbackX = ParseFloat(v, 16, row),
                chipDamage = ParseInt(v, 17, row),

                startVelX = ParseFloat(v, 18, row),
                startVelY = ParseFloat(v, 19, row),
                invulnFrames = ParseInt(v, 20, row),
                stopXAtApex = ParseInt(v, 21, row),
                knockDownCombo = ParseInt(v, 22, row),

                comboStarterScale = ParseInt(v, 23, row)
            };

            dictionary[data.attackID] = data;
        }

        return dictionary;
    }

    private static int ParseInt(string[] v, int index, int row)
    {
        if (index >= v.Length) return 0;

        string s = v[index].Trim();
        if (s.Length == 0) return 0;

        if (int.TryParse(
            s,
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out int result))
            return result;

        Debug.LogWarning(
            $"CSV {row}行目 {index + 1}列目 '{s}' を整数として読めません。0 として扱います"
        );

        return 0;
    }

    private static float ParseFloat(string[] v, int index, int row)
    {
        if (index >= v.Length) return 0f;

        string s = v[index].Trim();
        if (s.Length == 0) return 0f;

        if (float.TryParse(
            s,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out float result))
            return result;

        Debug.LogWarning(
            $"CSV {row}行目 {index + 1}列目 '{s}' を小数として読めません。0 として扱います"
        );

        return 0f;
    }
}
